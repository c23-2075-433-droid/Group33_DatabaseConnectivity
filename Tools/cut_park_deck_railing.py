"""Cut the front of the tower deck's railing out of park_play_background.

Parke Scene 1's climb ends with Kylo standing ON the tower deck - inside its
railing. The painting is one flat picture, so anything drawn over it is in
front of everything in it, and he finished the climb standing in front of the
red rail and blue balusters, as if outside the barrier.

This lifts the parts of the deck that are nearer to the camera than he is -
the two front posts, the red top rail, the blue balusters and the blue bar at
the top of the climbing wall - into their own sprite, pixel for pixel from the
background. Laid exactly over the background it is invisible; put in front of
him once he is over the edge, it puts him behind the railing, with the gaps
between the balusters showing him through them.

The gaps themselves (green foliage, the dark inside of the tower) are left
transparent, so he is seen through them, as he should be.

THE SLIDE CORRIDOR. "Dausdos" walks him from the deck to the top of the blue
slide - along the walkway BEHIND the yellow tube slide, the tower's right
post and the slide platform's blue railing. Everything in that stretch that
is not background (sky, the foliage behind) is in front of him there, so the
second sprite is simply "all of it that is not sky or leaves", from his head
height on the deck down to the walkway's floor. Behind it he is seen from
the chest up over the tube, the way a child walking along it would be.

THE TUBE IN FRONT OF THE SLIDE'S TOP. See tube_front.

Writes  Assets/Sprites/park_deck_railing.png, park_slide_corridor.png and
        park_tube_front.png
        (+ .meta, settings copied from park_play_background), each cropped
        to what it holds. Prints their centres in the background's pixels -
        BuildParkeScene1.RailingCentrePx, CorridorCentrePx, TubeFrontCentrePx.

Run from the repository root:  python Tools/cut_park_deck_railing.py
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from look_down import load, save                       # noqa: E402

SRC = "park_play_background"            # 3360x1888
OUT = "park_deck_railing"

# The part of the deck front he can stand behind, in the background's pixels:
# from the left front post to the right front post, from just above the red
# rail down to the bottom of the blue bar on the climbing wall's top.
X0, X1 = 527, 748
Y0, Y1 = 505, 694
POSTS = [(527, 563), (706, 748)]        # the two front posts, whole height
BAR = (552, 708, 662, 692)              # the blue bar: x0, x1, y0, y1


def main():
    img = np.array(load(SRC)).astype(np.int16)
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    h, w = r.shape

    red = (r > 150) & (r > g + 60) & (r > b + 60)
    blue = (b > r + 40) & (b > g + 10) & (g < 160)   # not the sky
    keep = red | blue

    # Dark outlines belong to whatever they outline.
    dark = (0.299 * r + 0.587 * g + 0.114 * b) < 70
    keep |= dark & ndimage.binary_dilation(keep, iterations=3)
    keep = ndimage.binary_closing(keep, iterations=2)

    for px0, px1 in POSTS:
        keep[Y0:Y1, px0:px1] = True
    bx0, bx1, by0, by1 = BAR
    keep[by0:by1, bx0:bx1] = True

    region = np.zeros_like(keep)
    region[Y0:Y1, X0:X1] = True
    keep &= region

    # Small specks of blue or red in the foliage are not railing.
    lab, n = ndimage.label(keep)
    sizes = ndimage.sum(keep, lab, range(1, n + 1))
    for i, s in enumerate(sizes, start=1):
        if s < 60:
            keep[lab == i] = False

    emit(img, keep, OUT)
    corridor(img)
    tube_front(img)


# The walkway from the tower's right post to the top of the blue slide, from
# just under the tower's roof down to the walkway floor (background pixels).
CX0, CX1 = 745, 1168
CY0, CY1 = 395, 725


def corridor(img):
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    leaves = (g > r + 10) & (g > b + 10)
    sky = (b > r + 40) & (g >= 160)
    keep = ~(leaves | sky)
    keep = ndimage.binary_opening(keep, iterations=1)
    region = np.zeros_like(keep)
    region[CY0:CY1, CX0:CX1] = True
    keep &= region
    lab, n = ndimage.label(keep)
    sizes = ndimage.sum(keep, lab, range(1, n + 1))
    for i, s in enumerate(sizes, start=1):
        if s < 600:                    # a palm trunk, a stray leaf edge
            keep[lab == i] = False
    # Small gaps only - never fill holes: the open side of the tower is a
    # "hole" in this shape, and he walks behind it, seen through it.
    keep = ndimage.binary_closing(keep, iterations=2) & region
    emit(img, keep, "park_slide_corridor")


# The yellow tube where it passes IN FRONT of the top of the blue slide.
# The slide starts under the tower's post and runs down behind the tube's
# right-hand edge, so a boy sitting at its top is partly behind the tube.
# Only the tube (yellow and its brown outline), only beside the slide's top.
TX0, TX1 = 1000, 1172
TY0, TY1 = 664, 930


def tube_front(img):
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    yellow = (r > 170) & (g > 110) & (b < 110) & (r > b + 90)
    outline = (r > b + 30) & (r < 200) & (g < 140) & (b < 90)
    keep = yellow | (outline & ndimage.binary_dilation(yellow, iterations=4))
    region = np.zeros_like(keep)
    region[TY0:TY1, TX0:TX1] = True
    keep = ndimage.binary_closing(keep & region, iterations=2) & region
    lab, n = ndimage.label(keep)
    sizes = ndimage.sum(keep, lab, range(1, n + 1))
    for i, s in enumerate(sizes, start=1):
        if s < 400:
            keep[lab == i] = False
    emit(img, keep, "park_tube_front")


def emit(img, keep, name):
    h, w = keep.shape
    # A one-pixel soft edge, so it sits on him without a jagged cut line.
    alpha = ndimage.gaussian_filter(keep.astype(np.float32), 0.6)
    alpha = np.where(keep, np.maximum(alpha, 0.5), alpha)
    alpha = np.clip(alpha * 255, 0, 255).astype(np.uint8)

    rgba = np.dstack([img[..., :3].astype(np.uint8), alpha])
    ys, xs = np.where(alpha > 0)
    cx0, cx1, cy0, cy1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    out = Image.fromarray(rgba[cy0:cy1, cx0:cx1], "RGBA")
    save(out, name, SRC)

    print("%s %dx%d, centre in background px: (%.1f, %.1f) of %dx%d"
          % (name, out.width, out.height, (cx0 + cx1) / 2, (cy0 + cy1) / 2, w, h))


if __name__ == "__main__":
    main()
