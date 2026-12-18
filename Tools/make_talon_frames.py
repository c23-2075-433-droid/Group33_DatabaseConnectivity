"""Cut Kylo's "Talon" (trampoline jump) frames out of one Canva strip.

WHERE THE DRAWINGS COME FROM. Art/talon_strip_raw.png is one Canva
generation made from the same references as the climb, slide and ride
(standing_uniform and the slide strip), so it is the same boy. Four poses,
side view:

  talon_1_uniform   crouched, knees deep, arms swung back - ready to jump,
                    and how he lands
  talon_2_uniform   taking off: stretched straight up on his toes, both arms
                    up over his head
  talon_3_uniform   the top of the jump: knees tucked up, arms out, grinning
  talon_4_uniform   coming down: legs straight and together, arms out wide

No trampoline is drawn in them: the painting has one.

WHICH WAY HE FACES. He comes to the trampoline from the carabao, which is to
its RIGHT, so he walks and jumps facing LEFT (walk_frame_*_uniform_left,
Tools/make_left_facing.py). Canva drew these facing right; all four are
mirrored here.

SIZE AND CANVAS. Matched to the climb frames by the hair, centred on his
hips, like the climb, slide and ride. Printed for each frame, from the hips,
in world units at the game's 1.8-unit scale:
  sole   middle of the bottom of his shoes - what lands on the mat

Writes  Assets/Sprites/talon_1_uniform.png ... talon_4_uniform.png
        (with import settings copied from standing_uniform)

Run from the repository root:  python Tools/make_talon_frames.py
"""
import os
import sys

import numpy as np
from PIL import Image, ImageOps

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit_seated_pose import split_columns                     # noqa: E402
from look_down import meta_for                                # noqa: E402
from make_akyat_frames import hair, hips, sealed_cut          # noqa: E402
from make_dausdos_frames import navy_shorts, separate         # noqa: E402
from make_uwian_canva_frames import drop_crumbs               # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Art")
SPRITES = os.path.join(ROOT, "Assets", "Sprites")
STRIP = "talon_strip"
META_FROM = "standing_uniform"
MARGIN = 30
GAME_SCALE = 1.8 / (745 / 120.0)
PPU = 120.0


def skin(rgba):
    a = np.asarray(rgba).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (a[..., 3] > 128) & (r > 200) & (g > 140) & (g < 215) & (b > 90) & (b < 180) & (r > b + 50)


def main():
    climb = [Image.open(os.path.join(SPRITES, "akyat_%d_uniform.png" % i)).convert("RGBA")
             for i in range(1, 12)]
    ref_hair = float(np.median([np.sqrt(np.prod(hair(c))) for c in climb]))

    src = Image.open(os.path.join(ART, STRIP + "_raw.png")).convert("RGB")
    figs = []
    for x0, x1 in split_columns(src):
        crop = src.crop((max(0, x0 - 24), 0, min(src.size[0], x1 + 25), src.size[1]))
        padded = Image.new("RGB", (crop.size[0] + 60, crop.size[1] + 60), (254, 254, 254))
        padded.paste(crop, (30, 30))
        cut = drop_crumbs(sealed_cut(padded))
        figs += [(f, x + x0) for f, x in separate(cut)]
    figs.sort(key=lambda f: f[1])
    figs = [ImageOps.mirror(f) for f, _ in figs]          # face left, as he walks in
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
    cx, cy = W / 2.0, H / 2.0
    for i, (big, (hx, hy)) in enumerate(scaled, start=1):
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        canvas.alpha_composite(big, (int(round(cx - hx)), int(round(cy - hy))))
        name = "talon_%d_uniform" % i
        canvas.save(os.path.join(SPRITES, name + ".png"))
        meta_for(name, META_FROM)

        a = np.asarray(canvas)
        sy, sx = np.nonzero(a[..., 3] > 60)
        bottom = sy.max()
        sole_x = sx[sy >= bottom - 10].mean()
        top = sy.min()
        w = lambda x, y: ((x - cx) * unit, (cy - y) * unit)
        print("  %s %dx%d  sole (%.3f, %.3f)  top %.3f"
              % ((name, W, H) + w(sole_x, bottom) + (w(0, top)[1],)))

if __name__ == "__main__":
    main()
