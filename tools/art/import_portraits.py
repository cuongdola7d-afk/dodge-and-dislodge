"""Import HUD portraits: chroma-key, align, export transparent PNGs into the Unity project.

    python tools/art/import_portraits.py                 (from the repo root; defaults below)
    python tools/art/import_portraits.py --art "F:/Dodge&Dislodge/DodgeDislodge_Art/Portraits" --size 512

For every <hairId>.png in <art>/base (rendered by Assets/Editor/PortraitBaseTools.cs, Temp/PortraitBase.request):
  source = <art>/ai/<hairId>.png when it exists (hand/AI paint-over), otherwise <art>/base/<hairId>.png.
  1. Canvas: the source is scaled to the base width (aspect kept) and padded/cropped vertically to the base canvas,
     so paint-overs delivered at another size or aspect still line up.
  2. Key out flat magenta #FF00FF: alpha from the magenta excess min(R,B)-G, soft 1-px edge, background colour
     removed from edge pixels (un-mix), then remaining purple spill clamped inside an edge band only.
  3. Align (paint-overs only): the opaque bounding box of the source is moved onto the opaque bounding box of the
     keyed base (top edge and horizontal centre). It is also scaled when a bounding-box side that does not touch the
     canvas edge in BOTH images gives a measurable size ratio (the base head touches left/right/bottom, so usually only
     the canvas normalisation of step 1 applies).
  4. Resize to --size (premultiplied, Lanczos) and write Assets/Art/UI/Portraits_v001/<hairId>.png.
     A .meta is created once (TextureImporter settings of the existing HUD portraits, mipmaps on, clamp) and then kept,
     so GUIDs never change on re-import.
  5. Rewrite Assets/Resources/HudPortraits.asset (M6bHudPortraits): hair id -> texture, Painted = came from ai/.
Prints which images are AI/paint-over and which are base. Unity must then refresh (Editor-Control.ps1 -Action Refresh).
"""
import argparse, re, sys, uuid
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

REPO = Path(__file__).resolve().parents[2]
PROJECT = REPO / "Dodge&Dislodge"
OUT = PROJECT / "Assets/Art/UI/Portraits_v001"
TABLE = PROJECT / "Assets/Resources/HudPortraits.asset"
SCRIPT_META = PROJECT / "Assets/Scripts/M6b/M6bHudPortraits.cs.meta"
META_TEMPLATE = PROJECT / "Assets/Art/UI/GymHud_v003/MalePortrait.png.meta"


def load(path, canvas):
    im = Image.open(path).convert("RGB")
    w, h = canvas
    if im.size != canvas:  # step 1: fit width, keep aspect, pad/crop vertically (anchored at the top)
        scale = w / im.width
        im = im.resize((w, max(1, round(im.height * scale))), Image.LANCZOS)
        pad = Image.new("RGB", canvas, (255, 0, 255))
        pad.paste(im.crop((0, 0, w, min(h, im.height))), (0, 0))
        im = pad
    return np.asarray(im).astype(np.float32) / 255.0


def key(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    excess = np.minimum(r, b) - g                        # 1 for pure magenta, <= ~0.1 for every character colour
    alpha = np.clip((0.92 - excess) / (0.92 - 0.14), 0, 1)
    a_img = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))
    alpha = np.asarray(a_img).astype(np.float32) / 255.0   # soft 1-px edge
    magenta = np.array([1.0, 0.0, 1.0], np.float32)
    safe = np.maximum(alpha, 1e-3)[..., None]
    fg = np.clip((rgb - (1 - alpha[..., None]) * magenta) / safe, 0, 1)   # un-mix the flat background
    band = np.asarray(Image.fromarray(((alpha < 0.995) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7))) > 0
    spill = np.clip(np.minimum(fg[..., 0], fg[..., 2]) - np.maximum(fg[..., 1], 0.0) - 0.04, 0, None)
    spill = np.where(band, spill, 0)
    fg[..., 0] -= spill
    fg[..., 2] -= spill
    fg = np.clip(fg, 0, 1)
    fg[alpha <= 0.002] = 0
    return fg, alpha


