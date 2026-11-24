#!/usr/bin/env python3
"""Convert a colour-ramp map of Sicily into a 16-bit heightmap.

Supported source renders (--profile, auto-detected from the image size):
  copernicus  Copernicus Browser "DEM COPERNICUS 90, Topographic" render (1054x726). Cleaner, preferred.
  map2        Wikipedia-style topographic map with graticule and city labels (1500x1081).

Pipeline
  1. Crop to the map frame (drops borders / title / credit).
  2. Read the elevation legend (colour bar) and build a colour -> metres lookup.
  3. Classify every pixel: sea (blue), land (matches the ramp) or junk
     (grid lines, labels, dots, legend box, scale bar).
  4. Junk pixels take the value of their nearest clean neighbour (inpaint).
  5. Keep only the largest landmass (Sicily) unless --keep-all-land is given.
  6. Smooth, crop to the island, fit to a square, write the outputs.

Outputs (in --out):
  sicily_heightmap.png   16-bit greyscale, 0 = sea level, 65535 = --max-height
  sicily_heightmap.raw   same data, 16-bit little-endian (Unity Terrain "Raw", Windows byte order)
  sicily_preview.png     8-bit preview for eyeballing the result
  sicily_heightmap.json  metres-per-sample, max height and size, for setting the Unity terrain size

Requires: numpy, pillow, scipy
Example:  python scripts/sicily_heightmap.py <render.webp> --size 1025
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.spatial import cKDTree

IMG_DIR = (r"C:\Users\baile\AppData\Local\Temp\claude\b408889e9fea802d"
           r"\999d3180-a8cb-4019-bb47-d0d4e301e28d\images")

# All pixel coordinates below were measured from the source images.
PROFILES = {
    "copernicus": dict(
        size=(1054, 726),
        default_src=os.path.join(IMG_DIR, "5.webp"),
        frame=(0, 30, 1054, 702),            # x0, y0, x1, y1: map area (drops title bar and credit)
        legend_bar_x=(22, 46),
        # (pixel y, metres) along the bar; piecewise-linear between the legend ticks
        legend_ticks=[(514, 9000), (532, 6000), (563, 3500), (595, 1000), (625, 500),
                      (637, 300), (650, 100), (669, 25), (680, 0)],
        legend_box=(0, 500, 118, 702),        # legend panel, forced to sea
        graticule=False,
        km_per_pixel=0.27,                    # 17 km scale bar = 63 px
    ),
    "map2": dict(
        size=(1500, 1081),
        default_src=os.path.join(IMG_DIR, "2.webp"),
        frame=(100, 57, 1403, 1010),
        legend_bar_x=(129, 139),
        legend_ticks=[(699, 3313), (721, 2000), (746, 1800), (771, 1200),
                      (796, 800), (820, 300), (845, 0), (868, -46)],
        legend_box=(118, 680, 275, 1010),     # legend + scale bar
        graticule=True,
        km_per_pixel=0.29,                    # 304.5 px per degree of longitude at ~37.5 N
    ),
}


def build_ramp(rgb, prof):
    """Return (colours Nx3, metres N) from the legend colour bar."""
    ys, ms = zip(*prof["legend_ticks"])
    x0, x1 = prof["legend_bar_x"]
    rows = np.arange(ys[0], ys[-1] + 1)
    colours = rgb[rows, x0:x1].astype(np.float32).mean(axis=1)
    metres = np.interp(rows, ys, ms)
    return colours, metres


def find_grid_lines(luma):
    """Boolean mask of the thin dark graticule lines (full-length rows/columns)."""
    h, w = luma.shape
    mask = np.zeros((h, w), bool)
    col = luma.mean(axis=0)
    row = luma.mean(axis=1)
    for arr, is_col in ((col, True), (row, False)):
        pad = np.pad(arr, 4, mode="edge")
        neigh = (pad[:-8] + pad[1:-7] + pad[2:-6] + pad[6:-2] + pad[7:-1] + pad[8:]) / 6
        hits = np.where(neigh - arr > 8)[0]
        for i in hits:
            if is_col:
                mask[:, max(i - 1, 0):i + 2] = True
            else:
                mask[max(i - 1, 0):i + 2, :] = True
    return mask


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("src", nargs="?", help="source render (default: the profile's image)")
    ap.add_argument("--profile", choices=["auto", *PROFILES], default="auto")
    ap.add_argument("--out", default=os.path.join(os.path.dirname(__file__), "heightmap_out"))
    ap.add_argument("--size", type=int, default=1025, help="output resolution (Unity wants 2^n+1)")
    ap.add_argument("--max-height", type=float, default=3313.0, help="metres mapped to white (also the clip)")
    ap.add_argument("--sea-floor", type=float, default=0.0, help="metres assigned to all sea pixels")
    ap.add_argument("--smooth", type=float, default=1.5, help="gaussian sigma in source pixels (0 = off)")
    ap.add_argument("--max-colour-dist", type=float, default=45.0,
                    help="pixels further than this from the legend ramp count as junk")
    ap.add_argument("--keep-all-land", action="store_true", help="keep islands and Calabria, not just Sicily")
    args = ap.parse_args()

    if args.src is None:
        name = "copernicus" if args.profile == "auto" else args.profile
        args.src = PROFILES[name]["default_src"]
    if not os.path.isfile(args.src):
        sys.exit(f"source image not found: {args.src}")
    full = np.asarray(Image.open(args.src).convert("RGB"))

    if args.profile == "auto":
        match = [n for n, p in PROFILES.items() if p["size"] == (full.shape[1], full.shape[0])]
        if not match:
            sys.exit(f"cannot auto-detect profile for a {full.shape[1]}x{full.shape[0]} image; pass --profile")
        args.profile = match[0]
    prof = PROFILES[args.profile]
    print(f"profile: {args.profile}")

    ramp_rgb, ramp_m = build_ramp(full, prof)
    tree = cKDTree(ramp_rgb)

    x0, y0, x1, y1 = prof["frame"]
    rgb = full[y0:y1, x0:x1].astype(np.float32)
    h, w, _ = rgb.shape
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    luma = rgb.mean(axis=2)

    # --- classify -----------------------------------------------------------
    sea = (b > r + 25) & (b > g + 5)                       # blue shades
    dist, idx = tree.query(rgb.reshape(-1, 3))
    dist = dist.reshape(h, w)
    elev = ramp_m[idx].reshape(h, w).astype(np.float32)
    land = ~sea & (dist <= args.max_colour_dist)
    junk = ~sea & ~land

    if prof["graticule"]:
        junk |= find_grid_lines(luma) & ~sea
    junk |= (luma < 40) & ~sea                             # tiny dark text/dots

    # thin strokes (province borders, label text) vs. wide blobs (real sea, real peaks)
    sea_core = ndi.binary_opening(sea, structure=np.ones((5, 5)))
    junk |= sea & ~ndi.binary_dilation(sea_core, structure=np.ones((3, 3)), iterations=2)
    grey = ~sea & ((rgb.max(axis=2) - rgb.min(axis=2)) < 30)
    grey_core = ndi.binary_opening(grey, structure=np.ones((5, 5)))
    junk |= grey & ~ndi.binary_dilation(grey_core, structure=np.ones((3, 3)), iterations=2)
    sea &= ~junk
    land &= ~junk
    junk = ndi.binary_dilation(junk, iterations=1)

    lx0, ly0, lx1, ly1 = prof["legend_box"]
    lx0, lx1, ly0, ly1 = lx0 - x0, lx1 - x0, ly0 - y0, ly1 - y0
    forced_sea = np.zeros((h, w), bool)
    forced_sea[max(ly0, 0):max(ly1, 0), max(lx0, 0):max(lx1, 0)] = True
    sea |= forced_sea
    land &= ~forced_sea
    junk &= ~forced_sea

    # --- inpaint junk from nearest clean pixel ------------------------------
    _, (iy, ix) = ndi.distance_transform_edt(junk, return_indices=True)
    land = land[iy, ix] & ~sea if junk.any() else land
    sea = sea | (~land & ~junk)
    land = land & ~sea
    elev = elev[iy, ix]

    # --- keep Sicily only ---------------------------------------------------
    if not args.keep_all_land:
        # open slightly so thin label bridges don't merge Sicily with other land
        core = ndi.binary_opening(land, structure=np.ones((3, 3)))
        labels, n = ndi.label(core, structure=np.ones((3, 3)))
        if n == 0:
            sys.exit("no land found; check the profile's frame / colour thresholds")
        sizes = ndi.sum(core, labels, range(1, n + 1))
        main_label = 1 + int(np.argmax(sizes))
        island = ndi.binary_dilation(labels == main_label, structure=np.ones((3, 3)), iterations=2) & land
        land = island

    height_m = np.where(land, np.maximum(elev, 0.0), args.sea_floor).astype(np.float32)

    # --- smooth, crop, resize ----------------------------------------------
    if args.smooth > 0:
        height_m = ndi.median_filter(height_m, size=7)
        sm = ndi.gaussian_filter(height_m, args.smooth)
        # don't let the smoothing lift the sea or flatten the coast
        height_m = np.where(land, sm, args.sea_floor)

    ys, xs = np.where(land)
    pad = 12
    cy0, cy1 = max(ys.min() - pad, 0), min(ys.max() + pad + 1, h)
    cx0, cx1 = max(xs.min() - pad, 0), min(xs.max() + pad + 1, w)
    crop = height_m[cy0:cy1, cx0:cx1]

    side = max(crop.shape)
    square = np.full((side, side), args.sea_floor, np.float32)
    oy, ox = (side - crop.shape[0]) // 2, (side - crop.shape[1]) // 2
    square[oy:oy + crop.shape[0], ox:ox + crop.shape[1]] = crop

    resized = Image.fromarray(square, mode="F").resize((args.size, args.size), Image.LANCZOS)
    out_m = np.clip(np.asarray(resized), 0, args.max_height)
    out16 = np.round(out_m / args.max_height * 65535.0).astype("<u2")

    # --- write --------------------------------------------------------------
    os.makedirs(args.out, exist_ok=True)
    Image.fromarray(out16).save(os.path.join(args.out, "sicily_heightmap.png"))
    out16.tofile(os.path.join(args.out, "sicily_heightmap.raw"))
    Image.fromarray((out16 >> 8).astype(np.uint8)).save(os.path.join(args.out, "sicily_preview.png"))

    world_km = side * prof["km_per_pixel"]
    meta = {
        "profile": args.profile,
        "size_px": args.size,
        "max_height_m": args.max_height,
        "terrain_width_km": round(world_km, 2),
        "metres_per_sample": round(world_km * 1000.0 / args.size, 2),
        "peak_m_in_data": float(out_m.max()),
        "unity_raw": "16-bit, Windows byte order, resolution = size_px",
    }
    with open(os.path.join(args.out, "sicily_heightmap.json"), "w") as f:
        json.dump(meta, f, indent=2)

    print(f"wrote {args.out}")
    print(json.dumps(meta, indent=2))


if __name__ == "__main__":
    main()
