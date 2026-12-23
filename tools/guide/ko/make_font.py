"""Bakes Resources/Guide/ko/NotoSansKR.gbf: Noto Sans KR Bold (SIL OFL, tools/guide/ko/fonts/OFL-NotoSansKR.txt) with
Latin letters and the 2,350 Hangul syllables of KS X 1001, which cover nearly every Korean place name. A syllable
outside that set draws as "?" like any letter a font doesn't have.

Run from the repository root:  python tools/guide/ko/make_font.py [em]
"""
import os
import struct
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.join("tools", "guide"))
import make_assets as m  # noqa: E402

FONT = os.path.join("tools", "guide", "ko", "fonts", "NotoSansKR-Bold.otf")
OUT = os.path.join("Resources", "Guide", "ko", "NotoSansKR.gbf")
EM = int(sys.argv[1]) if len(sys.argv) > 1 else 80


def common_hangul():
    """The syllables KS X 1001 (EUC-KR) has: exactly the 2,350 in everyday use."""
    out = []
    for code in range(0xAC00, 0xD7A4):
        ch = chr(code)
        try:
            # Python spells the other 8,822 syllables as 8-byte make-up sequences; the real KS X 1001 ones are 2 bytes.
            if len(ch.encode("euc_kr")) == 2:
                out.append(ch)
        except UnicodeEncodeError:
            pass
    return out


def main():
    font = ImageFont.truetype(FONT, EM)
    chars = m.ASCII + [c for c in m.ACCENTED if m.has_glyph(font, c)] + common_hangul() + ["·"]
    glyphs, data = [], []
    for ch in chars:
        l, t, r, b = font.getbbox(ch, anchor="ls")
        w, h = max(0, r - l), max(0, b - t)
        runs = b""
        if w > 0 and h > 0 and ch != " ":
            img = Image.new("L", (w, h), 0)
            ImageDraw.Draw(img).text((-l, -t), ch, font=font, fill=255, anchor="ls")
            runs = m.glyph_runs(img, w, h)
        else:
            w = h = 0
        glyphs.append((ord(ch), w, h, l, -t, font.getlength(ch), len(runs)))
        data.append(runs)

    with open(OUT, "wb") as f:
        f.write(b"GBF1" + struct.pack("<ii", EM, len(glyphs)))
        for g in glyphs:
            f.write(struct.pack("<HhhhhfI", *g))
        f.write(struct.pack("<i", 0))   # no kerning: Hangul is set on a fixed grid
        for d in data:
            f.write(d)
    m.pack_font(OUT)
    print(OUT, len(glyphs), "glyphs,", os.path.getsize(OUT), "bytes at em", EM)


if __name__ == "__main__":
    main()
