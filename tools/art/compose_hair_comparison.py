"""Layout only: source concept crops beside untouched Unity portrait renders."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(r'F:\Dodge&Dislodge\dodge-and-dislodge')
ART=Path(r'F:\Dodge&Dislodge\DodgeDislodge_Art')
concept=Image.open(ART/'Preferences/Updated ten-card hairstyle sheet with wolf cut.png').convert('RGB')
thumbs=ROOT/'Dodge&Dislodge/Assets/Art/Characters/HairCosmetics/Collection_v001/Thumbnails'
codes=['M01','M02','M03','M04','M05','F01','F02','F03','F04','F05']
ids=['mohawk','ivy_league','curls','modern_bowl','soft_mullet','twin_buns','short_wolf_cut','asymmetric_pixie','hime_cut','double_bubble_braids']
names=['MOHAWK','IVY LEAGUE','CURLS','MODERN BOWL','SOFT MULLET','TWIN BUNS','SHORT WOLF CUT','ASYMMETRIC PIXIE','HIME CUT','DOUBLE BUBBLE BRAIDS']
W,H=620,400
out=Image.new('RGB',(W*5,H*2+76),'#fff5e3');draw=ImageDraw.Draw(out)
font=ImageFont.truetype(r'C:\Windows\Fonts\arialbd.ttf',21)
title=ImageFont.truetype(r'C:\Windows\Fonts\arialbd.ttf',28)
draw.text((24,18),'DODGE & DISLODGE / HAIR v002 — CONCEPT vs UNITY',font=title,fill='#102e4b')
for i,(code,id,name) in enumerate(zip(codes,ids,names)):
 x=(i%5)*W;y=(i//5)*H+76
 draw.rounded_rectangle((x+6,y+4,x+W-6,y+H-4),radius=20,fill='#fffaf0',outline='#26445d',width=2)
 draw.text((x+20,y+15),code+' / '+name,font=font,fill='#102e4b')
 left=[28,383,737,1091,1442][i%5];top=110 if i<5 else 505
 ref=concept.crop((left,top,min(left+328,concept.width),top+293))
 render=Image.open(thumbs/('hair.'+id+'.brown.v1.png')).convert('RGBA')
 for panel,img in enumerate([ref,render]):
  img.thumbnail((278,278),Image.Resampling.LANCZOS)
  px=x+17+panel*302+(278-img.width)//2;py=y+71+(278-img.height)//2
  out.paste(img,(px,py),img if img.mode=='RGBA' else None)
  draw.text((x+60+panel*302,y+H-39),'CONCEPT' if panel==0 else 'UNITY / asset render',font=font,fill='#526273')
path=ROOT/'_validation_character_v002/Hair_Concept_vs_Unity.png';path.parent.mkdir(exist_ok=True)
out.save(path)
print(path)
