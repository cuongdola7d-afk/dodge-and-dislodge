"""Assemble real Unity captures at recorded timing; no image repainting or grading.
Usage: python encode_outfit_evidence.py <ffmpeg.exe> <output.mp4>
Run from repository root after CharacterOutfitChecks with OutfitGameplay.request.
"""
from pathlib import Path
import json,sys,subprocess
root=Path('Dodge&Dislodge/Temp');entries=[]
timeline=[]
for line in (root/'OutfitCapture/timeline.txt').read_text().splitlines():
 name,time=line.split();timeline.append((root/'OutfitCapture/Frames'/name,float(time)))
for i,(path,time) in enumerate(timeline):
 duration=timeline[i+1][1]-time if i+1<len(timeline) else 1/24
 entries.append((path,max(.001,duration)))
motion=root/'OutfitGameplay/Runtime'
rows=[json.loads(x) for x in (motion/'frames.jsonl').read_text().splitlines()]
refit=root/'OutfitRefitGameplay/Runtime'
refit_rows=[json.loads(x) for x in (refit/'frames.jsonl').read_text().splitlines()] if (refit/'frames.jsonl').exists() else []
clock=sum(d for _,d in entries);print('UI',round(clock,2))
def append_case(tag,seconds=None,peak=None):
 global clock
 source=refit if any(r['test']==tag for r in refit_rows) else motion
 group=[r for r in (refit_rows if source==refit else rows) if r['test']==tag]
 if not group:return
 if seconds:
  start=group[0]['realtime']
  if peak=='crouch':start=next((r['realtime'] for r in group if r['progress']>=.99),start)
  if peak=='release':start=next((r['realtime']-.55 for r in group if r['releaseWeight']>.5),start)
  if peak=='jump':start=next((r['realtime']-.2 for r in group if r['feet']['y']>.1),start)
  group=[r for r in group if start<=r['realtime']<=start+seconds]
 begin=clock
 for i,row in enumerate(group):
  duration=group[i+1]['realtime']-row['realtime'] if i+1<len(group) else 1/24
  entries.append((source/'Frames'/f"{row['image']:06}.jpg",max(.001,duration)));clock+=max(.001,duration)
 print(tag,round(begin,2),round(clock,2))
# Keep the entire male Raglan hold/release/lower sequence, matching the reported side view.
append_case('Outfit_cream_raglan_0_Charge_Throw')
append_case('Outfit_cream_raglan_1_Charge_Throw',1.4,'release')
for sex in (0,1):
 for style in ['varsity_orange','navy_tracksuit','coral_hoodie']:
  append_case(f'Outfit_{style}_{sex}_Idle_Run',.9)
  append_case(f'Outfit_{style}_{sex}_Crouch',.8,'crouch')
  if style=='navy_tracksuit':append_case(f'Outfit_{style}_{sex}_Jump',.8,'jump')
  append_case(f'Outfit_{style}_{sex}_Charge_Throw',1.4,'release')
# The approved female Varsity hem remains visible through the complete roll and recovery.
append_case('Outfit_varsity_blue_1_Ragdoll_Recovery')
out=Path(sys.argv[2]);manifest=out.with_suffix('.ffconcat')
lines=['ffconcat version 1.0']
for p,d in entries:lines.extend(["file '"+p.resolve().as_posix()+"'",f'duration {d:.8f}'])
lines.append("file '"+entries[-1][0].resolve().as_posix()+"'");manifest.write_text('\n'.join(lines))
subprocess.run([sys.argv[1],'-y','-v','error','-f','concat','-safe','0','-i',str(manifest),'-vf','fps=24','-c:v','libx264','-preset','medium','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',str(out)],check=True)
subprocess.run([sys.argv[1],'-v','error','-i',str(out),'-f','null','-'],check=True)
print('Encoded and decoded',len(entries),'Unity frames;',round(sum(d for _,d in entries),2),'seconds');manifest.unlink()
