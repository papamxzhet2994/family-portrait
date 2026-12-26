"""Original Persian-inspired faded apartment carpet pattern and tactile woven normal atlas."""
from PIL import Image,ImageDraw,ImageFilter
import numpy as np,math,sys
from pathlib import Path
o=Path(sys.argv[1]);o.mkdir(parents=True,exist_ok=True)
W,H=1984,1408; rng=np.random.default_rng(782123)
# Colors muted like a well-used Soviet-era family carpet, not bright ornamental graphics.
wine=(109,57,51); deep=(63,44,40); navy=(64,79,76); teal=(92,111,98); flax=(167,140,99); cream=(179,156,117); copper=(122,78,54)
im=Image.new('RGB',(W,H),wine);d=ImageDraw.Draw(im)
def rect(inset,col,width=1):d.rectangle((inset,inset,W-1-inset,H-1-inset),outline=col,width=width)
d.rectangle((0,0,W-1,H-1), fill=deep)
d.rectangle((15,15,W-16,H-16),fill=navy)
rect(24,flax,7);rect(36,wine,8);rect(47,cream,3)
d.rectangle((55,55,W-56,H-56),fill=wine)
# Main classical border: alternating diamonds and rosettes connected by muted vine tendrils.
def rosette(cx,cy,r,pal):
    pts=[]
    for j in range(48):
        a=math.tau*j/48;rr=r*(.70+.30*math.cos(8*a));pts.append((cx+rr*math.cos(a),cy+rr*math.sin(a)))
    d.polygon(pts,fill=pal[0],outline=pal[1],width=2)
    d.ellipse((cx-r*.30,cy-r*.30,cx+r*.30,cy+r*.30),fill=pal[2],outline=pal[1],width=2)
def diamond(cx,cy,rx,ry,col,edge=None,width=2):
    d.polygon([(cx-rx,cy),(cx,cy-ry),(cx+rx,cy),(cx,cy+ry)],fill=col,outline=edge,width=width)
def leaf(cx,cy,rx,ry,angle,col):
    pts=[]
    for j in range(24):
        a=math.tau*j/24; x=rx*math.cos(a);y=ry*math.sin(a)
        pts.append((cx+x*math.cos(angle)-y*math.sin(angle),cy+x*math.sin(angle)+y*math.cos(angle)))
    d.polygon(pts,fill=col)
for y in [101,H-102]:
    for j in range(1,18):
        x=55+j*(W-110)/18
        diamond(x,y,46,34,navy,flax,3);rosette(x,y,21,(copper,cream,flax))
        leaf(x+48,y+22,15,5,-.4,teal);leaf(x-48,y-22,15,5,-.4,teal)
for x in [102,W-102]:
    for j in range(1,12):
        y=118+j*(H-236)/12
        diamond(x,y,32,45,navy,flax,3);rosette(x,y,21,(copper,cream,flax))
        leaf(x-21,y+48,5,15,-.4,teal);leaf(x+21,y-48,5,15,-.4,teal)
for x,y in [(102,102),(W-102,102),(102,H-102),(W-102,H-102)]:
    diamond(x,y,38,38,navy,cream,3);rosette(x,y,28,(teal,flax,wine))
rect(145,flax,6);rect(155,navy,12);rect(170,cream,3)
d.rectangle((177,177,W-178,H-178),fill=wine)
# Interior guard border and corner spandrels; continuous design, no imitation logos or copied artwork.
rect(186,deep,5);rect(195,flax,3)
for sx in [-1,1]:
    for sy in [-1,1]:
        cx=W/2+sx*(W/2-210);cy=H/2+sy*(H/2-210)
        pts=[(cx,cy),(cx-sx*220,cy),(cx-sx*178,cy-sy*54),(cx-sx*125,cy-sy*100),(cx-sx*62,cy-sy*159),(cx,cy-sy*220)]
        d.polygon(pts,fill=navy,outline=flax,width=4)
        rosette(cx-sx*71,cy-sy*70,36,(wine,cream,copper))
        for a in range(4):leaf(cx-sx*(43+28*a),cy-sy*(126-25*a),25,9,sy*sx*.7,teal)