def bbox(alpha):
    ys, xs = np.nonzero(alpha > 0.5)
    if len(xs) == 0:
        return None
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def align(fg, alpha, ref_box, canvas):
    box = bbox(alpha)
    if box is None or ref_box is None:
        return fg, alpha, "no opaque pixels; not aligned"
    w, h = canvas
    ratios = []
    def free(b, lo, hi, size):
        return b[lo] > 1 and b[hi] < size - 1
    if free(box, 0, 2, w) and free(ref_box, 0, 2, w):
        ratios.append((ref_box[2] - ref_box[0]) / (box[2] - box[0]))
    if free(box, 1, 3, h) and free(ref_box, 1, 3, h):
        ratios.append((ref_box[3] - ref_box[1]) / (box[3] - box[1]))
    s = float(np.mean(ratios)) if ratios else 1.0
    rgba = np.dstack([fg * alpha[..., None], alpha])   # premultiplied for resampling
    im = Image.fromarray((rgba * 255).astype(np.uint8), "RGBA")
    if abs(s - 1) > 0.002:
        im = im.resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
    cx, top = (box[0] + box[2]) / 2 * s, box[1] * s
    rcx, rtop = (ref_box[0] + ref_box[2]) / 2, ref_box[1]
    out = Image.new("RGBA", canvas, (0, 0, 0, 0))
    out.paste(im, (round(rcx - cx), round(rtop - top)))
    a = np.asarray(out).astype(np.float32) / 255.0
    # A source cut by the bottom edge (the neck) must stay cut by it: when scaling/moving left a gap, repeat the last row.
    bottom = round(rtop - top) + round(h * s)
    if box[3] >= h - 1 and bottom < h:
        a[bottom:, :, :] = a[bottom - 1:bottom, :, :]
    alpha2 = a[..., 3]
    fg2 = np.where(alpha2[..., None] > 1e-3, a[..., :3] / np.maximum(alpha2, 1e-3)[..., None], 0)
    return np.clip(fg2, 0, 1), alpha2, "scale %.3f (%s), moved to base top/centre" % (s, "from bbox" if ratios else "canvas only")


def save(fg, alpha, size, path):
    premul = np.dstack([fg * alpha[..., None], alpha])
    im = Image.fromarray((np.clip(premul, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").resize((size, size), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32) / 255.0
    al = a[..., 3:4]
    rgb = np.where(al > 1e-3, a[..., :3] / np.maximum(al, 1e-3), 0)
    Image.fromarray((np.dstack([np.clip(rgb, 0, 1), al]) * 255 + 0.5).astype(np.uint8), "RGBA").save(path)


def ensure_meta(png):
    meta = Path(str(png) + ".meta")
    if meta.exists():
        return re.search(r"guid: ([0-9a-f]{32})", meta.read_text())[1]
    text = META_TEMPLATE.read_text()
    guid = uuid.uuid4().hex
    text = re.sub(r"guid: [0-9a-f]{32}", "guid: " + guid, text, count=1)
    text = text.replace("enableMipMap: 0", "enableMipMap: 1", 1)
    meta.write_bytes(text.replace("\r\n", "\n").encode())
    return guid


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--art", default="F:/Dodge&Dislodge/DodgeDislodge_Art/Portraits")
    ap.add_argument("--size", type=int, default=512)
    args = ap.parse_args()
    art = Path(args.art)
    bases = sorted(p for p in (art / "base").glob("*.png"))
    if not bases:
        sys.exit("no base images in %s (render them with Temp/PortraitBase.request)" % (art / "base"))
    OUT.mkdir(parents=True, exist_ok=True)
    entries = []
    for base_path in bases:
        hair = base_path.stem
        canvas = Image.open(base_path).size
        base_fg, base_alpha = key(load(base_path, canvas))
        ai_path = art / "ai" / (hair + ".png")
        if ai_path.exists():
            fg, alpha = key(load(ai_path, canvas))
            fg, alpha, how = align(fg, alpha, bbox(base_alpha), canvas)
            kind = "AI  "
        else:
            fg, alpha, how, kind = base_fg, base_alpha, "base as is", "BASE"
        png = OUT / (hair + ".png")
        save(fg, alpha, args.size, png)
        guid = ensure_meta(png)
        entries.append((hair, guid, kind.strip() == "AI"))
        print("%s %-40s -> %s  [%s]" % (kind, hair, png.relative_to(REPO).as_posix(), how))
    script_guid = re.search(r"guid: ([0-9a-f]{32})", SCRIPT_META.read_text())[1]
    lines = ["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!114 &11400000", "MonoBehaviour:",
             "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}", "  m_PrefabInstance: {fileID: 0}",
             "  m_PrefabAsset: {fileID: 0}", "  m_GameObject: {fileID: 0}", "  m_Enabled: 1", "  m_EditorHideFlags: 0",
             "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % script_guid, "  m_Name: HudPortraits",
             "  m_EditorClassIdentifier: Assembly-CSharp::DodgeDislodge.M6b.M6bHudPortraits", "  Entries:"]
    for hair, guid, painted in entries:
        lines += ["  - HairId: " + hair, "    Texture: {fileID: 2800000, guid: %s, type: 3}" % guid, "    Painted: %d" % painted]
    TABLE.write_bytes(("\n".join(lines) + "\n").encode())
    if not Path(str(TABLE) + ".meta").exists():
        Path(str(TABLE) + ".meta").write_bytes(("fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex).encode())
    ai = sum(1 for e in entries if e[2])
    print("%d portraits: %d AI/paint-over, %d base. Table: %s. Refresh Unity next." % (len(entries), ai, len(entries) - ai, TABLE.relative_to(REPO).as_posix()))


if __name__ == "__main__":
    main()
