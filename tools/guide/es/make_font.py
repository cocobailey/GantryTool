"""Bakes Resources/Guide/es/TransportMediumEs.gbf: Transport Medium with accented letters for Spanish (and Catalan and
Galician place names). Transport Medium has none; Transport Heavy, the same design in a bolder weight, has them all. Each
accented letter is Medium's base letter with Heavy's accent, thinned a little to Medium's weight and placed the same
way relative to the letter. The UK fonts are left as they are.

Run from the repository root:  python tools/guide/es/make_font.py
"""
import os
import struct
import sys
import unicodedata

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.join("tools", "guide"))
import make_assets as m  # noqa: E402

MEDIUM = os.path.join("tools", "guide", "uk", "fonts", "TransportMedium.ttf")
HEAVY = os.path.join("tools", "guide", "uk", "fonts", "TransportHeavy.ttf")
OUT = os.path.join("Resources", "Guide", "es", "TransportMediumEs.gbf")
EXTRA = "ÁÉÍÓÚáéíóúÑñÜüÀÈÒàèòÇçÏïÂÊÎÔÛâêîôûÄËÖäëöÃÕãõ·ºª¿¡"
EM = m.EM
CANVAS = EM * 3
ORIGIN = (EM, EM * 2)   # where the baseline starts on the work canvas


def draw(font, text):
    img = Image.new("L", (CANVAS, CANVAS), 0)
    ImageDraw.Draw(img).text(ORIGIN, text, font=font, fill=255, anchor="ls")
    return img


def compose(medium, heavy, ch):
    """The accented letter on the work canvas, and the base letter it's built on; None if it can't be built."""
    if m.has_glyph(medium, ch):
        return draw(medium, ch), ch

    parts = unicodedata.normalize("NFD", ch)
    base = parts[0]
    if len(parts) < 2 or not m.has_glyph(medium, base) or not m.has_glyph(heavy, ch):
        return None, None

    heavy_full, heavy_base = draw(heavy, ch), draw(heavy, base)
    mark = ImageChops.subtract(heavy_full, heavy_base.filter(ImageFilter.MaxFilter(5)))
    box = mark.getbbox()
    if box is None:
        return None, None

    mark = mark.filter(ImageFilter.MinFilter(3))   # Heavy's strokes thinned towards Medium's
    medium_base = draw(medium, base)
    hb, mb = heavy_base.getbbox(), medium_base.getbbox()
    dx = round(((mb[0] + mb[2]) - (hb[0] + hb[2])) / 2)
    below = box[1] >= hb[3] - 2   # a cedilla hangs under the letter; accents sit above it
    dy = (mb[3] - hb[3]) if below else (mb[1] - hb[1])
    shifted = Image.new("L", (CANVAS, CANVAS), 0)
    shifted.paste(mark, (dx, dy))
    return ImageChops.lighter(medium_base, shifted), base


def main():
    medium = ImageFont.truetype(MEDIUM, EM)
    heavy = ImageFont.truetype(HEAVY, EM)
    chars = m.ASCII + [c for c in EXTRA if c not in m.ASCII]
    glyphs, data, bases = [], [], {}
    for ch in chars:
        if ch == " ":
            glyphs.append((ord(ch), 0, 0, 0, 0, medium.getlength(" "), 0))
            data.append(b"")
            bases[ch] = ch
            continue

        img, base = compose(medium, heavy, ch)
        if img is None:
            print("skipped", ch)
            continue

        bases[ch] = base
        box = img.getbbox()
        if box is None:
            continue

        crop = img.crop(box)
        w, h = crop.size
        runs = m.glyph_runs(crop, w, h)
        left, top = box[0] - ORIGIN[0], ORIGIN[1] - box[1]
        glyphs.append((ord(ch), w, h, left, top, medium.getlength(base), len(runs)))
        data.append(runs)

    kerns = []
    letters = [c for c in bases if c != " "]
    single = {c: medium.getlength(bases[c]) for c in bases}
    for a in letters:
        for b in letters:
            k = medium.getlength(bases[a] + bases[b]) - single[a] - single[b]
            if abs(k) >= 0.5:
                kerns.append((ord(a), ord(b), k))

    with open(OUT, "wb") as f:
        f.write(b"GBF1" + struct.pack("<ii", EM, len(glyphs)))
        for g in glyphs:
            f.write(struct.pack("<HhhhhfI", *g))
        f.write(struct.pack("<i", len(kerns)))
        for k in kerns:
            f.write(struct.pack("<HHf", *k))
        for d in data:
            f.write(d)
    print(OUT, len(glyphs), "glyphs,", sum(len(d) for d in data), "glyph bytes,", len(kerns), "kern pairs")


if __name__ == "__main__":
    main()
