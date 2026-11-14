"""Assemble timestamped Unity captures, without synthetic imagery or retiming."""
import json, pathlib, subprocess, sys
root = pathlib.Path(__file__).resolve().parents[2]
temp = root / 'Dodge&Dislodge/Temp'
stage = root / '_art_staging/Accessory_v001'
ffmpeg = next((stage / 'encoder').rglob('ffmpeg*.exe'))
segments = []
ui = temp / 'AccessoryCapture'
segments.append([(ui / 'Frames' / line.split()[0], float(line.split()[1]))
                 for line in (ui / 'timeline.txt').read_text().splitlines() if line.strip()])
for folder, style, sex, phases in [
    ('AccessoryGameplay_Refit', 'champion_belt', 0, ['Run_Crouch', 'Hold_Throw', 'Ragdoll_Recovery']),
    ('AccessoryGameplay_Refit', 'champion_belt', 1, ['Run_Crouch', 'Hold_Throw']),
    ('AccessoryGameplay', 'short_cape', 0, ['Run_Crouch', 'Hold_Throw']),
    ('AccessoryGameplay', 'short_cape', 1, ['Run_Crouch', 'Hold_Throw', 'Ragdoll_Recovery']),
]:
    base = temp / folder / 'Runtime'
    rows = [json.loads(x) for x in (base / 'frames.jsonl').read_text().splitlines()]
    for phase in phases:
        tag = f'Accessory_{style}_{sex}_{phase}'
        segments.append([(base / 'Frames' / f'{r["image"]:06}.jpg', r['realtime']) for r in rows if r['test'] == tag])
lines = ['ffconcat version 1.0']; duration = 0
for seg in segments:
    if not seg: raise RuntimeError('Missing evidence segment')
    for i, (path, stamp) in enumerate(seg):
        if not path.is_file(): raise FileNotFoundError(path)
        dt = seg[i + 1][1] - stamp if i + 1 < len(seg) else 1 / 24
        dt = max(.001, dt); duration += dt
        lines += [f"file '{path.as_posix()}'", f'duration {dt:.8f}']
lines.append(lines[-2])
listing = stage / 'evidence.ffconcat'; listing.write_text('\n'.join(lines))
output = stage / 'Character_Accessories.mp4'
subprocess.run([str(ffmpeg), '-hide_banner', '-loglevel', 'error', '-y', '-safe', '0', '-f', 'concat', '-i', str(listing), '-vf', 'fps=24,format=yuv420p', '-c:v', 'libx264', '-crf', '19', '-preset', 'fast', '-movflags', '+faststart', str(output)], check=True)
subprocess.run([str(ffmpeg), '-v', 'error', '-i', str(output), '-f', 'null', '-'], check=True)
print(f'{output}\nDuration {duration:.3f}s; {sum(map(len,segments))} captured Unity frames; decode OK')
