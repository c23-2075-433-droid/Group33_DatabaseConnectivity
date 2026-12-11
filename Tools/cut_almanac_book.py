"""Cut the Almanac's open book out of its Canva export.

The Canva design "SALINLAHI — Vocabulary Almanac UI" (DAHdPV32CNw) holds the
book on a white page; the Free plan cannot export a transparent PNG, so the
white is removed here instead: every near-white, unsaturated pixel connected to
the image border becomes transparent, the edge is feathered over 2 px and
un-premultiplied against white so no halo is left, and the result is cropped
to the book.

    python3 Tools/cut_almanac_book.py <canva_export.png> Assets/Sprites/ui_almanac_book.png

Needs numpy, scipy and Pillow. Run without -I (Pillow is in user site-packages).
"""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage


def main(src, out):
    im = np.array(Image.open(src).convert("RGB")).astype(np.int16)
    hi, lo = im.max(2), im.min(2)
    candidate = (lo > 225) & ((hi - lo) < 25)
    labels, _ = ndimage.label(candidate)
    border = set(np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))) - {0}
    background = np.isin(labels, list(border))

    alpha = np.clip(ndimage.distance_transform_edt(~background) / 2.0, 0, 1)
    a = alpha[..., None]
    rgb = im.astype(np.float32)
    rgb = np.where(a < 1, (rgb - 255 * (1 - a)) / np.maximum(a, 1e-3), rgb)
    rgba = np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype(np.uint8)

    img = Image.fromarray(rgba)
    img = img.crop(img.getbbox())
    img.save(out)
    print(out, img.size)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
