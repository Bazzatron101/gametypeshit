"""Places the continent's sites on Sicily and lays its roads (tickets 123 and 124, ADR 0028).

Reads Assets/Editor/Overworld/SicilySites.json (real towns and places by latitude and longitude, and the roads as chains of towns) and the
heights and water maps ticket 122 made (docs/maps). Each site is put on the nearest ground that is dry, inland and gentle enough to build on
(the same rules the game's ContinentLayout.Site used: 80 m from the shore, no more than 14 m of rise over 80 m), and each road is found by a
cheapest-path search over the heights at full 5 m resolution: sea and steep ground are closed, rivers cost a lot (a bridge is built there), slopes cost more the
steeper they are. Writes Assets/Editor/Overworld/SicilyRoads.json (lists of objects, for Unity's JsonUtility): every site's world position, and each road's points in world metres
(x east, z north, from the map's centre). A road stops 16 m short of a town's middle, where its streets begin.

    python scripts/make-sicily-roads.py

Needs numpy, scipy, pillow (and scripts/make-sicily-maps.py beside it for the projection).
"""
import importlib.util
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import dijkstra
from scipy.spatial import cKDTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SITES = os.path.join(ROOT, "Assets", "Editor", "Overworld", "SicilySites.json")
OUT = os.path.join(ROOT, "Assets", "Editor", "Overworld", "SicilyRoads.json")

spec = importlib.util.spec_from_file_location("maps", os.path.join(ROOT, "scripts", "make-sicily-maps.py"))
maps = importlib.util.module_from_spec(spec)
spec.loader.exec_module(maps)
W, H, PX = maps.W, maps.H, maps.M_PER_PX

SEA_LEVEL = 4.0
SHORE_MARGIN_PX = 16        # 80 m
SLOPE_PROBE_PX = 8          # 40 m either side
MAX_RISE = 14.0             # metres over the 80 m
RIVER_COST = 160.0          # metres of walking a river crossing is worth
STOP_SHORT = 16.0           # a road ends this far from a town's middle
CLIMB_COST = 0.12          # a step that climbs (or falls) this much per metre costs twice a level one: roads wind and zig-zag rather than climb straight
HILLSIDE_COST = 0.6        # a little extra for a cell on a steep hillside, so a road keeps off cliffs it does not need to cross
MAX_HILLSIDE = 1.2         # the steepest hillside a road may run across along its contour (the game cuts the road level into it)


def load():
    h = np.asarray(Image.open(os.path.join(ROOT, "docs", "maps", "overworld-heights-ai.png"))).astype(np.float32) / 65535.0 * maps.HEIGHT_SCALE
    water = np.asarray(Image.open(os.path.join(ROOT, "docs", "maps", "overworld-water-ai.png"))) > 127
    return h, water


def to_world(col, row):
    return ((col + 0.5 - W / 2) * PX, (H / 2 - (row + 0.5)) * PX)


def to_cell(x, z):
    return (int(round(x / PX + W / 2 - 0.5)), int(round(H / 2 - 0.5 - z / PX)))


def site_mask(h, water, grad):
    """Where a town or gate may stand: dry land, inland, gentle, and joined by ground that can be walked (a cliff-ringed hilltop is not) to the island's main walkable land."""
    land = (h >= SEA_LEVEL + 1.5) & ~water
    inland = ndi.distance_transform_edt(land) >= SHORE_MARGIN_PX
    dx = np.abs(np.roll(h, -SLOPE_PROBE_PX, axis=1) - np.roll(h, SLOPE_PROBE_PX, axis=1))
    dz = np.abs(np.roll(h, -SLOPE_PROBE_PX, axis=0) - np.roll(h, SLOPE_PROBE_PX, axis=0))
    walkable = (h >= SEA_LEVEL + 0.5) & (grad <= 0.8)
    labels, n = ndi.label(walkable, structure=np.ones((3, 3)))
    sizes = ndi.sum(walkable, labels, range(1, n + 1))
    main = labels == (1 + int(np.argmax(sizes)))
    # (No level-ground rule round a town: the game lays roads after the town squares, graded into each square's level, so a hill town's
    # square no longer tilts the road beside it. Demanding flat ground all round moved hill towns kilometres from their real places.)
    return land & inland & (np.maximum(dx, dz) <= MAX_RISE) & main


