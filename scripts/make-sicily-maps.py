"""Makes the overworld's heights and water maps from Sicily's real data (ticket 122, ADR 0028).

Heights come from Copernicus DEM GLO-30, coast, rivers and lakes from OpenStreetMap. The island is scaled
down 1:15 (a game metre is 15 real metres) and the heights are then stretched (HEIGHT_STRETCH, x4: Etna's
3,357 m becomes about 895 m). Output is the same format scripts/make-overworld-heights.py wrote: a north-up
16-bit greyscale heights PNG (metres / HEIGHT_SCALE) and an 8-bit water PNG (white = river or lake).

    python scripts/make-sicily-maps.py            # download what is missing into Data/Source/, then make the maps
    python scripts/make-sicily-maps.py --no-download   # only read Data/Source/; prints what to fetch by hand if it is missing

Needs: numpy, scipy, pillow, tifffile, imagecodecs, matplotlib (pip install tifffile imagecodecs).
Writes docs/maps/overworld-heights-ai.png, overworld-water-ai.png and sicily-preview.png, and docs/maps/sicily-sources.md.

The box (real kilometres 315 x 240, game metres 21,000 x 16,000), centred on lon 13.95, lat 37.75, holds the main
island, the Egadi (west) and the Aeolian islands (north). The projection is a flat metre grid, true along each
row: lat = LAT0 + y / METRES_PER_DEG_LAT; lon = LON0 + x / (METRES_PER_DEG_LON_EQUATOR * cos(lat)), x and y in real metres
from the box's centre. Assets/Editor/Overworld/ContinentSetup.cs holds the same formula (GeoToWorld).
"""
import datetime
import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SOURCE = os.path.join(ROOT, "Data", "Source")
OUT = os.path.join(ROOT, "docs", "maps")

# --- The box and the scale ---------------------------------------------------------------------
LON0, LAT0 = 13.95, 37.75
METRES_PER_DEG_LAT = 111100.0
METRES_PER_DEG_LON_EQUATOR = 111320.0
SCALE = 15.0                 # 1:15: a game metre is 15 real metres
HEIGHT_STRETCH = 4.0         # heights are stretched x4 after the scale (a configuration value)
GAME_W_M, GAME_H_M = 21000.0, 16000.0
M_PER_PX = 5.0               # game metres per map pixel
W, H = int(GAME_W_M / M_PER_PX), int(GAME_H_M / M_PER_PX)   # 4200 x 3200
HEIGHT_SCALE = 900.0         # game metres for white in the heights PNG (ContinentSetup.HeightScale)
SEA_LEVEL = 4.0
SHALLOW = SEA_LEVEL - 1.5    # the height of the shallows
LAND_FLOOR = SEA_LEVEL + 2.0 # the lowest land
SHALLOW_WIDTH = 15.0         # game metres of wadeable shallows along every coast
MIN_RIVER_WIDTH_PX = 1       # one pixel is 5 m, over the 3 m a river is drawn at least
MIN_LAKE_KM2 = 0.3           # real square kilometres

DEM_URL = "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_{ns}{lat:02d}_00_{ew}{lon:03d}_00_DEM/Copernicus_DSM_COG_10_{ns}{lat:02d}_00_{ew}{lon:03d}_00_DEM.tif"
OVERPASS = ["https://overpass-api.de/api/interpreter", "https://overpass.kumi.systems/api/interpreter"]


def to_lonlat(x_game, y_game):
    """Game metres from the box's centre (x east, y north) to lon, lat."""
    y_real = y_game * SCALE
    lat = LAT0 + y_real / METRES_PER_DEG_LAT
    x_real = x_game * SCALE
    lon = LON0 + x_real / (METRES_PER_DEG_LON_EQUATOR * np.cos(np.radians(lat)))
    return lon, lat


def to_pixel(lon, lat):
    """lon, lat to (column, row) on the map, row 0 at the north."""
    y_real = (lat - LAT0) * METRES_PER_DEG_LAT
    x_real = (lon - LON0) * METRES_PER_DEG_LON_EQUATOR * np.cos(np.radians(lat))
    return x_real / SCALE / M_PER_PX + W / 2 - 0.5, H / 2 - 0.5 - y_real / SCALE / M_PER_PX


