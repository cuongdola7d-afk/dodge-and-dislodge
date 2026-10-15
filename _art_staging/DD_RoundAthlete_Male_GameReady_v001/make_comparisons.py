import struct
import zlib
from pathlib import Path
import numpy as np

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_GameReady_v001/Previews')
def read_png(path):
    raw=path.read_bytes();assert raw[:8]==b'\x89PNG\r\n\x1a\n'
    pos=8;data=[]
    while pos<len(raw):
        n=struct.unpack('>I',raw[pos:pos+4])[0];kind=raw[pos+4:pos+8];body=raw[pos+8:pos+8+n];pos+=n+12
        if kind==b'IHDR':w,h,depth,color,compression,filtering,interlace=struct.unpack('>IIBBBBB',body)
        elif kind==b'IDAT':data.append(body)
    assert depth==8 and color in (2,6) and interlace==0
    bpp=3 if color==2 else 4;stride=w*bpp;stream=zlib.decompress(b''.join(data));prev=bytearray(stride);rows=[];pos=0
    for y in range(h):
        mode=stream[pos];row=bytearray(stream[pos+1:pos+1+stride]);pos+=stride+1
        if mode==1:
            for i in range(bpp,stride):row[i]=(row[i]+row[i-bpp])&255
        elif mode==2:
            for i in range(stride):row[i]=(row[i]+prev[i])&255
        elif mode==3:
            for i in range(stride):row[i]=(row[i]+((row[i-bpp] if i>=bpp else 0)+prev[i])//2)&255
        elif mode==4:
            for i in range(stride):
                a=row[i-bpp] if i>=bpp else 0;b=prev[i];c=prev[i-bpp] if i>=bpp else 0
                p=a+b-c;pa=abs(p-a);pb=abs(p-b);pc=abs(p-c)
                row[i]=(row[i]+(a if pa<=pb and pa<=pc else b if pb<=pc else c))&255
        else:assert mode==0
        rows.append(row);prev=row
    array=np.frombuffer(b''.join(rows),dtype=np.uint8).reshape(h,w,bpp)
    if bpp==4:assert np.all(array[:,:,3]==255)
    return array[:,:,:3].copy()

def write_png(path,array):
    h,w,_=array.shape
    def chunk(kind,data):return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data)&0xffffffff)
    scan=b''.join(b'\0'+array[y].tobytes() for y in range(h))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'sRGB',b'\0')+chunk(b'IDAT',zlib.compress(scan,6))+chunk(b'IEND',b''))

FONT={
 'A':[14,17,17,31,17,17,17], 'B':[30,17,17,30,17,17,30], 'C':[14,17,16,16,16,17,14],
 'D':[30,17,17,17,17,17,30], 'E':[31,16,16,30,16,16,31], 'F':[31,16,16,30,16,16,16],
 'H':[17,17,17,31,17,17,17], 'I':[31,4,4,4,4,4,31], 'K':[17,18,20,24,20,18,17],
 'N':[17,25,21,19,17,17,17], 'O':[14,17,17,17,17,17,14], 'Q':[14,17,17,17,21,18,13],
 'R':[30,17,17,30,20,18,17], 'S':[15,16,16,14,1,1,30], 'T':[31,4,4,4,4,4,4],
 'U':[17,17,17,17,17,17,14], 'V':[17,17,17,17,17,10,4], 'W':[17,17,17,21,21,21,10],
 '0':[14,17,19,21,25,17,14], '1':[4,12,4,4,4,4,14], '2':[14,17,1,2,4,8,31],
 '3':[30,1,1,14,1,1,30], '4':[2,6,10,18,31,2,2], '5':[31,16,16,30,1,1,30],
 '6':[14,16,16,30,17,17,14], '7':[31,1,2,4,8,8,8], '8':[14,17,17,14,17,17,14],
 '9':[14,17,17,15,1,1,14], ' ':[0]*7, '/':[1,2,2,4,8,8,16], '-':[0,0,0,31,0,0,0],
}
def text(array,x,y,label,color,scale=3):
    for char in label:
        for j,bits in enumerate(FONT[char]):
            for i in range(5):
                if bits&(1<<(4-i)):array[y+j*scale:y+(j+1)*scale,x+i*scale:x+(i+1)*scale]=color
        x+=6*scale

for view,label in [('Front','FRONT'),('Side','SIDE'),('Back','BACK'),('ThreeQuarter','3/4')]:
    before=read_png(BASE/f'Male_GameReady_v001_{view}_Before.png');after=read_png(BASE/f'Male_GameReady_v001_{view}_After.png')
    assert before.shape==after.shape==(1024,1024,3)
    canvas=np.empty((1088,2048,3),dtype=np.uint8);canvas[:]=[244,242,233]
    text(canvas,24,20,f'{label} - BEFORE 164160 TRI',[20,40,64])
    text(canvas,1048,20,f'{label} - AFTER 89608 TRI',[25,105,80])
    canvas[64:,0:1024]=before;canvas[64:,1024:]=after
    output=BASE/f'Male_GameReady_v001_{view}_Compare.png';write_png(output,canvas)
    # Comparison panels preserve original render pixels exactly, at their native resolution.
    check=read_png(output);assert np.array_equal(check[64:,:1024],before) and np.array_equal(check[64:,1024:],after)
    diff=np.abs(before.astype(np.int16)-after.astype(np.int16))
    print(view,'mean_absolute_channel_difference',float(diff.mean()),'comparison',output,flush=True)