def snapped(sites, ok):
    """The nearest ok pixel to each site's real place."""
    _, (ri, ci) = ndi.distance_transform_edt(~ok, return_indices=True)
    out = {}
    for s in sites:
        c, r = maps.to_pixel(s["lon"], s["lat"])
        c, r = int(round(min(max(c, 0), W - 1))), int(round(min(max(r, 0), H - 1)))
        sc, sr = int(ci[r, c]), int(ri[r, c])
        out[s["name"]] = to_world(sc, sr)
    return out


# --- Roads -------------------------------------------------------------------------------------

def gradients(h):
    """The steepest step to a neighbouring 5 m pixel, as rise over run: the ground the game walks in 1 m cells never rises faster than this."""
    gx = np.zeros_like(h)
    gz = np.zeros_like(h)
    gx[:, 1:] = np.abs(h[:, 1:] - h[:, :-1]) / PX
    gz[1:, :] = np.abs(h[1:, :] - h[:-1, :]) / PX
    g = np.maximum(gx, gz)
    g[:, :-1] = np.maximum(g[:, :-1], gx[:, 1:])
    g[:-1, :] = np.maximum(g[:-1, :], gz[1:, :])
    return g


def find_path(h, water, grad, start, goal, band, max_climb, towns_px=(), used=None):
    """Cheapest path between two world positions, at full 5 m resolution inside a corridor of +-band pixels round the straight line (eight
    neighbours). A step that climbs or falls more than max_climb per metre is closed, and every step costs more the steeper it climbs, so a
    road winds round a hill or zig-zags up it instead of going straight up (the developer, 2026-11-26: "make those roads bend around so its
    not so steep"). The sea and hillsides steeper than MAX_HILLSIDE are closed; a river costs RIVER_COST. A list of world (x, z), or None."""
    (c0, r0), (c1, r1) = to_cell(*start), to_cell(*goal)
    c0, c1 = min(max(c0, 0), W - 1), min(max(c1, 0), W - 1)
    r0, r1 = min(max(r0, 0), H - 1), min(max(r1, 0), H - 1)
    cmin, cmax = max(0, min(c0, c1) - band), min(W - 1, max(c0, c1) + band)
    rmin, rmax = max(0, min(r0, r1) - band), min(H - 1, max(r0, r1) + band)
    hs, ws, gs = h[rmin:rmax + 1, cmin:cmax + 1], water[rmin:rmax + 1, cmin:cmax + 1], grad[rmin:rmax + 1, cmin:cmax + 1]
    sh, sw = hs.shape
    rr, cc = np.mgrid[0:sh, 0:sw]
    a = np.array([c0 - cmin, r0 - rmin], float)
    b = np.array([c1 - cmin, r1 - rmin], float)
    ab = b - a
    t = np.clip(((cc - a[0]) * ab[0] + (rr - a[1]) * ab[1]) / max(float(ab @ ab), 1e-9), 0, 1)
    near = np.hypot(cc - (a[0] + t * ab[0]), rr - (a[1] + t * ab[1])) <= band
    mine = used[rmin:rmax + 1, cmin:cmax + 1] if used is not None else np.zeros(gs.shape, bool)   # ground an earlier road already uses: follow it
    passable = near & (hs >= SEA_LEVEL + 1.5) & ((gs <= MAX_HILLSIDE) | mine)   # 1.5 m above the sea: the game's noise never dips a road under it
    start, goal_ = (r0 - rmin, c0 - cmin), (r1 - rmin, c1 - cmin)
    passable[start] = passable[goal_] = True
    cost = (1.0 + (gs / HILLSIDE_COST) ** 2 + np.where(ws, RIVER_COST / PX, 0.0)).astype(np.float64)
    cost[mine] *= 0.35   # two roads side by side level the ground against each other; one road shared is smooth

    # Dijkstra over the passable cells, in compiled code (the same costs and moves as the A* it replaced, which took most of an hour):
    # a step costs its length times the cost of the cell it enters, and a diagonal step needs both cells beside it passable.
    index = np.full((sh, sw), -1, np.int64)
    cells = np.flatnonzero(passable.ravel())
    index.ravel()[cells] = np.arange(cells.size)
    rows, cols, weights = [], [], []
    for dr, dc, w in [(-1, 0, 1.0), (1, 0, 1.0), (0, -1, 1.0), (0, 1, 1.0), (-1, -1, 1.4142), (-1, 1, 1.4142), (1, -1, 1.4142), (1, 1, 1.4142)]:
        r_from = slice(max(0, -dr), sh - max(0, dr))
        c_from = slice(max(0, -dc), sw - max(0, dc))
        r_to = slice(max(0, dr), sh - max(0, -dr))
        c_to = slice(max(0, dc), sw - max(0, -dc))
        ok = passable[r_from, c_from] & passable[r_to, c_to]
        if dr and dc:
            ok &= passable[r_to, c_from] & passable[r_from, c_to]
        climb = np.abs(hs[r_to, c_to] - hs[r_from, c_from]) / (w * PX)   # rise per metre of this step
        shared = mine[r_from, c_from] & mine[r_to, c_to]
        ok &= (climb <= max_climb) | shared                             # an earlier road's stretch stays open: the game has graded it
        rows.append(index[r_from, c_from][ok])
        cols.append(index[r_to, c_to][ok])
        weights.append((w * (cost[r_to, c_to] + (climb / CLIMB_COST) ** 2))[ok])
    graph = csr_matrix((np.concatenate(weights), (np.concatenate(rows), np.concatenate(cols))), shape=(cells.size, cells.size))
    source, target = index[start], index[goal_]
    dist, back = dijkstra(graph, directed=True, indices=source, return_predecessors=True)
    if not np.isfinite(dist[target]):
        return None
    path = []
    node = target
    while node >= 0:
        r, c = divmod(int(cells[node]), sw)
        path.append(to_world(c + cmin, r + rmin))
        node = back[node]
    path.reverse()
    path[0], path[-1] = start_world(start, cmin, rmin), path[-1]
    return path