def box_degrees():
    lon_a, lat_a = to_lonlat(-GAME_W_M / 2, -GAME_H_M / 2)
    lon_b, lat_b = to_lonlat(GAME_W_M / 2, GAME_H_M / 2)
    lon_c, lat_c = to_lonlat(-GAME_W_M / 2, GAME_H_M / 2)
    lon_d, lat_d = to_lonlat(GAME_W_M / 2, -GAME_H_M / 2)
    return min(lon_a, lon_c), min(lat_a, lat_d), max(lon_b, lon_d), max(lat_b, lat_c)   # west, south, east, north


# --- Source files ------------------------------------------------------------------------------
def tile_list(west, south, east, north):
    tiles = []
    for lat in range(int(np.floor(south)), int(np.floor(north)) + 1):
        for lon in range(int(np.floor(west)), int(np.floor(east)) + 1):
            tiles.append((lat, lon))
    return tiles


def tile_name(lat, lon):
    return f"Copernicus_DSM_COG_10_{'N' if lat >= 0 else 'S'}{abs(lat):02d}_00_{'E' if lon >= 0 else 'W'}{abs(lon):03d}_00_DEM.tif"


def fetch(url, path, allow_missing=False):
    if os.path.exists(path):
        return True
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for attempt in range(3):
        try:
            print(f"  downloading {url}")
            with urllib.request.urlopen(url, timeout=180) as r, open(path + ".part", "wb") as f:
                while True:
                    chunk = r.read(1 << 20)
                    if not chunk:
                        break
                    f.write(chunk)
                info = {k: r.headers.get(k) for k in ("ETag", "Last-Modified", "Content-Length")}
            os.replace(path + ".part", path)
            with open(path + ".info.json", "w") as f:
                json.dump({"url": url, "downloaded": datetime.date.today().isoformat(), **info}, f)
            return True
        except urllib.error.HTTPError as e:
            if e.code in (403, 404) and allow_missing:
                return False   # no tile there: open sea
            print(f"  failed ({e}); retrying")
        except Exception as e:  # network trouble
            print(f"  failed ({e}); retrying")
        time.sleep(3)
    return False


def overpass(queries, path):
    """Runs each query (the box cut into pieces, so no server times out) and merges their ways into one file."""
    if os.path.exists(path):
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    merged, stamp = {}, ""
    for query in queries:
        data = urllib.parse.urlencode({"data": query}).encode()
        for attempt in range(6):
            server = OVERPASS[attempt % len(OVERPASS)]
            try:
                print(f"  asking {server}")
                req = urllib.request.Request(server, data=data, headers={"User-Agent": "hunter-system-map-script"})
                with urllib.request.urlopen(req, timeout=300) as r:
                    reply = json.loads(r.read())
                for e in reply.get("elements", []):
                    merged[e["id"]] = e
                stamp = reply.get("osm3s", {}).get("timestamp_osm_base", stamp)
                break
            except Exception as e:
                print(f"  failed ({e}); trying again")
                time.sleep(10)
        else:
            raise SystemExit(f"Could not get {path} from Overpass. Run these queries by hand at https://overpass-turbo.eu/ (Export, raw OSM data as JSON), merge the elements and save as {path}:" + chr(10) + chr(10).join(queries))
    with open(path + ".part", "w", encoding="utf-8") as f:
        json.dump({"osm3s": {"timestamp_osm_base": stamp}, "elements": list(merged.values())}, f)
    os.replace(path + ".part", path)


def pieces(south, west, north, east, rows=3, cols=4):
    """The box cut into rows x cols sub-boxes, as Overpass bbox strings (a little overlap, ways are merged by id)."""
    out = []
    for r in range(rows):
        for c in range(cols):
            s0 = south + (north - south) * r / rows
            s1 = south + (north - south) * (r + 1) / rows
            w0 = west + (east - west) * c / cols
            w1 = west + (east - west) * (c + 1) / cols
            out.append(f"{s0:.4f},{w0:.4f},{s1:.4f},{w1:.4f}")
    return out


