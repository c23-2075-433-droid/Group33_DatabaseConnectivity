"""Left-facing copies of Kylo's walk, standing and blink drawings.

Parke Scene 1's last two words happen on the carabao and the trampoline. He
gets on the carabao facing LEFT, towards its head (Tools/make_sakay_frames.py),
and from there the trampoline is to his left - so for "Talon" he walks left,
bounces, and stands facing left. Every drawing of him walking or standing
faces right; these are the same drawings mirrored, nothing else changed (his
hair, glasses and uniform have no left or right of their own).

Writes  Assets/Sprites/<name>_left.png for walk_frame_1..4_uniform,
        standing_uniform, idle_blink_half_uniform, idle_blink_closed_uniform
        (import settings copied from each original)

Run from the repository root:  python Tools/make_left_facing.py
"""
import os
import sys

from PIL import Image, ImageOps

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from look_down import meta_for    # noqa: E402

SPRITES = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                       "Assets", "Sprites")
NAMES = ["walk_frame_%d_uniform" % i for i in range(1, 5)] + [
    "standing_uniform", "idle_blink_half_uniform", "idle_blink_closed_uniform"]


def main():
    for name in NAMES:
        im = Image.open(os.path.join(SPRITES, name + ".png"))
        out = name + "_left"
        ImageOps.mirror(im).save(os.path.join(SPRITES, out + ".png"))
        meta_for(out, name)
        print("  wrote", out, im.size)


if __name__ == "__main__":
    main()