def start_world(start, cmin, rmin):
    return to_world(start[1] + cmin, start[0] + rmin)


def simplify(points, tolerance):
    """Ramer-Douglas-Peucker."""
    pts = np.array(points)
    if len(pts) < 3:
        return [tuple(p) for p in pts]
    keep = np.zeros(len(pts), bool)
    keep[0] = keep[-1] = True
    stack = [(0, len(pts) - 1)]
    while stack:
        a, b = stack.pop()
        if b <= a + 1:
            continue
        ab = pts[b] - pts[a]
        n = np.hypot(*ab)
        seg = pts[a + 1 : b] - pts[a]
        d = np.abs(seg[:, 0] * ab[1] - seg[:, 1] * ab[0]) / n if n > 1e-6 else np.hypot(seg[:, 0], seg[:, 1])
        i = int(np.argmax(d))
        if d[i] > tolerance:
            keep[a + 1 + i] = True
            stack += [(a, a + 1 + i), (a + 1 + i, b)]
    return [tuple(p) for p in pts[keep]]


def smooth(points, step=6.0, window=5):
    """The route resampled every `step` metres and rounded off (a moving average over 2*window+1 samples, the ends fixed): no sharp bends, because the road's
    levelling takes the height of the nearest point on the line, and that jumps at a tight corner."""
    pts = np.array(points, float)
    seg = np.hypot(*(pts[1:] - pts[:-1]).T)
    along = np.concatenate([[0.0], np.cumsum(seg)])
    if along[-1] < step * 4:
        return [tuple(p) for p in pts]
    t = np.arange(0.0, along[-1], step)
    t = np.append(t, along[-1])
    xs, zs = np.interp(t, along, pts[:, 0]), np.interp(t, along, pts[:, 1])
    out = []
    for i in range(len(t)):
        lo, hi = max(0, i - window), min(len(t) - 1, i + window)
        w = min(i - lo, hi - i)          # a symmetric window, narrower near the ends
        a, b = i - w, i + w
        out.append((float(xs[a:b + 1].mean()), float(zs[a:b + 1].mean())))
    return out


