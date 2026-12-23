"""Bakes the Chinese and Japanese letters: Noto Sans SC and JP Bold (SIL OFL, tools/guide/zh/fonts/OFL-NotoSansCJK.txt).

- Resources/Guide/zh/NotoSansSC.gbf: Latin letters and all 6,763 characters of GB 2312. Its second half is needed for
  place names: the Zhen of Shenzhen is in it.
- Resources/Guide/zh/NotoSansJP.gbf: kana, and the everyday kanji (JIS level 1) that the Chinese font doesn't have.

A character in neither draws as "?". Run from the repository root:  python tools/guide/zh/make_font.py [em]
"""
import os
import struct
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.join("tools", "guide"))
import make_assets as m  # noqa: E402

EM = int(sys.argv[1]) if len(sys.argv) > 1 else 72
PUNCTUATION = "\u3001\u3002\u30fb\u30fc\u3005\u300c\u300d\u300e\u300f\u3010\u3011\uff08\uff09\uff0c\uff1a\uff1f\uff01\uff0f"


def coded(codec, first, last):
    """The characters a two-byte code has between two lead bytes, in Unicode order."""
    out = []
    for code in range(0x4E00, 0xA000):
        b = chr(code).encode(codec, "ignore")
        if len(b) == 2 and first <= b[0] <= last:
            out.append(chr(code))
    return out


def bake(source, out, chars):
    font = ImageFont.truetype(os.path.join("tools", "guide", "zh", "fonts", source), EM)
    glyphs, data = [], []
    for ch in chars:
        if ch != " " and not m.has_glyph(font, ch):
            print("  not in", source, ch)
            continue
        l, t, r, b = font.getbbox(ch, anchor="ls")
        w, h, runs = max(0, r - l), max(0, b - t), b""
        if w > 0 and h > 0 and ch != " ":
            img = Image.new("L", (w, h), 0)
            ImageDraw.Draw(img).text((-l, -t), ch, font=font, fill=255, anchor="ls")
            runs = m.glyph_runs(img, w, h)
        else:
            w = h = 0
        glyphs.append((ord(ch), w, h, l, -t, font.getlength(ch), len(runs)))
        data.append(runs)
    path = os.path.join("Resources", "Guide", "zh", out)
    with open(path, "wb") as f:
        f.write(b"GBF1" + struct.pack("<ii", EM, len(glyphs)))
        for g in glyphs:
            f.write(struct.pack("<HhhhhfI", *g))
        f.write(struct.pack("<i", 0))
        for d in data:
            f.write(d)
    m.pack_font(path)
    print(path, len(glyphs), "glyphs,", os.path.getsize(path), "bytes at em", EM)


chinese = coded("gb2312", 0xB0, 0xF7)
have = set(chinese)
kana = [chr(c) for c in range(0x3041, 0x3097)] + [chr(c) for c in range(0x30A1, 0x30FB)]
bake("NotoSansSC-Bold.otf", "NotoSansSC.gbf", m.ASCII + ["\u00b7"] + list(PUNCTUATION[:2]) + list(PUNCTUATION[11:]) + chinese)
bake("NotoSansJP-Bold.otf", "NotoSansJP.gbf", m.ASCII + kana + list(PUNCTUATION[2:11]) + [c for c in coded("euc_jp", 0xB0, 0xCF) if c not in have])
