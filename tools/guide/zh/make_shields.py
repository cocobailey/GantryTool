"""Draws the Chinese expressway shields (GB 5768.2: green, a red or yellow band across the top with its kind in Chinese)
to tools/guide/zh/*.png and bakes them. Run from the repository root:  python tools/guide/zh/make_shields.py
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.join("tools", "guide"))
import make_assets as m  # noqa: E402

S = 1024
m.OUT = os.path.join("Resources", "Guide", "zh")
font = ImageFont.truetype(os.path.join("tools", "guide", "zh", "fonts", "NotoSansSC-Bold.otf"), 150)
for name, band, ink, words in (("expressway-g", "#d8261c", "#ffffff", "国家高速"), ("expressway-s", "#ffd500", "#000000", "省级高速")):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, S - 1, S - 1], 130, fill="#ffffff")
    d.rounded_rectangle([40, 40, S - 41, S - 41], 95, fill="#1a5c40")
    d.rounded_rectangle([40, 40, S - 41, 330], 95, fill=band)
    d.rectangle([40, 200, S - 41, 300], fill=band)
    d.rectangle([40, 300, S - 41, 335], fill="#1a5c40")
    for i, ch in enumerate(words):
        d.text((S / 2 + (i - 1.5) * 205, 172), ch, font=font, fill=ink, anchor="mm")
    path = os.path.join("tools", "guide", "zh", name + ".png")
    img.resize((512, 512), Image.LANCZOS).save(path)
    m.bake_picture(path)
