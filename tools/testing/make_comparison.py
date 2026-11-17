"""Build labelled side-by-side comparison sheets inside one preview-change folder.

Usage: python make_comparison.py <change folder>

For every angle <goc> found in the folder:
  truoc_<goc>.png + sau_<goc>.png            -> SO-SANH_<goc>.png   (TRUOC | SAU)
  ... + thamchieu_<goc>.png (reference copy)  -> SO-SANH_<goc>.png   (TRUOC | SAU | THAM CHIẾU)
  sau_<goc>.png + thamchieu_<goc>.png only    -> SO-SANH_<goc>.png   (SAU | THAM CHIẾU; a screen that did not exist)
  A_<goc>.png + B_<goc>.png [+ C_.. D_..]     -> SO-SANH_<goc>.png   (A | B | C ...)
Optional labels: a file NHAN.txt with lines "A=text" / "truoc=text" replaces the default panel captions.
Existing SO-SANH files are rebuilt (they are derived files); source images are never modified.
Needs Python 3 with Pillow (already installed on the main PC). No other dependency.
"""
import re
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

PANEL_WIDTH_PAIR = 1920      # two panels: keep full size
PANEL_WIDTH_MANY = 1280      # three or more panels
BAR = 72
BACK = (24, 30, 44)
TEXT = (255, 248, 230)
GAP = 6


def font(size):
    for name in ("arialbd.ttf", "arial.ttf", "segoeui.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def labels(folder):
    result = {"truoc": "TRƯỚC", "sau": "SAU", "thamchieu": "THAM CHIẾU"}
    file = folder / "NHAN.txt"
    if file.is_file():
        for line in file.read_text(encoding="utf-8").splitlines():
            if "=" in line:
                key, value = line.split("=", 1)
                result[key.strip()] = value.strip()
    return result


def sheet(paths, captions, target):
    width = PANEL_WIDTH_PAIR if len(paths) == 2 else PANEL_WIDTH_MANY
    panels = []
    for path in paths:
        image = Image.open(path).convert("RGB")
        if image.width != width:
            image = image.resize((width, round(image.height * width / image.width)), Image.LANCZOS)
        panels.append(image)
    height = max(p.height for p in panels)
    out = Image.new("RGB", (width * len(panels) + GAP * (len(panels) - 1), height + BAR), BACK)
    draw = ImageDraw.Draw(out)
    face = font(40)
    for index, (panel, caption) in enumerate(zip(panels, captions)):
        x = index * (width + GAP)
        out.paste(panel, (x, BAR))
        box = draw.textbbox((0, 0), caption, font=face)
        draw.text((x + (width - (box[2] - box[0])) // 2, (BAR - (box[3] - box[1])) // 2 - box[1]), caption, fill=TEXT, font=face)
    out.save(target)


def main():
    folder = Path(sys.argv[1])
    if not folder.is_dir():
        raise SystemExit("not a folder: %s" % folder)
    names = labels(folder)
    made = []
    pairs = {}
    for file in folder.glob("*.png"):
        m = re.match(r"^(truoc|sau|thamchieu|[A-D])_(.+)\.png$", file.name)
        if m:
            pairs.setdefault(m.group(2), {})[m.group(1)] = file
    for angle, found in sorted(pairs.items()):
        letters = [k for k in ("A", "B", "C", "D") if k in found]
        if len(letters) >= 2:
            keys = letters
        elif "truoc" in found and "sau" in found:
            keys = ["truoc", "sau"] + (["thamchieu"] if "thamchieu" in found else [])
        elif "sau" in found and "thamchieu" in found:
            keys = ["sau", "thamchieu"]  # a new screen: nothing to show as TRUOC
        else:
            continue
        target = folder / ("SO-SANH_%s.png" % angle)
        sheet([found[k] for k in keys], [names.get(k, k) for k in keys], target)
        made.append(target.name)
    print("SO-SANH: %d" % len(made))
    for name in made:
        print(name)


if __name__ == "__main__":
    main()
