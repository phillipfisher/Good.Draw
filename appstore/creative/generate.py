#!/usr/bin/env python3
"""Draw the App Store header and search results image from the game's own art.

python3 appstore/creative/generate.py BUSY_BEE_IPAD_CAPTURE CHROME

Uses the approved icon, the app's stickers and one real iPad capture. Look at both images before committing them:
app_store_images.py only uploads files whose hashes are in creative.json.
Safe areas are Apple's, checked 25 December 2026: header 1402x962 at (1921, 660) of 5244x2950, search 2168x1030 at (836, 765) of 3840x2560.
"""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
STICKERS = ROOT / "src/Good.Draw.App/Resources/Raw/content/stickers"
OUT = ROOT / "appstore/assets"
STYLE = """
*{margin:0;box-sizing:border-box}
body{overflow:hidden;position:relative;color:#fff;font-family:'Segoe UI Variable Display','Segoe UI',sans-serif;
background:radial-gradient(circle at 8% 4%,#0a4f97 0,transparent 42%),radial-gradient(circle at 100% 100%,#9a18e0 0,transparent 55%),radial-gradient(circle at 45% 45%,#141a6e 0,#070a3c 60%,#05062a 100%)}
body>*{position:absolute}
.sticker{filter:drop-shadow(0 0 0 #fff) drop-shadow(7px 0 0 #fff) drop-shadow(-7px 0 0 #fff) drop-shadow(0 7px 0 #fff) drop-shadow(0 -7px 0 #fff) drop-shadow(0 16px 22px #0007)}
.icon{border-radius:22.5%;box-shadow:0 0 0 5px #6376a1}
h1{font-weight:700;letter-spacing:-.02em;line-height:1}
p{line-height:1.15}
"""


def sticker(name, x, y, size, turn=0):
    return f'<img class="sticker" src="{(STICKERS / name / "color.png").as_uri()}" style="left:{x - size // 2}px;top:{y - size // 2}px;width:{size}px;transform:rotate({turn}deg)">'


def strokes(width, height, paths, thickness):
    colors = ("#00c2ff", "#ff3d8b", "#ff8a1f", "#ffd21a")
    lines = "".join(f'<path d="{p}" stroke="{c}"/>' for p, c in zip(paths, colors))
    return f'<svg style="left:0;top:0" width="{width}" height="{height}" fill="none" stroke-linecap="round" stroke-width="{thickness}">{lines}</svg>'


def header():
    icon = (ROOT / "design/brand/appicon-1024.png").as_uri()
    sweep = [f"M-200 {2060 + i * 170} C900 {1500 + i * 170} 1500 {2120 + i * 130} 2622 {2080 + i * 130} S4400 {2300 + i * 170} 5444 {1500 + i * 170}" for i in range(4)]
    art = [("rainbow", 760, 640, 620, -6), ("butterfly", 1480, 1120, 500, 12), ("bee", 1500, 330, 430, -8), ("fox", 700, 1430, 600, -5),
           ("whale", 4460, 1400, 620, 5), ("star", 3700, 1130, 440, 10), ("rocket", 4640, 620, 580, 24), ("planet", 3860, 420, 480, -8),
           ("mushroom", 1500, 1880, 440, -8), ("sunflower", 3740, 1860, 480, 8), ("moon", 2622, 300, 340, -10),
           ("balloon", 180, 940, 480, -8), ("kite", 5090, 1060, 440, 10)]
    return (5244, 2950), strokes(5244, 2950, sweep, 105) + "".join(sticker(*a) for a in art) + f'''
<img class="icon" src="{icon}" style="left:2442px;top:680px;width:360px">
<h1 style="left:1921px;width:1402px;top:1110px;text-align:center;font-size:246px">Good Draw</h1>
<p style="left:1921px;width:1402px;top:1420px;text-align:center;font-size:104px;color:#d9e6ff">Draw, color &amp; create freely</p>'''


def search(capture):
    icon = (ROOT / "design/brand/appicon-1024.png").as_uri()
    sweep = [f"M-200 {1990 + i * 120} C700 {1700 + i * 120} 1500 {2150 + i * 95} 2300 {1980 + i * 105} S3500 {1900 + i * 120} 4040 {1500 + i * 120}" for i in range(4)]
    art = [("butterfly", 420, 560, 420, -12), ("star", 1080, 380, 300, 10), ("rainbow", 2500, 330, 440, 5), ("rocket", 3440, 560, 440, 22),
           ("fox", 420, 1500, 460, -5), ("mushroom", 3440, 1530, 400, 8)]
    return (3840, 2560), strokes(3840, 2560, sweep, 78) + "".join(sticker(*a) for a in art) + f'''
<img class="icon" src="{icon}" style="left:852px;top:840px;width:200px">
<h1 style="left:1092px;top:880px;font-size:122px;color:#d9e6ff">Good Draw</h1>
<h1 style="left:852px;top:1110px;font-size:176px;line-height:1.08">Draw, color<br>&amp; create</h1>
<p style="left:852px;top:1560px;font-size:80px;color:#d9e6ff">No ads. Works offline.</p>
<img src="{capture.as_uri()}" style="left:1944px;top:888px;width:1040px;height:779px;object-fit:cover;border-radius:64px;box-shadow:0 0 0 5px #6376a1,0 24px 60px #0008">'''


def main(source, chrome):
    record = {"version": json.loads((ROOT / "appstore/listing.json").read_text(encoding="utf-8"))["version"], "images": {},
              "capture": {"screen": "iPad 03-coloring", "sha256": hashlib.sha256(Path(source).read_bytes()).hexdigest()}}
    (OUT / "creative").mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as temp:
        temp = Path(temp)
        with Image.open(source) as shot:
            assert shot.size == (2048, 2732), "Expected the 13-inch iPad capture"
            shot.convert("RGB").crop((0, 706, 2048, 2240)).save(temp / "capture.png")
        for name, (size, body) in {"header": header(), "search": search(temp / "capture.png")}.items():
            page = temp / f"{name}.html"
            page.write_text(f'<!doctype html><meta charset="utf-8"><style>{STYLE}html,body{{width:{size[0]}px;height:{size[1]}px}}</style>{body}', encoding="utf-8")
            subprocess.run([chrome, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1", "--allow-file-access-from-files", f"--user-data-dir={temp / 'chrome'}",
                            f"--window-size={size[0]},{size[1]}", f"--screenshot={temp / (name + '.png')}", page.as_uri()], check=True, capture_output=True, timeout=120)
            target = OUT / "creative" / f"{name}.png"
            with Image.open(temp / f"{name}.png") as image:
                assert image.size == size, image.size
                image.convert("RGB").save(target, optimize=True)
            record["images"][name] = hashlib.sha256(target.read_bytes()).hexdigest()
    (OUT / "creative.json").write_text(json.dumps(record, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(*sys.argv[1:])
