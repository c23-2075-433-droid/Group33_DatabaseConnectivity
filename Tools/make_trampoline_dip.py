"""The trampoline's mat, dipped under a landing - for Parke Scene 1's "Talon".

The trampoline is part of park_play_background, so its mat cannot move by
itself. This makes one overlay: the mat as the painting has it, pushed down
into a dip where he lands. MatDip (Assets/Scripts/MatDip.cs) fades it in
when his feet touch and back out as the mat springs back, so the flat mat
under it shows through again.

THE DIP. Seen from above and in front, a dip in a mat shows as:
  - the surface pulled DOWN round the landing point - most at his feet,
    nothing at the rim (the painting's own mat, shifted, so its texture
    stays the painting's);
  - the far side of the dip, which now tilts towards us, catching a little
    light; the near side, tilting away, and the bottom, in shade.
  - faint stretch creases from his feet out towards the rim.
Only the mat itself changes: the blue rim and the grass are left out of the
overlay, so they never move.

LANDING POINT. BuildParkeScene1.TalonMat - (2.30, -2.48) in world units -
in the background's pixels.

Writes  Assets/Sprites/park_trampoline_dip.png (+ .meta, settings copied from
        park_play_background), cropped to the mat. Prints its centre in the
        background's pixels - BuildParkeScene1.MatDipCentrePx.

Run from the repository root:  python Tools/make_trampoline_dip.py
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from look_down import load, save                       # noqa: E402

SRC = "park_play_background"            # 3360x1888
OUT = "park_trampoline_dip"
PX = 174.8                              # background pixels per world unit
LAND = (1680 + 2.30 * PX, 944 + 2.48 * PX)
WINDOW = (slice(1150, 1600), slice(1600, 2600))   # rows, columns round the trampoline
DEPTH = 16.0                            # pixels the surface drops at his feet
REACH = (250.0, 72.0)                   # how far the dip spreads: across, front to back


def mat_mask(img):
    """The black mat: the biggest dark patch round the trampoline, with the
    thin dark outlines it touches (rim lines, grass) opened away, and pulled
    in off the rim's inner edge."""
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    dark = np.zeros(r.shape, bool)
    dark[WINDOW] = (r + g + b < 240)[WINDOW]
    dark = ndimage.binary_opening(dark, np.ones((13, 13)))
    lab, n = ndimage.label(dark)
    sizes = ndimage.sum(dark, lab, range(1, n + 1))
    mat = lab == (np.argmax(sizes) + 1)
    mat = ndimage.binary_fill_holes(mat)
    return ndimage.binary_erosion(mat, np.ones((5, 5)))


def main():
    img = np.array(load(SRC).convert("RGB")).astype(np.float32)
    keep = mat_mask(img)
    h, w = keep.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)

    # How much each point takes part: 1 at his feet, 0 at the dip's reach.
    rho2 = ((xx - LAND[0]) / REACH[0]) ** 2 + ((yy - LAND[1]) / REACH[1]) ** 2
    wgt = np.clip(1 - rho2, 0, 1) ** 2
    wgt *= keep                           # ...and nothing off the mat
    wgt = ndimage.gaussian_filter(wgt, 3) * keep

    # Pulled down: each pixel shows what was above it.
    dy = DEPTH * wgt
    src_y = np.clip(yy - dy, 0, h - 1)
    out = np.empty_like(img)
    for c in range(3):
        out[..., c] = ndimage.map_coordinates(img[..., c], [src_y, xx], order=1, mode="nearest")

    # Shading: the slope front to back. Far side (above his feet, slope
    # rising towards us) catches light; near side and the bottom in shade.
    slope = np.gradient(wgt, axis=0)       # > 0 above the feet, < 0 below
    slope /= max(1e-6, np.abs(slope).max())
    light = np.clip(slope, 0, 1) ** 0.8
    shade = np.clip(-slope, 0, 1) * 0.45 + wgt * 0.55
    sheen = np.array([118.0, 108.0, 132.0])   # the mat's own purple-grey, lit
    out = out * (1 - 0.75 * np.clip(shade, 0, 1)[..., None])
    out = out + light[..., None] * 0.7 * (sheen - out).clip(0)

    # Stretch creases: faint lines from his feet out towards the rim, as the
    # mat's weave pulls taut - strongest part way out, gone at the rim.
    ang = np.arctan2((yy - LAND[1]) * (REACH[0] / REACH[1]), xx - LAND[0])
    rho = np.sqrt(rho2)
    crease = np.zeros_like(wgt)
    for k in range(10):
        a0 = k * np.pi / 5 + np.pi / 10
        d = np.abs(np.angle(np.exp(1j * (ang - a0))))
        crease = np.maximum(crease, np.clip(1 - d / 0.035, 0, 1))
    crease *= np.clip((rho - 0.12) / 0.15, 0, 1) * np.clip(1 - rho, 0, 1) * keep
    # ...and clear of the mat's edge, so the rim's line stays clean.
    crease *= np.clip((ndimage.distance_transform_edt(keep) - 6) / 10, 0, 1)
    crease = ndimage.gaussian_filter(crease, 0.8)

    # The hollow itself, under his feet: a soft darker pool, and along its
    # far edge a lit crescent where the mat bends down towards him - the
    # line that reads as "dip" at a glance.
    hx, hy = LAND[0], LAND[1] + DEPTH * 0.5
    rh = np.sqrt(((xx - hx) / 150.0) ** 2 + ((yy - hy) / 36.0) ** 2)
    pool = np.clip(1 - rh, 0, 1) ** 0.7 * keep
    out = out * (1 - 0.45 * pool[..., None])
    rim = np.clip(1 - np.abs(rh - 1.0) / 0.22, 0, 1) * (yy < hy) * keep
    rim *= np.clip((hy - yy) / 20.0, 0, 1)          # strongest at the back
    rim = ndimage.gaussian_filter(rim, 1.2)
    out = out + rim[..., None] * 0.55 * (sheen - out).clip(0)
    out = out + crease[..., None] * 0.6 * (sheen - out).clip(0)

    # Soft edge on the overlay, so it sits on the painting's mat seamlessly.
    alpha = ndimage.gaussian_filter(keep.astype(np.float32), 1.0)
    alpha = np.where(keep, np.maximum(alpha, 0.5), alpha)
    rgba = np.dstack([out.clip(0, 255).astype(np.uint8),
                      (alpha * 255).clip(0, 255).astype(np.uint8)])
    ys, xs = np.where(alpha > 0.004)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    save(Image.fromarray(rgba[y0:y1, x0:x1], "RGBA"), OUT, SRC)
    print("%s %dx%d, centre in background px: (%.1f, %.1f)"
          % (OUT, x1 - x0, y1 - y0, (x0 + x1) / 2, (y0 + y1) / 2))


if __name__ == "__main__":
    main()
