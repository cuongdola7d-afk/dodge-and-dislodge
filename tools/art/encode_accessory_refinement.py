"""Unity evidence for accessory fit v002. Native None crops; timestamped motion."""
from pathlib import Path
from PIL import Image, ImageDraw
import json, subprocess
root=Path(__file__).resolve().parents[2]
stage=root/'_art_staging/Accessory_v002';temp=root/'Dodge&Dislodge/Temp'
ff=next((stage/'encoder').rglob('ffmpeg*.exe'))
ui=temp/'AccessoryCapture'
canvas=Image.new('RGB',(310,190),(255,247,229));draw=ImageDraw.Draw(canvas)
segments=[]
for i,state in enumerate(['Selected','Unselected']):
    bounds=json.loads((ui/f'None_{state}.json').read_text())
    scale=1280/1920
    box=(round(bounds['m_XMin']*scale),round(bounds['m_YMin']*scale),round((bounds['m_XMin']+bounds['m_Width'])*scale),round((bounds['m_YMin']+bounds['m_Height'])*scale))
    # Keep every source pixel: do not enlarge the icon or simulate selection.
    canvas.paste(Image.open(ui/f'None_{state}_1280.png').crop(box),(i*155+10,30))
    draw.text((i*155+10,10),state,fill=(25,40,60))
    segments.append([(ui/f'None_{state}_1280.png',1.0)])
canvas.save(stage/'Accessories_None_UI_v002.png')
base=temp/'AccessoryRefinement/After/Runtime'
rows=[json.loads(x) for x in (base/'frames.jsonl').read_text().splitlines()]
names=list(dict.fromkeys(r['test'] for r in rows if r['test']!='startup'))
for name in names:
    if name=='After_Tracksuit_Ragdoll_Belt_None':continue # Paired comparison is appended below.
    part=[r for r in rows if r['test']==name]
    segments.append([(base/'Frames'/f'{r["image"]:06}.jpg',max(.001,part[i+1]['realtime']-r['realtime']) if i+1<len(part) else 1/24) for i,r in enumerate(part)])
fixed=temp/'AccessoryRefinement/PairSecondHitFixed'
fixed_rows=[json.loads(x) for x in (fixed/'Runtime/frames.jsonl').read_text().splitlines()]
part=[r for r in fixed_rows if r['test']=='PairSecondHitFixed_Tracksuit_Ragdoll_Belt_None']
segments.append([(fixed/'Runtime/Frames'/f'{r["image"]:06}.jpg',max(.001,part[i+1]['realtime']-r['realtime']) if i+1<len(part) else 1/24) for i,r in enumerate(part)])
paired=temp/'AccessoryRefinement/PairSecondHit'
mapping=paired.joinpath('pairs.txt').read_text().splitlines()
label,frame=mapping[27].split() # The reproduced cyan seam, not an arbitrary neutral frame.
all_rows=[json.loads(x) for x in (paired/'Runtime/frames.jsonl').read_text().splitlines()]
row=next(r for r in all_rows if r['frame']==int(frame))
compare=Image.new('RGB',(1280,720),(32,40,50));draw=ImageDraw.Draw(compare)
for i,path in enumerate([paired/'Runtime/Frames'/f'{row["image"]:06}.jpg',paired/f'{label}_None.png']):
    compare.paste(Image.open(path).crop((560,80,1200,680)),(i*640,60))
    draw.text((i*640+20,25),'BELT' if i==0 else 'NONE / SAME POSE',fill='white')
draw.text((20,685),'BEFORE WAIST FIX / Unity Play Mode / same pose / cyan also visible with NONE',fill='white')
compare.save(stage/'Tracksuit_Belt_None.png');segments.append([(stage/'Tracksuit_Belt_None.png',2.0)])
compare=Image.new('RGB',(1280,720),(32,40,50));draw=ImageDraw.Draw(compare)
for i,name in enumerate(['Before','After']):
    compare.paste(Image.open(fixed/f'Replay_{name}_None.png').crop((320,90,960,690)),(i*640,60))
    draw.text((i*640+20,25),name.upper()+' / NONE',fill='white')
draw.text((20,685),'Unity saved-pose replay / same bones and camera / only garment mesh changed',fill='white')
compare.save(stage/'Tracksuit_Waist_BeforeAfter.png');segments.append([(stage/'Tracksuit_Waist_BeforeAfter.png',2.0)])
lines=['ffconcat version 1.0'];total=0;count=0
for segment in segments:
    for path,duration in segment:
        if not path.is_file():raise FileNotFoundError(path)
        if path.suffix.lower()=='.png':
            jpeg=stage/(path.stem+'.jpg');Image.open(path).convert('RGB').save(jpeg,quality=95);path=jpeg
        lines.extend([f"file '{path.as_posix()}'",f'duration {duration:.8f}']);total+=duration;count+=1
lines.append(lines[-2]);listing=stage/'refinement.ffconcat';listing.write_text('\n'.join(lines))
output=stage/'Character_Accessories.mp4'
subprocess.run([str(ff),'-v','error','-y','-safe','0','-f','concat','-i',str(listing),'-vf','fps=24,format=yuv420p','-c:v','libx264','-crf','19','-preset','fast','-movflags','+faststart',str(output)],check=True)
subprocess.run([str(ff),'-v','error','-i',str(output),'-f','null','-'],check=True)
print(f'{total:.3f} seconds, {count} source frames; decode OK\n{output}')
