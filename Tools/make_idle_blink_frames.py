"""Make Kylo's two blink frames from standing_uniform itself.

The idle animation in Parke Scene 1 (Assets/Scripts/KyloIdle.cs) blinks him
now and then. A blink needs an eyes-half-shut and an eyes-shut drawing, and
there were none. These are NOT new drawings of him: each is standing_uniform
copied pixel for pixel, with only the eye inside the glasses' lens repainted.
Hair, skin, glasses, clothes, outline and canvas size are untouched, so the
frames swap in place on the same SpriteRenderer without anything moving.

  half    the upper half of the eye covered by skin, the lid's edge drawn
          across the middle; the lower half of the eye shows below it
  closed  the whole eye covered by skin, a single soft lid curve where the
          lids meet - the way the art style draws a shut eye

The skin painted over the eye is taken, row by row, from the skin just in
front of the eye inside the same lens, so it carries the same shading.

Writes  Assets/Sprites/idle_blink_half_uniform.png
        Assets/Sprites/idle_blink_closed_uniform.png
        (with import settings copied from standing_uniform)

Run from the repository root:  python Tools/make_idle_blink_frames.py
"""
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from look_down import load, save                       # noqa: E402

SRC = "standing_uniform"

# The eye, inside the lens (pixels of the 214x745 standing_uniform). Its back
# edge is the lens frame itself, at x 160; in front of it, x 174 on, is skin.
EYE_X0, EYE_X1 = 161, 175          # inclusive, exclusive
EYE_Y0, EYE_Y1 = 122, 157
SKIN_X0, SKIN_X1 = 176, 180        # the skin in front of the eye, same lens
SKIN_TOLERANCE = 14                # closer than this to the row's skin = skin
# Round the eye, the pale anti-aliasing between it and the lens frame. Left
# alone it draws a faint ring where the eye was, so it is repainted too - but
# only where it is pale: the dark of the frame itself is never touched.
RIM = 2
FRAME_DARK = 70                    # luminance below this, outside the eye, is frame

LID = np.array([28, 20, 20, 255], dtype=np.float32)    # his eye outline's dark


def row_skin(px, y):
    return np.median(px[y, SKIN_X0:SKIN_X1, :3].astype(np.float32), axis=0)


def cover(px, y0, y1):
    """Paint skin over every non-skin pixel of the eye from row y0 to y1."""
    full = y0 <= EYE_Y0 and y1 >= EYE_Y1
    ry0 = y0 - RIM if y0 <= EYE_Y0 else y0
    ry1 = y1 + RIM if full else y1
    for y in range(ry0, ry1):
        skin = row_skin(px, y)
        for x in range(EYE_X0 - RIM, EYE_X1 + RIM):
            c = px[y, x, :3].astype(np.float32)
            if np.linalg.norm(c - skin) <= SKIN_TOLERANCE:
                continue
            inside = EYE_X0 <= x < EYE_X1 and EYE_Y0 <= y < EYE_Y1
            luma = 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]
            if not inside and luma < FRAME_DARK:
                continue                      # the glasses' frame
            if not inside and luma < float(np.mean(skin)) * 0.75:
                if c[0] > c[2] + 25:
                    continue                  # frame's own soft edge, onto skin
                # Frame blended with the eye's white or iris: blend it with
                # skin instead, so the frame keeps a soft edge.
                k = np.clip((luma - FRAME_DARK) / (float(np.mean(skin)) - FRAME_DARK), 0, 1)
                px[y, x, :3] = LID[:3] * (1 - k) + skin * k
                px[y, x, 3] = 255
                continue
            px[y, x, :3] = skin
            px[y, x, 3] = 255


def stroke(px, points, width):
    """A soft dark line through points, blended over what is there."""
    pts = np.array(points, dtype=np.float32)
    for y in range(EYE_Y0 - 2, EYE_Y1 + 2):
        for x in range(EYE_X0 - 1, EYE_X1 + 1):
            p = np.array([x + 0.5, y + 0.5], dtype=np.float32)
            d = min(seg_dist(p, pts[i], pts[i + 1]) for i in range(len(pts) - 1))
            a = np.clip(width * 0.5 + 0.5 - d, 0.0, 1.0)
            if a > 0:
                px[y, x] = px[y, x] * (1 - a) + LID * a


def seg_dist(p, a, b):
    ab = b - a
    t = np.clip(np.dot(p - a, ab) / max(np.dot(ab, ab), 1e-6), 0.0, 1.0)
    return float(np.linalg.norm(p - (a + t * ab)))


def arc(x0, x1, y_ends, sag, n=8):
    """A lid curve from x0 to x1, dipping by sag in the middle."""
    xs = np.linspace(x0, x1, n)
    return [(x, y_ends + sag * (1 - ((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2))
            for x in xs]


def main():
    base = np.array(load(SRC), dtype=np.float32)

    half = base.copy()
    cover(half, EYE_Y0, 138)
    stroke(half, arc(EYE_X0, EYE_X1 - 1.5, 137.0, 1.0), 2.4)
    save(Image.fromarray(np.clip(half, 0, 255).astype(np.uint8), "RGBA"),
         "idle_blink_half_uniform", SRC)

    closed = base.copy()
    cover(closed, EYE_Y0, EYE_Y1)
    stroke(closed, arc(EYE_X0, EYE_X1 - 1.5, 145.0, 2.5), 2.4)
    save(Image.fromarray(np.clip(closed, 0, 255).astype(np.uint8), "RGBA"),
         "idle_blink_closed_uniform", SRC)

    changed = np.any(closed != base, axis=2)
    ys, xs = np.where(changed)
    print("closed frame: %d pixels changed, all within x %d-%d, y %d-%d"
          % (changed.sum(), xs.min(), xs.max(), ys.min(), ys.max()))


if __name__ == "__main__":
    main()
