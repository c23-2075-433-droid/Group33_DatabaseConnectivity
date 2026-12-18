"""Cut Kylo's "Dausdos" (slide) frames out of one Canva strip.

WHERE THE DRAWINGS COME FROM. Art/dausdos_strip_raw.png is one Canva
generation, made from a reference sheet of standing_uniform,
walk_frame_1_uniform and akyat_11_uniform, so it is the same boy as the
climb. Four poses, side view facing right - the way the blue slide on
park_play_background runs down:

  dausdos_1_uniform   sitting, legs straight out in front, hands beside
                      his hips - sat down at the top of the slide
  dausdos_2_uniform   sliding: leaning back, legs straight down the slope,
                      hands at his sides
  dausdos_3_uniform   sliding, both arms up - the fun part
  dausdos_4_uniform   crouched at the bottom, feet on the ground, hands on
                      his knees - about to stand up

No slide is drawn in them, for the same reason the climb has no stairs: the
painting already has one, and a second would not line up with it.

The raw is the full 1920x1080 export, routed through a copy of "SALINLAHI
Art Export" (Tools/make_guard_push_frames.py explains why).

SIZE. Matched to the CLIMB frames, not to standing_uniform: every akyat
frame is already the right size for the game, and the hair - the one shape
no pose changes - is compared with theirs (median over all eleven). So a
dausdos frame at standing_uniform's localScale is the same boy.

WHERE HE SITS ON THE CANVAS. Centred on his HIPS, the middle of his navy
shorts, like the climb, on one shared canvas. The scene needs to know where
the part of him that touches something is, relative to that centre; this
prints it for each frame, in world units at the game's 1.8-unit scale:

  seat   the underside of his shorts - what rests on the slide (frames 1-3)
  sole   the bottom of his shoes - what rests on the ground (frame 4)

BuildParkeScene1 uses those to put him ON the slide rather than near it.

Writes  Assets/Sprites/dausdos_1_uniform.png ... dausdos_4_uniform.png
        (with import settings copied from standing_uniform)

Run from the repository root:  python Tools/make_dausdos_frames.py
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit_seated_pose import split_columns                     # noqa: E402
from look_down import meta_for                                # noqa: E402
from make_akyat_frames import hair, hips, sealed_cut, sole    # noqa: E402
from make_uwian_canva_frames import drop_crumbs               # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Art")
SPRITES = os.path.join(ROOT, "Assets", "Sprites")
STRIP = "dausdos_strip"
META_FROM = "standing_uniform"
MARGIN = 30
GAME_SCALE = 1.8 / (745 / 120.0)        # standing_uniform's localScale in the scene
PPU = 120.0


def navy_shorts(rgba):
    a = np.asarray(rgba)
    rgb = a[:, :, :3].astype(int)
    navy = (a[:, :, 3] > 128) & (rgb[:, :, 2] > rgb[:, :, 0] + 35) & (rgb[:, :, 2] < 170) \
        & (rgb[:, :, 0] < 90)
    lab, n = ndimage.label(navy)
    sizes = ndimage.sum(navy, lab, range(1, n + 1))
    return lab == int(np.argmax(sizes)) + 1


def separate(cut):
    """Each separate figure in a cut band, with its x position in the band."""
    a = np.asarray(cut)
    solid = a[:, :, 3] > 40
    lab, n = ndimage.label(solid, structure=np.ones((3, 3)))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    big = [i + 1 for i, s in enumerate(sizes) if s > 0.15 * sizes.max()]
    out = []
    for b in big:
        mask = ndimage.binary_dilation(lab == b, iterations=2)
        keep = a.copy()
        keep[..., 3] = np.where(mask, a[..., 3], 0)
        im = Image.fromarray(keep, "RGBA")
        xs = np.nonzero(lab == b)[1]
        out.append((im.crop(im.getbbox()), xs.mean()))
    return out


def main():
    climb = [Image.open(os.path.join(SPRITES, "akyat_%d_uniform.png" % i)).convert("RGBA")
             for i in range(1, 12)]
    ref_hair = float(np.median([np.sqrt(np.prod(hair(c))) for c in climb]))

    src = Image.open(os.path.join(ART, STRIP + "_raw.png")).convert("RGB")
    # Cut each column band, then separate the figures in it by SHAPE, not by
    # a column: the two sliding poses overlap diagonally - frame 3's raised
    # hand reaches back above frame 2's shoes - so no straight cut parts
    # them, but they do not touch, so each is its own connected piece.
    figs = []
    for x0, x1 in split_columns(src):
        crop = src.crop((max(0, x0 - 24), 0, min(src.size[0], x1 + 25), src.size[1]))
        padded = Image.new("RGB", (crop.size[0] + 60, crop.size[1] + 60), (254, 254, 254))
        padded.paste(crop, (30, 30))
        cut = drop_crumbs(sealed_cut(padded))
        figs += [(f, x + x0) for f, x in separate(cut)]
    figs.sort(key=lambda f: f[1])
    figs = [f for f, _ in figs]
    if len(figs) != 4:
        sys.exit("expected 4 figures, found %d" % len(figs))

    k = float(np.median([ref_hair / np.sqrt(np.prod(hair(f))) for f in figs]))
    print("scale from Canva to game pixels: x%.3f" % k)

    scaled = []
    for f in figs:
        big = f.resize((int(round(f.size[0] * k)), int(round(f.size[1] * k))), Image.LANCZOS)
        scaled.append((big, hips(big)))

    half_w = max(max(hx, b.size[0] - hx) for b, (hx, _) in scaled) + MARGIN
    half_h = max(max(hy, b.size[1] - hy) for b, (_, hy) in scaled) + MARGIN
    W, H = int(np.ceil(half_w * 2)), int(np.ceil(half_h * 2))
    unit = GAME_SCALE / PPU
    for i, (big, (hx, hy)) in enumerate(scaled, start=1):
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        canvas.alpha_composite(big, (int(round(W / 2.0 - hx)), int(round(H / 2.0 - hy))))
        name = "dausdos_%d_uniform" % i
        canvas.save(os.path.join(SPRITES, name + ".png"))
        meta_for(name, META_FROM)

        cy = H / 2.0
        ys, xs = np.nonzero(navy_shorts(canvas))
        seat_y = ys.max()
        seat_x = xs[ys >= seat_y - 3].mean()
        print("  %s %dx%d  seat (%.3f, %.3f)  sole %.3f  [world units from hips]"
              % (name, W, H, (seat_x - W / 2.0) * unit, (cy - seat_y) * unit,
                 (cy - sole(canvas)) * unit))


if __name__ == "__main__":
    main()
