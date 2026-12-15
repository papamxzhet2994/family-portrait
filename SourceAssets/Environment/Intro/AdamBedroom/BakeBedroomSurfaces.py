"""Small CPU-authored texture library for the bedroom. Run with Pillow + NumPy."""
from pathlib import Path
import math,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
n=512
rng=np.random.default_rng(20261214)
y,x=np.mgrid[0:n,0:n]/n
def noise(w,h):
    grid=Image.fromarray(np.uint8(rng.random((h,w))*255))
    return np.asarray(grid.resize((n,n),Image.Resampling.BICUBIC))/255-.5
def col(name,gray,amp=.16):
    arr=np.uint8(np.clip(gray,0,1)*255)
    Image.fromarray(arr).save(out/(name+'.png'),optimize=True)
    gy,gx=np.gradient(gray)
    lengths=np.sqrt((gx*amp*100)**2+(gy*amp*100)**2+1)
    normal=np.stack([.5-.5*gx*amp*100/lengths,.5+.5*gy*amp*100/lengths,.5+.5/lengths],axis=2)
    Image.fromarray(np.uint8(normal*255)).save(out/(name+'Normal.png'),optimize=True)
warp=x+.049*noise(7,4)+.003*np.sin(y*12)
grain=.78+.095*noise(145,6)+.15*noise(49,4)+.094*np.cos(warp*183*math.pi)+.028*noise(256,256)
scr=Image.new('L',(n,n));d=ImageDraw.Draw(scr)
for i in range(68):
    a,b=rng.integers(8,500,2);length=int(rng.integers(2,77))
    d.line([(a,b),(a+int(rng.integers(-2,3)),min(n-5,b+length))],fill=int(rng.integers(25,92)))
col('Veneer',grain-.24*np.asarray(scr.filter(ImageFilter.GaussianBlur(.42)))/255,.065)
col('Enamel',.87+.04*noise(8,8)+.059*noise(58,54)+.08*noise(256,238),.035)
col('Cloth',.76+.08*np.cos(x*math.tau*128)*np.sin(y*math.tau*96)+.109*noise(7,9)+.04*noise(256,256),.052)
col('Plaster',.86+.16*noise(6,7)+.09*noise(28,30)+.11*noise(112,114),.09)
col('Lino',.82+.13*noise(7,8)+.22*noise(85,59)+.12*noise(240,228),.044)
# Draw a worn runner. The double stitched border is in the albedo; twisted pile is in the normal.
rug=Image.new('RGB',(n,n),'#555848');q=ImageDraw.Draw(rug)
q.rounded_rectangle((12,12,499,499),radius=17,fill='#7c503e',outline='#b39c6e',width=3)
q.rounded_rectangle((26,24,485,487),radius=13,fill='#484d48',outline='#9d674e',width=5)
for j in range(5):
    cy=63+j*96
    for cx in (92,256,420):
        q.polygon([(cx,cy-26),(cx+41,cy),(cx,cy+26),(cx-41,cy)],fill='#827758',outline='#a89464',width=2)
        q.polygon([(cx,cy-17),(cx+24,cy),(cx,cy+17),(cx-24,cy)],fill='#614638')
base=np.asarray(rug).astype(float); base*=((.8+.16*noise(89,96)+.19*noise(6,8)+.12*np.cos(x*160*math.pi)*np.cos(y*230*math.pi)))[:,:,None]
Image.fromarray(np.uint8(np.clip(base,0,255))).save(out/'Runner.png',optimize=True)

# Furniture photographed in close-up needs quieter grain and use concentrated at
# edges and handles, not the same high-contrast procedural stripe on every part.
distort=x+.019*noise(7,5)+.003*np.sin(y*12)
grain=.84+.039*noise(112,8)+.052*noise(36,8)+.023*np.cos(distort*207*math.pi)+.039*noise(16,3)
col('Veneer',grain-.11*np.asarray(scr.filter(ImageFilter.GaussianBlur(.35)))/255,.029)

rng=np.random.default_rng(1281999)
chips=Image.new('L',(n,n));q=ImageDraw.Draw(chips)
for i in range(320):
    u=int(rng.integers(0,n)); v=int(rng.integers(0,n))
    if min(u,v,n-u,n-v) > 31 and rng.random()>.19:continue
    q.ellipse([u,v,u+int(rng.integers(1,9)),v+int(rng.integers(1,6))],fill=int(rng.integers(53,255)))
def lacquer(name,color,under):
    wear=np.asarray(chips).astype(float)/255
    alpha=(wear**1.7)[:,:,None]
    shade=(.91+.084*noise(27,24)+.05*noise(148,130)+.07*noise(4,4))[:,:,None]
    arr=(np.array(color)[None,None,:]*(1-alpha)+np.array(under)[None,None,:]*alpha)*shade
    Image.fromarray(np.uint8(np.clip(arr,0,255))).save(out/(name+'.png'),optimize=True)
lacquer('DeskOilPaint',(75,88,84),(143,113,80))
lacquer('CabinetOilPaint',(103,110,75),(174,137,93))
lacquer('LampMaroon',(113,57,51),(131,105,87))

paper=Image.new('RGB',(512,512),'#C1AF8E'); q=ImageDraw.Draw(paper)
rng=np.random.default_rng(278199)
for i in range(22):
    yy=30+i*20
    q.line([(18,yy),(237,yy)],fill='#858B81',width=1)
    q.line([(274,yy),(495,yy)],fill='#858B81',width=1)