def extract_from_pbf(pbf, bbox):
    """Reads coast, rivers and lakes out of a Geofabrik .osm.pbf (the Sicily and Sardinia extract) into Data/Source/osm/*.json, the shape Overpass gives."""
    import osmium
    south, west, north, east = [float(v) for v in bbox.split(",")]
    out = {"coast": {}, "rivers": {}, "lakes": {}}
    fp = osmium.FileProcessor(pbf).with_locations().with_filter(osmium.filter.KeyFilter("natural", "waterway"))
    for o in fp:
        if not o.is_way():
            continue
        tags = o.tags
        natural, waterway, water = tags.get("natural"), tags.get("waterway"), tags.get("water")
        if natural == "coastline":
            kind = "coast"
        elif waterway == "river":
            kind = "rivers"
        elif natural == "water" and water not in ("river", "canal", "stream", "ditch"):
            kind = "lakes"
        else:
            continue
        pts = [{"lat": n.lat, "lon": n.lon} for n in o.nodes if n.location.valid()]
        if len(pts) < 2 or not any(south <= p["lat"] <= north and west <= p["lon"] <= east for p in pts):
            continue
        out[kind][o.id] = {"type": "way", "id": o.id, "geometry": pts}
    stamp = datetime.datetime.fromtimestamp(os.path.getmtime(pbf), datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    for kind, ways_ in out.items():
        with open(os.path.join(SOURCE, "osm", kind + ".json"), "w", encoding="utf-8") as f:
            json.dump({"osm3s": {"timestamp_osm_base": stamp, "source": os.path.basename(pbf)}, "elements": list(ways_.values())}, f)
        print(f"  {kind}: {len(ways_)} ways")


def get_sources(download, dem_only=False):
    west, south, east, north = box_degrees()
    bbox = f"{south:.4f},{west:.4f},{north:.4f},{east:.4f}"
    wanted = []
    for lat, lon in tile_list(west, south, east, north):
        wanted.append((os.path.join(SOURCE, "dem", tile_name(lat, lon)), DEM_URL.format(ns="N" if lat >= 0 else "S", lat=abs(lat), ew="E" if lon >= 0 else "W", lon=abs(lon)), lat, lon))
    osm = {
        "coast": ['[out:json][timeout:180];way["natural"="coastline"](%s);out geom;' % b for b in pieces(south, west, north, east)],
        "rivers": ['[out:json][timeout:180];way["waterway"="river"](%s);out geom;' % b for b in pieces(south, west, north, east)],
        "lakes": ['[out:json][timeout:180];way["natural"="water"]["water"!~"river|canal|stream|ditch"](%s);out geom;' % b for b in pieces(south, west, north, east)],
    }
    missing = []
    for path, url, lat, lon in wanted:
        if not os.path.exists(path) and not os.path.exists(path + ".open-sea"):
            if download:
                if not fetch(url, path, allow_missing=True):
                    open(path + ".open-sea", "w").write("no tile: open sea\n")
            else:
                missing.append((path, url))
    pbf = os.path.join(SOURCE, "osm", "isole-latest.osm.pbf")
    if not dem_only and os.path.exists(pbf) and not all(os.path.exists(os.path.join(SOURCE, "osm", n + ".json")) for n in osm):
        print("Reading the Geofabrik extract")
        extract_from_pbf(pbf, bbox)
    for name, query in ([] if dem_only else osm.items()):
        path = os.path.join(SOURCE, "osm", name + ".json")
        if not os.path.exists(path):
            if download:
                overpass(query, path)
            else:
                missing.append((path, "Overpass queries: " + " ".join(query)))
    if missing:
        print("Missing source files (fetch by hand, or run without --no-download):")
        for path, url in missing:
            print(f"  {path}\n    {url}")
        raise SystemExit(1)
    return wanted, bbox


# --- Heights -----------------------------------------------------------------------------------
def real_heights(wanted):
    """The real elevation (metres) on the map's grid, 0 where there is no tile (open sea)."""
    jj, ii = np.mgrid[0:H, 0:W]
    x_game = (ii + 0.5 - W / 2) * M_PER_PX
    y_game = (H / 2 - (jj + 0.5)) * M_PER_PX
    lon, lat = to_lonlat(x_game, y_game)
    out = np.zeros((H, W), np.float32)
    import tifffile
    for path, _, lat0, lon0 in wanted:
        if not os.path.exists(path):
            continue
        print(f"  reading {os.path.basename(path)}")
        tile = tifffile.imread(path).astype(np.float32)
        tile[tile < -100] = 0.0
        tile = ndi.gaussian_filter(tile, 1.2)   # the map's pixels are 75 m across, the tile's 30 m
        rows, cols = tile.shape
        inside = (lat >= lat0) & (lat < lat0 + 1) & (lon >= lon0) & (lon < lon0 + 1)
        r = (lat0 + 1 - lat[inside]) * (rows - 1)
        c = (lon[inside] - lon0) * (cols - 1)
        out[inside] = ndi.map_coordinates(tile, [r, c], order=1, mode="nearest")
    return out


def ways(path):
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    return [e for e in data.get("elements", []) if e.get("type") == "way" and e.get("geometry")], data.get("osm3s", {}).get("timestamp_osm_base", "")


def to_pixels(geometry):
    lon = np.array([p["lon"] for p in geometry])
    lat = np.array([p["lat"] for p in geometry])
    c, r = to_pixel(lon, lat)
    return list(zip(c.tolist(), r.tolist()))


def land_mask_from_dem(dem):
    """Without the OpenStreetMap coast: land is where the elevation model is above the sea (GLO-30 holds the sea at 0), cleaned of specks."""
    land = ndi.gaussian_filter(dem, 1.0) > 0.6
    land = ndi.binary_opening(land, structure=np.ones((2, 2)))
    lab, n = ndi.label(land)
    sizes = ndi.sum(land, lab, range(1, n + 1))
    keep = [i + 1 for i, size in enumerate(sizes) if size >= 6]     # drop islets under about 1 hectare of game ground
    return ndi.binary_fill_holes(np.isin(lab, keep)), ""


def land_mask(dem):
    coast, stamp = ways(os.path.join(SOURCE, "osm", "coast.json"))
    barrier = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(barrier)
    for way in coast:
        pts = to_pixels(way["geometry"])
        if len(pts) > 1:
            d.line(pts, fill=1, width=2)
    barrier = np.asarray(barrier) > 0
    lab, n = ndi.label(~barrier)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    land = barrier.copy()
    means = ndi.mean(dem, lab, index=np.arange(1, n + 1))
    for k in range(1, n + 1):
        if k in border:
            if means[k - 1] > 3.0:      # the open land of the box's edge (the toe of Italy), clipped by the box; the sea averages 0 whatever a breakwater adds
                land |= lab == k
        else:
            land |= lab == k            # inside a ring of coast: an island or the main island
    land = ndi.binary_fill_holes(land) | land
    return land, stamp


def water_mask(land):
    rivers, stamp_r = ways(os.path.join(SOURCE, "osm", "rivers.json"))
    lakes, stamp_l = ways(os.path.join(SOURCE, "osm", "lakes.json"))
    img = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(img)
    for way in rivers:
        pts = to_pixels(way["geometry"])
        if len(pts) > 1:
            d.line(pts, fill=255, width=MIN_RIVER_WIDTH_PX)
    kept = 0
    for way in lakes:
        pts = to_pixels(way["geometry"])
        if len(pts) < 4 or pts[0] != pts[-1] and (abs(pts[0][0] - pts[-1][0]) > 1 or abs(pts[0][1] - pts[-1][1]) > 1):
            continue
        xs, ys = zip(*pts)
        area_km2 = abs(np.dot(xs, np.roll(ys, 1)) - np.dot(ys, np.roll(xs, 1))) / 2 * (M_PER_PX * SCALE) ** 2 / 1e6
        if area_km2 >= MIN_LAKE_KM2:
            d.polygon(pts, fill=255)
            kept += 1
    print(f"  {len(rivers)} river ways, {kept} lakes of {len(lakes)} ways")
    return (np.asarray(img) > 0) & land, max(stamp_r, stamp_l)


# --- Make the maps -------------------------------------------------------------------------------
def make(download=True, dem_only=False):
    wanted, bbox = get_sources(download, dem_only)
    print("Reading the elevation model")
    dem = real_heights(wanted)
    print("Making the coast")
    if dem_only:
        print("Coast from the elevation model only (no OpenStreetMap): no rivers or lakes yet")
        land, osm_stamp = land_mask_from_dem(dem)
        water, osm_water_stamp = np.zeros_like(land), ""
    else:
        land, osm_stamp = land_mask(dem)
        water, osm_water_stamp = water_mask(land)

    game = dem * (HEIGHT_STRETCH / SCALE)
    h = np.where(land, np.maximum(game, LAND_FLOOR), 0.0)   # the recipe adds up to 1 m of noise: 2 m over the sea keeps lowland from dipping under it
    offshore = ndi.distance_transform_edt(~land) * M_PER_PX       # game metres from the coast, at sea
    shallows = np.clip(SHALLOW - np.maximum(offshore - SHALLOW_WIDTH, 0.0) * 0.1, 0.0, SHALLOW)
    h = np.where(land, h, shallows)
    h = np.clip(h, 0.0, HEIGHT_SCALE)

    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(np.round(h / HEIGHT_SCALE * 65535).astype(np.uint16)).save(os.path.join(OUT, "overworld-heights-ai.png"))
    Image.fromarray((water * 255).astype(np.uint8)).save(os.path.join(OUT, "overworld-water-ai.png"))
    print(f"Highest point {h.max():.0f} m (real {dem.max():.0f} m); land {land.mean() * 100:.1f}% of the box; water {water.sum()} px")
    preview(h, land, water)
    write_sources(wanted, bbox, osm_stamp or osm_water_stamp)


PLACES = [("Palermo", 38.116, 13.361), ("Catania", 37.502, 15.087), ("Messina", 38.194, 15.554), ("Siracusa", 37.075, 15.287), ("Marsala", 37.799, 12.435),
          ("Gela", 37.066, 14.250), ("Ragusa", 36.927, 14.726), ("Trapani", 38.018, 12.514), ("Vittoria", 36.949, 14.532), ("Agrigento", 37.311, 13.577),
          ("Caltanissetta", 37.490, 14.062), ("Bagheria", 38.083, 13.507), ("Modica", 36.859, 14.762), ("Acireale", 37.608, 15.165), ("Mazara", 37.652, 12.589),
          ("Paterno", 37.566, 14.903), ("Termini Imerese", 37.983, 13.694), ("Milazzo", 38.219, 15.240), ("Sciacca", 37.508, 13.084), ("Enna", 37.567, 14.280),
          ("Etna", 37.751, 14.994), ("Favignana", 37.93, 12.33), ("Lipari", 38.467, 14.953), ("Stromboli", 38.795, 15.213)]


def preview(h, land, water):
    """A low-detail picture for planning places (tickets 123 and 124): land, water, a 1 km grid and the largest towns' real names."""
    step = 4
    small = h[::step, ::step]
    ls = land[::step, ::step]
    ws = water[::step, ::step]
    rgb = np.zeros(small.shape + (3,), np.uint8)
    shade = np.clip(small / 600.0, 0, 1)
    rgb[ls] = (np.stack([0.55 + 0.35 * shade, 0.7 - 0.2 * shade, 0.4 + 0.3 * shade], -1)[ls] * 255).astype(np.uint8)
    rgb[~ls] = (60, 110, 170)
    rgb[ws] = (60, 110, 200)
    img = Image.fromarray(rgb)
    d = ImageDraw.Draw(img)
    px_per_km = 1000.0 / (M_PER_PX * step)
    for k in range(0, int(GAME_W_M / 1000) + 1):
        d.line([(k * px_per_km, 0), (k * px_per_km, img.height)], fill=(255, 255, 255, 60), width=1)
    for k in range(0, int(GAME_H_M / 1000) + 1):
        d.line([(0, k * px_per_km), (img.width, k * px_per_km)], fill=(255, 255, 255, 60), width=1)
    for name, lat, lon in PLACES:
        c, r = to_pixel(lon, lat)
        c, r = c / step, r / step
        if 0 <= c < img.width and 0 <= r < img.height:
            d.ellipse([c - 3, r - 3, c + 3, r + 3], fill=(200, 30, 30))
            d.text((c + 5, r - 5), name, fill=(0, 0, 0))
    img.save(os.path.join(OUT, "sicily-preview.png"))


def write_sources(wanted, bbox, osm_stamp):
    lines = ["# Sicily map sources", "",
             f"Made by `scripts/make-sicily-maps.py` (ticket 122, ADR 0028) on {datetime.date.today().isoformat()}.", "",
             "## Scale and box", "",
             f"- 1:15 (a game metre is 15 real metres), then heights stretched x{HEIGHT_STRETCH:g} (Etna's 3,357 m is about 895 m); `HEIGHT_STRETCH` in the script, `HeightScale` {HEIGHT_SCALE:g} m for white in the PNG.",
             f"- Box {GAME_W_M:g} x {GAME_H_M:g} game metres ({GAME_W_M * SCALE / 1000:g} x {GAME_H_M * SCALE / 1000:g} real km), centred on lon {LON0}, lat {LAT0}; {W} x {H} pixels of {M_PER_PX:g} m, north up.",
             f"- Overpass bounding box (south, west, north, east): `{bbox}`.",
             f"- Flat metre grid, true along each row: lat = {LAT0} + y / {METRES_PER_DEG_LAT:g}; lon = {LON0} + x / ({METRES_PER_DEG_LON_EQUATOR:g} * cos(lat)); x and y real metres from the centre. `ContinentSetup.GeoToWorld` is the same formula.",
             f"- Sea level {SEA_LEVEL:g} m; land is at least {LAND_FLOOR:g} m; a band of shallows {SHALLOW_WIDTH:g} m wide at {SHALLOW:g} m runs along every coast, then the floor falls to 0.",
             f"- Rivers are one pixel (5 m) wide; lakes under {MIN_LAKE_KM2:g} km2 real are left out.", "",
             "## Sources (not committed: `Data/Source/` is ignored)", "",
             "- **Copernicus DEM GLO-30**, 30 m, from the public bucket `copernicus-dem-30m` (AWS Open Data). Tiles:"]
    for path, url, lat, lon in wanted:
        info = path + ".info.json"
        if os.path.exists(path) and os.path.exists(info):
            meta = json.load(open(info))
            lines.append(f"  - `{os.path.basename(path)}` ({meta.get('Content-Length', '?')} bytes, ETag {meta.get('ETag')}, last modified {meta.get('Last-Modified')}, fetched {meta.get('downloaded')})")
        elif os.path.exists(path):
            lines.append(f"  - `{os.path.basename(path)}`")
        else:
            lines.append(f"  - N{lat} E{lon}: no tile (open sea)")
    lines += ["- **OpenStreetMap** (`natural=coastline` ways, `waterway=river` ways, `natural=water` ways that are not rivers, canals, streams or ditches); "
              f"read from the Geofabrik extract `isole-latest.osm.pbf` (https://download.geofabrik.de/europe/italy/isole.html; Sicily and Sardinia, snapshot {osm_stamp or 'unknown'}, ~217 MB) because the public Overpass servers refused requests. Multipolygon relations (a few large lakes) are not read.", "",
              "Credits for both are in `docs/maps/CREDITS.md`.", ""]
    with open(os.path.join(OUT, "sicily-sources.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))


if __name__ == "__main__":
    make(download="--no-download" not in sys.argv, dem_only="--dem-only" in sys.argv)