def worst_gradient(h, points, step=2.0):
    """The steepest rise over 1 m, in x or z, at points every `step` metres along the line: what the game's walk test measures."""
    pts = np.array(points, float)
    seg = np.hypot(*(pts[1:] - pts[:-1]).T)
    along = np.concatenate([[0.0], np.cumsum(seg)])
    t = np.arange(0.0, along[-1], step)
    xs, zs = np.interp(t, along, pts[:, 0]), np.interp(t, along, pts[:, 1])

    def height(x, z):
        return ndi.map_coordinates(h, [1600 - 0.5 - z / PX, x / PX + 2100 - 0.5], order=1, mode="nearest")
    h0 = height(xs, zs)
    return float(max(np.abs(height(xs + 1, zs) - h0).max(), np.abs(height(xs, zs + 1) - h0).max()))


def steepest_climb(h, points, step=2.0):
    """The steepest climb along the line, rise per metre between points every `step` metres, on the ground before the game grades it."""
    pts = np.array(points, float)
    seg = np.hypot(*(pts[1:] - pts[:-1]).T)
    along = np.concatenate([[0.0], np.cumsum(seg)])
    t = np.arange(0.0, along[-1], step)
    xs, zs = np.interp(t, along, pts[:, 0]), np.interp(t, along, pts[:, 1])
    hh = ndi.map_coordinates(h, [H / 2 - 0.5 - zs / PX, xs / PX + W / 2 - 0.5], order=1, mode="nearest")
    return float(np.abs(np.diff(hh)).max() / step) if len(hh) > 1 else 0.0


SHARE_FULLY = 6.0          # metres: a road this near an earlier one runs exactly on it...
SHARE_FROM = 10.0          # ...and eases onto it from this far: roads that share a stretch share one line, so the game grades it once (ticket 124)


def onto_earlier_roads(points, earlier):
    """Moves the points of a road that run beside an earlier road onto that road's line: two lines a few metres apart, each graded on its own,
    stood a step between them where Main, Quarrygate and Peninsula roads leave the same place."""
    if earlier is None:
        return points
    pts = np.array(points, float)
    d, i = earlier[0].query(pts)
    target = earlier[1][i]
    f = np.clip((SHARE_FROM - d) / (SHARE_FROM - SHARE_FULLY), 0.0, 1.0)[:, None]
    moved = pts + (target - pts) * f
    keep = np.concatenate([[True], np.hypot(*(moved[1:] - moved[:-1]).T) > 0.5])   # points that landed on each other count once
    keep[-1] = True
    return [tuple(p) for p in moved[keep]]


def resampled(points, step=1.0):
    pts = np.array(points, float)
    seg = np.hypot(*(pts[1:] - pts[:-1]).T)
    along = np.concatenate([[0.0], np.cumsum(seg)])
    t = np.arange(0.0, along[-1] + 1e-6, step)
    return np.stack([np.interp(t, along, pts[:, 0]), np.interp(t, along, pts[:, 1])], axis=1)


