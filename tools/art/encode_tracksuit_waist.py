"""Encode the focused Unity Play Mode evidence at its recorded speed.
Usage: python encode_tracksuit_waist.py <ffmpeg.exe> <output.mp4>
No image repainting, filtering or animation resampling.
"""
from pathlib import Path
import json, subprocess, sys
root=Path('Dodge&Dislodge/Temp/TracksuitWaist/After/Runtime')
rows=[json.loads(s) for s in (root/'frames.jsonl').read_text().splitlines()]
entries=[]
for angle in [0,180,45]:
    group=[r for r in rows if r['test']==f'After_Side{angle}_Hold_Release_Lower']
    if not group or not any(r['gripActive'] for r in group) or not any(r['releaseWeight']>.9 for r in group):
        raise RuntimeError(f'Incomplete hold/release at angle {angle}')
    for i,r in enumerate(group):
        duration=group[i+1]['realtime']-r['realtime'] if i+1<len(group) else 1/30
        entries.append((root/'Frames'/f"{r['image']:06d}.jpg",max(.001,duration)))
listing=Path(sys.argv[2]).with_suffix('.ffconcat')
with listing.open('w',encoding='utf-8') as f:
    f.write('ffconcat version 1.0\n')
    for path,d in entries:
        f.write("file '"+path.resolve().as_posix()+"'\n")
        f.write(f'duration {d:.8f}\n')
    f.write("file '"+entries[-1][0].resolve().as_posix()+"'\n")
subprocess.run([sys.argv[1],'-y','-safe','0','-f','concat','-i',str(listing),'-r','30','-c:v','libx264','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2],'-loglevel','error'],check=True)
subprocess.run([sys.argv[1],'-v','error','-i',sys.argv[2],'-f','null','-'],check=True)
print(len(entries),'real Unity frames;',round(sum(d for _,d in entries),3),'seconds; fully decoded')
