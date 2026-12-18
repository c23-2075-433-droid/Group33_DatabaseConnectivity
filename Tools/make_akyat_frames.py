"""Cut Kylo's "Akyat" (climb) frames out of three Canva strips.

WHERE THE DRAWINGS COME FROM. Three Canva generations, four poses each, side
view facing right - the way the stairs on the park_play_background tower
rise. Each strip was generated from the one before it as the reference, so
he stays the same boy across all twelve:

  Art/akyat_strip_1_raw.png   from standing_uniform and walk_frame_1_uniform:
                              standing, looking up with knees bent, reaching
                              up to grip, first foot up onto the step.
  Art/akyat_strip_2_raw.png   from strip 1: four climbing poses, hands and
                              feet alternating, each a little higher.
  Art/akyat_strip_3_raw.png   from strip 2: palms on the ledge pushing up,
                              knee over, crouched on top, standing on top.

No stairs or platform are drawn in them on purpose. The scene's painting
already has both; a second, different set drawn into the sprite would not
line up with them.

The raws are the full 1920x1080 exports: the generation itself is only
served as a thumbnail, so each was put on a 16:9 Canva page and the page was
exported (the same route as Tools/make_uwian_canva_frames.py describes).

SIZE. Every frame is scaled so his HAIR - the one big black shape in every
pose, which arms and legs moving about never change - is as big as it is in
standing_uniform. So a frame drawn at the same localScale as standing_uniform
is the same size boy. One factor per strip, the median of its four poses,
because the four poses of one generation are drawn at one size.

WHERE HE SITS ON THE CANVAS. Every frame is centred on his HIPS - the middle
of his navy shorts - on one shared canvas. The scene moves a single sprite up
the stairs and swaps frames on it; registering by the hips keeps his body
steady from frame to frame while arms and legs move around it, which is what
climbing looks like. HIP_TO_SOLE (printed at the end) is how far below the
hips his soles are when he stands, for putting him on the deck at the end.

Writes  Assets/Sprites/akyat_1_uniform.png ... akyat_12_uniform.png
        (with import settings copied from standing_uniform)

Run from the repository root:  python Tools/make_akyat_frames.py
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit_seated_pose import bleed_edges, split_columns      # noqa: E402
from look_down import SPRITES, meta_for                     # noqa: E402
from make_uwian_canva_frames import clear_pockets, drop_crumbs  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Art")
STRIPS = ["akyat_strip_1", "akyat_strip_2", "akyat_strip_3"]
META_FROM = "standing_uniform"
POCKET_STRIPS = {"akyat_strip_1"}   # see cut_strip
SEAL_PX = 3        # breaks in his outline up to about twice this are sealed
PAPER_MIN = 236    # every channel at least this: background or its pale halo
HALO_ROUNDS = 2    # how far the background may then creep into the pale rim
MARGIN = 30


def disk(r):
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    return xx * xx + yy * yy <= r * r


def sealed_cut(src):
    """Alpha-cut the white paper without letting it into his white shirt.

    fit_seated_pose.cut_background flood-fills the paper inward and relies on
    his outline to stop it. Canva's outline has BREAKS - along his back on
    frames 5, 10 and 11 - and the fill ran in through them and bit notches
    out of his shirt, which is the same white as the paper.

    So the outline is sealed first. Everything that is not paper-white is
    "ink"; a closing of the ink shuts any break a few pixels wide. Paper is
    then only the white that is still connected to the border of the image.
    White inside the sealed outline - his shirt - can no longer be reached.
    """
    a = np.asarray(src.convert("RGB")).astype(int)
    paper = a.min(axis=2) >= PAPER_MIN
    ink = ndimage.binary_closing(~paper, structure=disk(SEAL_PX))
    lab, _ = ndimage.label(~ink)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge > 0])
    # The closing leaves the paper a few pixels shy of the line all round;
    # let it creep back over pale pixels only, a couple of rounds - not far
    # enough to get back through a sealed break.
    for _ in range(HALO_ROUNDS + SEAL_PX):
        bg |= ndimage.binary_dilation(bg) & paper
    hard = np.where(bg, 0, 255).astype(np.uint8)
    im = Image.fromarray(np.dstack([a.astype(np.uint8), hard]), "RGBA")
    im.putalpha(Image.fromarray(hard).filter(ImageFilter.GaussianBlur(0.6)))
    return bleed_edges(im)


def hair(rgba):
    """Height and width of his hair: the biggest near-black shape."""
    a = np.asarray(rgba)
    rgb = a[:, :, :3].astype(int)
    dark = (a[:, :, 3] > 128) & (rgb.max(axis=2) < 70)
    lab, n = ndimage.label(dark)
    if n == 0:
        raise SystemExit("no hair found")
    sizes = ndimage.sum(dark, lab, range(1, n + 1))
    ys, xs = np.nonzero(lab == int(np.argmax(sizes)) + 1)
    return float(ys.max() - ys.min()), float(xs.max() - xs.min())


def hips(rgba):
    """The middle of his navy shorts, as (x, y)."""
    a = np.asarray(rgba)
    rgb = a[:, :, :3].astype(int)
    navy = (a[:, :, 3] > 128) & (rgb[:, :, 2] > rgb[:, :, 0] + 35) & (rgb[:, :, 2] < 170) \
        & (rgb[:, :, 0] < 90)
    # The shoes are navy too. The shorts are the biggest navy shape.
    lab, n = ndimage.label(navy)
    sizes = ndimage.sum(navy, lab, range(1, n + 1))
    ys, xs = np.nonzero(lab == int(np.argmax(sizes)) + 1)
    return (xs.min() + xs.max()) / 2.0, (ys.min() + ys.max()) / 2.0


def sole(rgba):
    """The lowest row of ink."""
    rows = np.nonzero((np.asarray(rgba)[:, :, 3] > 60).any(axis=1))[0]
    return float(rows.max())


def cut_strip(strip):
    src = Image.open(os.path.join(ART, strip + "_raw.png")).convert("RGB")
    spans = split_columns(src)
    if len(spans) != 4:
        sys.exit("%s: expected 4 figures, found %d: %s" % (strip, len(spans), spans))
    figs = []
    for i, (x0, x1) in enumerate(spans):
        crop = src.crop((max(0, x0 - 24), 0, min(src.size[0], x1 + 25), src.size[1]))
        padded = Image.new("RGB", (crop.size[0] + 60, crop.size[1] + 60), (254, 254, 254))
        padded.paste(crop, (30, 30))
        fig = sealed_cut(padded)
        # Background shut in between his legs or arms. Only on strip 1: its
        # background (254) and his shirt are far enough apart for the test.
        # On strip 2 it took a square out of his back, and on strip 3 -
        # background 253, the same as the shirt - it cut holes all through it.
        if strip in POCKET_STRIPS:
            fig = clear_pockets(fig)
        fig = drop_crumbs(fig)
        figs.append(fig.crop(fig.getbbox()))
    return figs


def main():
    ref = Image.open(os.path.join(SPRITES, META_FROM + ".png")).convert("RGBA")
    ref_h, ref_w = hair(ref)
    ref_hx, ref_hy = hips(ref)
    hip_to_sole_ref = sole(ref) - ref_hy

    cut = []
    for strip in STRIPS:
        figs = cut_strip(strip)
        # Height and width together, so a head tipped back still measures.
        k = float(np.median([np.sqrt(ref_h * ref_w / np.prod(hair(f))) for f in figs]))
        cut += [(f, k) for f in figs]

    # The hair lines the strips up with EACH OTHER. It cannot set the size
    # itself: Canva draws him with a smaller head for his body than the game
    # art does, so a hair-matched Canva Kylo is a quarter taller than
    # standing_uniform. The first and last frames stand upright, so they set
    # the size: crown to sole, the same as standing_uniform's.
    ref_body = sole(ref) - np.nonzero((np.asarray(ref)[:, :, 3] > 60).any(axis=1))[0].min()
    g = float(np.mean([ref_body / (f.size[1] * k) for f, k in (cut[0], cut[-1])]))
    print("hair match then x%.3f to standing_uniform's height" % g)

    scaled = []
    for f, k in cut:
        s = k * g
        big = f.resize((int(round(f.size[0] * s)), int(round(f.size[1] * s))), Image.LANCZOS)
        scaled.append((big, hips(big)))

    # One canvas for all twelve, centred on the hips, big enough for the
    # furthest reach in any direction.
    half_w = max(max(hx, b.size[0] - hx) for b, (hx, _) in scaled) + MARGIN
    half_h = max(max(hy, b.size[1] - hy) for b, (_, hy) in scaled) + MARGIN
    W, H = int(np.ceil(half_w * 2)), int(np.ceil(half_h * 2))
    for i, (big, (hx, hy)) in enumerate(scaled, start=1):
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        canvas.alpha_composite(big, (int(round(W / 2.0 - hx)), int(round(H / 2.0 - hy))))
        name = "akyat_%d_uniform" % i
        canvas.save(os.path.join(SPRITES, name + ".png"))
        meta_for(name, META_FROM)
        print("  wrote %s (%dx%d)" % (name, W, H))

    last, (_, lhy) = scaled[-1]
    print("canvas %dx%d px; standing_uniform is %dx%d" % (W, H, ref.size[0], ref.size[1]))
    print("HIP_TO_SOLE: last frame %.1f px, standing_uniform %.1f px"
          % (sole(last) - lhy, hip_to_sole_ref))


if __name__ == "__main__":
    main()
