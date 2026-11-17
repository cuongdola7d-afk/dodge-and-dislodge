"""HUD v004 soft drop shadow, 9-slice (Assets/Art/UI/GymHud_v004/HudShadow.png).

    python tools/art/hud_v004_shadow.py

160x160 PNG: rounded rectangle 80x80 (radius 24) at (40,40), black 35 %, Gaussian blur 18 px. Used as a background
image with -unity-slice-* 64 on an element that extends 40 px beyond the frame on every side (Match.uss .d3-shadow);
the element is shifted down to offset the shadow. A .meta is created once (HUD sprite settings) and kept afterwards.
"""
import re, uuid
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
repo = Path(__file__).resolve().parents[2]
out = repo / "Dodge&Dislodge/Assets/Art/UI/GymHud_v004/HudShadow.png"
out.parent.mkdir(parents=True, exist_ok=True)
mask = Image.new("L", (160, 160), 0)
ImageDraw.Draw(mask).rounded_rectangle((40, 40, 120, 120), radius=24, fill=int(255 * 0.35))
mask = mask.filter(ImageFilter.GaussianBlur(18))
img = Image.new("RGBA", (160, 160), (0, 0, 0, 0))
img.putalpha(mask)
img.save(out)
meta = Path(str(out) + ".meta")
if not meta.exists():
    template = (repo / "Dodge&Dislodge/Assets/Art/UI/GymHud_v003/MalePortrait.png.meta").read_text()
    meta.write_bytes(re.sub(r"guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, template, count=1).replace("\r\n", "\n").encode())
print("wrote", out, "max alpha", max(mask.getdata()))
