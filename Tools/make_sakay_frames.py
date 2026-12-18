"""Cut Kylo's "Sakay" (getting on the carabao) frames out of one Canva strip.

WHERE THE DRAWINGS COME FROM. Art/sakay_strip_raw.png is one Canva
generation made from the same references as the climb and the slide
(standing_uniform and the earlier ride strip), so it is the same boy. Five
poses, side view, no carabao drawn (the painting has one):

  sakay_1_uniform   standing beside it, leaning in, both palms flat on its
                    back at his waist - about to get on
  sakay_2_uniform   pushing down on his palms, near knee lifted high,
                    rising onto its back
  sakay_3_uniform   lifted over its back, lowering into the saddle, hands on
                    his knees
  sakay_4_uniform   sat astride, settling, hands on his thighs
  sakay_5_uniform   sat comfortably - the ride - hands resting on his
                    thighs, smiling

His hands are only ever on its back or on his own legs: never forward, never
near its horns.

WHICH WAY HE FACES. The carabao on park_play_background faces LEFT; a rider
faces its head, so these face left. Canva drew them facing right; ALL FIVE
are mirrored here, so the whole getting-on reads one way. (His hair, glasses
and uniform have no left or right of their own.)

SIZE. Matched to the climb frames by the hair, as for the slide.

WHERE HE SITS ON THE CANVAS. Centred on his hips. Printed for each frame,
from the hips, in world units at the game's 1.8-unit scale:
  seat   the bottom of his seat - the back of his shorts, where they meet
         the saddle (the frames he sits in)
  sole   the middle of the bottom of his shoes
  hands  his palm: the lowest point of his near arm - what presses on the
         carabao's back (frames 1-2)
and a picture of each with the points marked, Art/sakay_points_preview.png.

Writes  Assets/Sprites/sakay_1_uniform.png ... sakay_5_uniform.png
        (with import settings copied from standing_uniform)

Run from the repository root:  python Tools/make_sakay_frames.py
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageOps
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit_seated_pose import split_columns                     # noqa: E402
from look_down import meta_for                                # noqa: E402
from make_akyat_frames import hair, hips, sealed_cut          # noqa: E402
from make_dausdos_frames import navy_shorts, separate         # noqa: E402
from make_uwian_canva_frames import drop_crumbs               # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Art")
SPRITES = os.path.join(ROOT, "Assets", "Sprites")
STRIP = "sakay_strip"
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
    figs = [ImageOps.mirror(f) for f, _ in figs]          # face the carabao's head
    if len(figs) != 5:
        sys.exit("expected 5 figures, found %d" % len(figs))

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
    sheet = []
    for i, (big, (hx, hy)) in enumerate(scaled, start=1):
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        canvas.alpha_composite(big, (int(round(cx - hx)), int(round(cy - hy))))
        name = "sakay_%d_uniform" % i
        canvas.save(os.path.join(SPRITES, name + ".png"))
        meta_for(name, META_FROM)

        w = lambda x, y: ((x - cx) * unit, (cy - y) * unit)
        seat, sole_pt, hand = points(canvas)
        sheet.append((canvas, seat, sole_pt, hand))
        print("  %s %dx%d  seat (%.3f, %.3f)  sole (%.3f, %.3f)  hands (%.3f, %.3f)"
              % ((name, W, H) + w(*seat) + w(*sole_pt) + w(*hand)))

    preview = Image.new("RGBA", (W * len(sheet), H), (205, 230, 205, 255))
    d = ImageDraw.Draw(preview)
    for i, (canvas, *pts) in enumerate(sheet):
        preview.alpha_composite(canvas, (i * W, 0))
        for (x, y), col in zip(pts, [(220, 0, 0), (0, 0, 220), (240, 140, 0)]):
            d.ellipse((i * W + x - 9, y - 9, i * W + x + 9, y + 9), outline=col, width=4)
    preview.resize((preview.width // 2, H // 2)).save(os.path.join(ART, "sakay_points_preview.png"))


def points(canvas):
    """seat, sole and hand, in canvas pixels. Facing left: his back is +x."""
    a = np.asarray(canvas)
    shorts = navy_shorts(canvas)
    ys, xs = np.nonzero(shorts)
    # Seat: the bottom of the back third of his shorts.
    back = xs >= xs.min() + 0.66 * (xs.max() - xs.min())
    seat_y = ys[back].max()
    seat_x = xs[back & (ys >= seat_y - 6)].mean()
    # Sole: the middle of the lowest ink.
    sy, sx = np.nonzero(a[..., 3] > 60)
    bottom = sy.max()
    sole_x = sx[sy >= bottom - 10].mean()
    # Hand: the lowest point of the arm - the skin shape that starts at
    # his sleeve, between his chin and his shorts, and ends above the
    # bottom of his shorts.
    sk = skin(canvas)
    rgb = a[..., :3].astype(int)
    white = (a[..., 3] > 128) & (rgb.min(axis=2) > 215)
    wl, wn = ndimage.label(white)
    shirt = wl == int(np.argmax(ndimage.sum(white, wl, range(1, wn + 1)))) + 1
    near_shirt = ndimage.binary_dilation(shirt, iterations=4)
    lab, n = ndimage.label(sk)
    best, arm = -1, None
    for k in range(1, n + 1):
        ky, kx = np.nonzero(lab == k)
        if len(ky) < 400:
            continue
        top, low = ky.min(), ky.max()
        # An arm ends above the bottom of his shorts; a leg runs on below.
        # ...and comes out of his shirt's sleeve (a raised knee does not).
        if not near_shirt[ky, kx].any():
            continue
        if ys.min() - 260 < top < ys.min() and top + 60 < low < ys.max() and len(ky) > best:
            best, arm = len(ky), (ky, kx)
    if arm is None:
        hand = (float(cx_of(a)), float(ys.min()))
    else:
        ky, kx = arm
        low = ky.max()
        hand = (float(kx[ky >= low - 12].mean()), float(low - 8))
    return (float(seat_x), float(seat_y)), (float(sole_x), float(bottom)), hand


def cx_of(a):
    return a.shape[1] / 2.0

if __name__ == "__main__":
    main()