q.line([(245,5),(248,506)],fill='#817656',width=4)
q.line([(265,5),(261,506)],fill='#B49D75',width=4)
for colx in (29,279):
    for line in range(2,20):
        if line in (6,13,14,18):continue
        pos=colx; y0=31+line*20
        for word in range(int(rng.integers(2,7))):
            for j in range(int(rng.integers(2,9))):
                w=int(rng.integers(3,8));h=int(rng.integers(2,11))
                q.line([(pos,y0-2),(pos+1,y0-h),(pos+w-1,y0-3),(pos+w,y0-5)],fill='#514940',width=1)
                pos+=w+1
            pos+=int(rng.integers(3,12))
            if pos>colx+182:break
q.line([(288,376),(337,376),(355,369),(373,383),(418,373),(468,373)],fill='#675748',width=2)
arr=np.asarray(paper).astype(float)*(1+.065*noise(165,138)+.12*noise(10,9))[:,:,None]
Image.fromarray(np.uint8(np.clip(arr,0,255))).save(out/'ScorePaper.png',optimize=True)

# Dining has a large faded lozenge pattern, not a featureless wall. In Adam's
# room the same period motif is smaller, muted and half worn off. Two full
# staggered rows make both axes repeat without half-medallions at the join.
rng=np.random.default_rng(2161998)
repeat=2*np.pi
paper=np.array([170,153,119])
shade=(.94+.08*np.cos(repeat*(x*2-.07))+.031*np.cos(repeat*x*4+1.5)
       +.023*np.cos(repeat*(x*7+y*3))+.026*np.cos(repeat*(x*3-y*2)))
stamp=Image.new('L',(n,n)); brush=ImageDraw.Draw(stamp)
for row in range(-1,4):
    cy=row*256+64
    for column in range(-1,5):
        cx=column*256+128*(row%2)+68
        # A long woven-stencil outline and a small palmette at its centre.
        # Thicker than pencil lines so the print survives the medium shot.
        for radius,weight,width in ((87,206,5),(67,124,3)):
            brush.line([(cx,cy-radius),(cx+int(radius*.46),cy),(cx,cy+radius),
                        (cx-int(radius*.46),cy),(cx,cy-radius)],fill=weight,width=width)
        brush.polygon([(cx,cy-27),(cx+5,cy-13),(cx+13,cy-8),(cx+5,cy),
                       (cx+12,cy+12),(cx,cy+24),(cx-12,cy+12),(cx-5,cy),
                       (cx-13,cy-8),(cx-5,cy-13)],fill=178)
        for side in (-1,1):
            brush.ellipse((cx-3,cy+side*103-3,cx+3,cy+side*103+3),fill=132)
pulp=noise(175,190)*.105+noise(44,59)*.045
pattern=np.asarray(stamp.filter(ImageFilter.GaussianBlur(.52)),dtype=float)/255
ink=(pattern*(.72+.58*noise(13,15)+.85*noise(187,188))).clip(0,1)
color=(shade+pulp)[:,:,None]*paper[None,None,:]-ink[:,:,None]*np.array([76,77,65])
Image.fromarray(np.uint8(color.clip(0,255))).save(out/'Wallpaper.png',optimize=True)
height=.62+noise(180,235)*.10+noise(38,42)*.12-pattern*.019
gy,gx=np.gradient(height)
dz=np.sqrt(1+(2.2*gx)**2+(2.2*gy)**2)
normal=np.stack([.5-1.1*gx/dz,.5+1.1*gy/dz,.5+.5/dz],axis=2)
Image.fromarray(np.uint8(normal*255)).save(out/'WallpaperNormal.png',optimize=True)

# The wine red wool is picked up from the dining runner rather than competing
# with the bed's cold blue. A border small enough not to dominate the top view.
rug=Image.new('RGB',(n,n),'#613C38'); q=ImageDraw.Draw(rug)
for inset, color, width in ((7,'#523A33',5),(16,'#A18159',3),(24,'#8C6450',12),
                           (35,'#513C33',3),(43,'#927957',2),(53,'#754B41',1)):
    q.rounded_rectangle((inset,inset,n-1-inset,n-1-inset),radius=8,outline=color,width=width)
for y0 in range(26,495,13):
    for x0 in (24,487):
        q.line(((x0-4,y0-4),(x0,y0),(x0+4,y0-4)),fill='#BA9769',width=1)
for x0 in range(26,495,13):
    for y0 in (24,487):
        q.line(((x0-4,y0-4),(x0,y0),(x0-4,y0+4)),fill='#BA9769',width=1)
for cy in (120,256,392):
    for cx in (147,256,365):
        q.polygon(((cx,cy-25),(cx+18,cy),(cx,cy+25),(cx-18,cy)),
                  fill='#714738',outline='#916852')
        q.polygon(((cx,cy-11),(cx+8,cy),(cx,cy+11),(cx-8,cy)),fill='#9B7B56')
fade=(.96+.12*noise(7,9)+.15*noise(145,163)+.03*np.cos(2*np.pi*x*163))
Image.fromarray(np.uint8((np.asarray(rug)*fade[:,:,None]).clip(0,255))).save(out/'Runner.png',optimize=True)
