"""Join real Unity readbacks by UTC at real speed. Adds labels, never fabricates UI."""
import argparse
import bisect
import datetime as dt
import json
import math
from pathlib import Path
import subprocess
from PIL import Image, ImageDraw, ImageFont


def utc(value):
    return dt.datetime.fromisoformat(value.replace("Z", "+00:00")).timestamp()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("folder", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--ffmpeg", required=True)
    parser.add_argument("--left-title", default="EDITOR / EditorAthlete / Navy Tracksuit")
    parser.add_argument("--right-title", default="WINDOWS / WindowsAthlete / Coral Hoodie")
    parser.add_argument("--include-appearance", action="store_true")
    args = parser.parse_args()
    peers = []
    starts, ends = [], []
    for role in ("host", "guest"):
        lines = (args.folder / role / "timeline.txt").read_text().splitlines()
        frames = [(utc(s.split()[1]), args.folder / role / "Frames" / s.split()[0]) for s in lines]
        log = (args.folder / f"{role}.log").read_text().splitlines()
        starts.append(frames[0][0] if args.include_appearance else utc(next(s for s in log if "CONNECT REQUEST" in s).split()[0]) - 1)
        ends.append(utc(next(s for s in log if "PASS first" in s).split()[0]))
        rows = [json.loads(s) for s in (args.folder / f"{role}.jsonl").read_text().splitlines()]
        peers.append({"role": role, "frames": frames, "times": [f[0] for f in frames],
                      "rows": rows, "rowTimes": [utc(r["utc"]) for r in rows], "last": None, "image": None})
    start, end, fps = min(starts), min(ends), 10
    font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 22)
    small = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 18)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    cmd = [args.ffmpeg, "-y", "-f", "rawvideo", "-pixel_format", "rgb24", "-video_size", "2560x800", "-framerate", str(fps), "-i", "pipe:0",
           "-an", "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(args.output)]
    with subprocess.Popen(cmd, stdin=subprocess.PIPE, stderr=subprocess.DEVNULL) as encoder:
        for n in range(math.ceil((end - start) * fps)):
            now = start + n / fps
            canvas = Image.new("RGB", (2560, 800), (15, 28, 42))
            draw = ImageDraw.Draw(canvas)
            for col, peer in enumerate(peers):
                x = col * 1280
                index = bisect.bisect_right(peer["times"], now) - 1
                if index >= 0:
                    path = peer["frames"][index][1]
                    if path != peer["last"]:
                        peer["image"] = Image.open(path).convert("RGB")
                        peer["last"] = path
                    canvas.paste(peer["image"], (x, 48))
                else:
                    draw.text((x + 330, 350), "Waiting for this Unity capture to start...", fill=(220, 232, 242), font=font)
                row_index = max(0, bisect.bisect_right(peer["rowTimes"], now) - 1)
                row = peer["rows"][row_index]
                title = args.left_title if col == 0 else args.right_title
                draw.text((x + 16, 9), title, fill="white", font=font)
                gate = row["gameplayAllowed"] and row["canControl"] and not row["inputBlocked"]
                status = f'{now-start:04.1f}s | {row["view"]} / {row["phase"]} / {row["stage"]} | input gate={gate} | 1280 x 720'
                draw.text((x + 16, 771), status, fill=(220, 232, 242), font=small)
            draw.line((1280, 0, 1280, 800), fill=(80, 110, 135), width=2)
            encoder.stdin.write(canvas.tobytes())
        encoder.stdin.close()
        code = encoder.wait()
        if code:
            raise RuntimeError(f"ffmpeg exit {code}")
    print(f"Created {args.output}: {end-start:.2f}s, actual UTC alignment, {fps}fps")


if __name__ == "__main__":
    main()