# Symmetric central medallion made from scalloped arabesque outline and multiple nested colors.
cx=W/2;cy=H/2
def med(rx,ry,col,edge,width):
    pts=[]
    for j in range(192):
        a=math.tau*j/192;rr=.90+.10*math.cos(8*a)
        pts.append((cx+rx*rr*math.cos(a),cy+ry*rr*math.sin(a)))
    d.polygon(pts,fill=col,outline=edge,width=width)
med(460,322,navy,cream,6);med(415,283,wine,flax,5);med(330,226,teal,deep,4);med(260,177,deep,cream,4)
diamond(cx,cy,155,108,wine,flax,5);rosette(cx,cy,70,(cream,navy,copper))
for j in range(8):
    a=math.tau*j/8
    rosette(cx+355*math.cos(a),cy+245*math.sin(a),40,(copper,cream,teal))
    leaf(cx+260*math.cos(a),cy+166*math.sin(a),35,12,a+.7,flax)
# Balanced smaller floral motifs between the center and corners, leaving quiet wine field.
for sx in [-1,1]:
    for sy in [-1,1]:
        for dx,dy,r in [(600,120,54),(520,322,45),(268,392,39),(680,282,37)]:
            x=cx+sx*dx;y=cy+sy*dy;diamond(x,y,r*1.12,r*.88,deep,flax,2);rosette(x,y,r*.61,(teal,cream,copper))
for x in [cx-650,cx+650]:
    rosette(x,cy,44,(copper,cream,navy))
# Handwoven fiber grain and diffuse fading from traffic across center. No baked shadow.
rgb=np.asarray(im).astype(np.float32)
Y,X=np.mgrid[0:H,0:W].astype(float)
def noise(sw,sh):
    a=np.uint8(rng.random((sh,sw))*255);return np.asarray(Image.fromarray(a).resize((W,H),Image.Resampling.BICUBIC))/255-.5
large=noise(12,9);medn=noise(65,45);fine=noise(220,180)
warp=np.sin(2*np.pi*(X/2.95+.13*medn+.05*large));weft=np.sin(2*np.pi*(Y/2.87+.11*medn))
weave=.55*warp+.50*weft+.20*warp*weft
fade=np.exp(-(((X-W*.46)/(W*.32))**2+((Y-H*.54)/(H*.32))**2))
wear=noise(30,26)*3+fade*8+large*9+medn*4+fine*3+weave*4
rgb=rgb+wear[:,:,None]*[1,.9,.72]
# Aged rug loses chroma unevenly; gentle faded field with no dirt splatters.
mono=np.mean(rgb,axis=2);rgb=rgb*(1-.08*fade[:,:,None])+mono[:,:,None]*(.08*fade[:,:,None])
rgb=np.clip(rgb,0,255).astype(np.uint8)
h=weave*.12+fine*.025
dy,dx=np.gradient(h);n=np.stack([-dx*2.7,dy*2.7,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
normal=np.uint8((n*.5+.5)*255)
atlas=np.zeros((2048,2048,3),np.uint8);atlas[:]=deep;atlas[32:1440,32:2016]=rgb
norm=np.zeros_like(atlas);norm[:]=(128,128,255);norm[32:1440,32:2016]=normal
# Linen fringe swatch with irregular fine thread texture.
fy,fx=np.mgrid[0:608,0:686]
g=rng.normal(0,1.6,(608,686))+np.sin(fx*.65)*3+np.sin(fy*.08)*3
sw=np.clip(np.array((166,143,105))+g[:,:,None]*[1,.85,.67],0,255).astype(np.uint8)
atlas[1440:2048,0:686]=sw
surface=np.zeros((2048,2048,4),np.uint8);surface[:,:,3]=39
surface[32:1440,32:2016,3]=np.uint8(np.clip(34+6*medn+4*fade,22,47))
Image.fromarray(atlas).save(o/'RugAlbedo.png');Image.fromarray(norm).save(o/'RugNormal.png');Image.fromarray(surface).save(o/'RugSurface.png')