def trim_ends(points, first_centre, last_centre):
    """A road stops STOP_SHORT from a town's middle at each end that meets a town."""
    pts = [np.array(p, float) for p in points]
    for end, centre in ((0, first_centre), (-1, last_centre)):
        if centre is None:
            continue
        c = np.array(centre)
        if end == -1:
            pts.reverse()
        while len(pts) > 1 and np.linalg.norm(pts[0] - c) < STOP_SHORT:
            pts.pop(0)
        if len(pts) > 1:
            direction = (pts[0] - c) / max(np.linalg.norm(pts[0] - c), 1e-6)
            pts.insert(0, c + direction * STOP_SHORT)
        if end == -1:
            pts.reverse()
    return [tuple(p) for p in pts]


def main():
    data = json.load(open(SITES, encoding="utf-8"))
    h, water = load()
    grad = gradients(h)
    ok = site_mask(h, water, grad)
    towns = [data["guildTown"]] + data["places"]
    where = snapped(towns + data["gates"], ok)

    towns_px = [to_cell(*where[t["name"]]) for t in towns]
    used = np.zeros(h.shape, bool)
    roads = []
    laid = []          # every earlier road's line, a point a metre, for sharing stretches
    for road in data["roads"]:
        via = road["via"]
        full = []
        climb_used = 0.0
        for a, b in zip(via, via[1:]):
            path = None
            for max_climb in (0.2, 0.25, 0.3, 0.35, 0.45, 0.6, 0.84):   # the gentlest climb that joins them; the game grades every road (ticket 124)
                for band in (100, 300, 800):    # pixels either side of the straight line
                    path = find_path(h, water, grad, where[a], where[b], band, max_climb, towns_px, used)
                    if path is not None:
                        break
                if path is not None:
                    climb_used = max(climb_used, max_climb)
                    if max_climb > 0.2:
                        print(f"  ({a} to {b} needed a climb of {max_climb} per metre)")
                    break
            if path is None:
                raise SystemExit(f"No road from {a} to {b}: they are not joined by walkable ground")
            full += path if not full else path[1:]
        # Rounded off: always enough to take out the 5 m grid's staircase (each little corner would put a step in the road's level), and
        # more where that does not cut a zig-zag's corners and steepen the road; the game's grading takes what is left (ticket 124).
        points = smooth(simplify(full, 1.5), window=2)
        wider = smooth(simplify(full, 1.5), window=4)
        if steepest_climb(h, wider) <= max(climb_used + 0.15, steepest_climb(h, points)):
            points = wider
        if laid:
            everything = np.concatenate(laid)
            points = onto_earlier_roads(points, (cKDTree(everything), everything))
        points = trim_ends(points, where[via[0]], where[via[-1]])
        laid.append(resampled(points))
        for x, z in points:      # the pixels this road uses, with one either side
            c, r = to_cell(x, z)
            used[max(r - 1, 0):r + 2, max(c - 1, 0):c + 2] = True
        length = sum(np.hypot(points[i][0] - points[i - 1][0], points[i][1] - points[i - 1][1]) for i in range(1, len(points)))
        roads.append({"name": road["name"], "points": [{"x": round(float(x), 1), "z": round(float(z), 1)} for x, z in points], "lengthMetres": round(float(length))})
        print(f"{road['name']}: {len(points)} points, {length / 1000:.1f} km, steepest climb {steepest_climb(h, points):.2f} per metre before grading")

    moved = {}
    for s in towns + data["gates"]:
        c, r = maps.to_pixel(s["lon"], s["lat"])
        wx, wz = to_world(c, r)
        moved[s["name"]] = round(float(np.hypot(where[s["name"]][0] - wx, where[s["name"]][1] - wz)))
    out = {"sites": [{"name": k, "x": round(float(v[0]), 1), "z": round(float(v[1]), 1), "movedMetres": moved[k]} for k, v in where.items()], "roads": roads}
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1)
    print("Sites moved off the real place (m):", {k: v for k, v in moved.items() if v > 200})


if __name__ == "__main__":
    main()
