"""Original 2K tactile household atlas, revised distressed memory details."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/N
out=np.zeros((N*2,N*4,3),dtype=np.uint8);ms=np.zeros((N*2,N*4,4),dtype=np.uint8)
for i,(base,metal,smooth) in enumerate([
    ((55,34,25),0,.28), ((118,82,47),0,.24), ((106,78,49),0,.12),
    ((155,138,103),0,.20), ((112,81,39),.72,.34), ((41,34,30),0,.16),
    ((83,42,37),0,.16), ((104,89,67),0,.13)
]):
    rng=np.random.default_rng(20261230+i)
    def cloud(s):
        a=Image.fromarray(np.uint8(rng.random((s,s))*255))
        return np.asarray(a.resize((N,N), Image.Resampling.BICUBIC))/255-.5
    lo,mid,high=cloud(7),cloud(42),cloud(150);noise=rng.normal(0,1,(N,N))
    if i in (0,1):
        # Directional aged wood with knots, uneven varnish and tight grain.
        q=X+.028*np.sin(Y*13)+lo*.042+.005*np.sin(Y*40)
        wave=(np.sin(q*240)+.7*np.sin(q*475)+.2*np.sin(q*830))*3.8
        wave-=np.maximum(0,np.cos(q*116+np.sin(Y*7)))**23*15
        rr=np.sqrt(((X-.64)*2.1)**2+((Y-.57)*.57)**2)
        wave+=np.sin(rr*163)*np.exp(-rr*8)*10-np.exp(-rr*23)*24
        wave+=lo*31+mid*22+noise*1.35
        varnish=np.clip((mid+lo*.4+.2)*.75,0,.40)
        washed=np.array([136,99,63]) if i==0 else np.array([161,125,79])
        rgb=np.asarray(base)+wave[:,:,None]*[1,.86,.72]
        rgb=rgb*(1-varnish[:,:,None])+washed*varnish[:,:,None]
        # Tiny longitudinal abrasion/scratch; no bright painted-on noise.
        scratches=(high+np.sin(q*810)*.12>.45)*(8+11*np.maximum(0,mid))
        rgb+=scratches[:,:,None]
    elif i==2:
        # Pressed cork chips in 3–5 mm scales, not a camouflage pattern.
        micro=cloud(220);g=cloud(112)
        grains=(g>.10)*6+(g<-.17)*-20+(micro<-.23)*-13
        wave=grains+lo*20+mid*8+noise*1.6
        rgb=np.asarray(base)+wave[:,:,None]*[1,.82,.59]
        # Faint rubbed patches where old drawings were removed.
        stain=np.exp(-((X-.62)**2+(Y-.30)**2)*14)+.46*np.exp(-((X-.2)**2+(Y-.76)**2)*18)
        rgb+=stain[:,:,None]*[12,11,8]
        # Small old pin holes, distributed but subpixel from play camera.
        for _ in range(25):
            x,y=rng.uniform(.09,.91,2);r=rng.uniform(.0015,.0035)
            spot=np.exp(-((X-x)**2+(Y-y)**2)/(r*r))
            rgb-=spot[:,:,None]*[27,22,17]
    elif i in (3,5):
        edge=np.minimum.reduce([X,1-X,Y,1-Y]);wave=lo*21+mid*10+noise*.9
        wave-=np.exp(-edge*18)*19
        rgb=np.asarray(base)+wave[:,:,None]*[1,.91,.77]
    elif i==4:
        pits=np.maximum(0,high+.11)**2
        wave=lo*25+mid*18+noise*2.7-pits*38
        wave+=np.maximum(0,np.sin(Y*590+lo*5))**25*5
        rgb=np.asarray(base)+wave[:,:,None]*[1,.91,.76]
        patina=(mid+lo>.18)*10
        rgb-=patina[:,:,None]*[1,.5,.5]
    elif i==6:
        # Original woven rug medallions. Multiple worn borders, stepped
        # lozenges and stylised floral ornament, hand-knotted visual rhythm.
        pic=Image.new('RGB',(N,N),tuple(base));d=ImageDraw.Draw(pic)
        d.rectangle([14,14,497,497],fill=(139,105,66))
        d.rectangle([21,21,490,490],fill=(55,72,61))
        d.rectangle([43,43,468,468],fill=(143,111,71))
        d.rectangle([48,48,463,463],fill=(104,54,43))
        d.rectangle([57,57,454,454],fill=(73,41,38))
        gold=(153,118,74);sage=(77,95,76);rust=(128,64,49);cream=(173,142,100);dark=(59,46,38)
        def diamond(x,y,r,fill):
            d.polygon([(x,y-r),(x+r*.82,y),(x,y+r),(x-r*.82,y)],fill=fill)
        for k in range(31,490,27):
            for x,y in [(k,32),(k,479),(32,k),(479,k)]:
                diamond(x,y,10,gold);diamond(x,y,5,rust)
        # Central stepped medallion and four separate corner motifs.
        def med(x,y,r):
            seq=[(r,dark),(.91*r,gold),(.77*r,sage),(.65*r,rust),(.51*r,cream),(.38*r,dark),(.25*r,gold)]
            for rr,c in seq:
                d.polygon([(x,y-rr),(x+rr*.20,y-rr*.82),(x+rr*.42,y-rr*.78),(x+rr*.47,y-rr*.54),(x+rr*.78,y-rr*.36),(x+rr*.90,y),(x+rr*.78,y+rr*.36),(x+rr*.47,y+rr*.54),(x+rr*.42,y+rr*.78),(x+rr*.20,y+rr*.82),(x,y+rr),(x-rr*.20,y+rr*.82),(x-rr*.42,y+rr*.78),(x-rr*.47,y+rr*.54),(x-rr*.78,y+rr*.36),(x-rr*.90,y),(x-rr*.78,y-rr*.36),(x-rr*.47,y-rr*.54),(x-rr*.42,y-rr*.78),(x-rr*.20,y-rr*.82)],fill=c)
        med(256,256,134)
        for x,y in [(115,115),(397,115),(115,397),(397,397)]:med(x,y,46)
        for x,y in [(128,256),(384,256),(256,128),(256,384)]:
            diamond(x,y,13,sage);diamond(x,y,7,gold)
        rgb=np.asarray(pic).astype(float)
        # Dye loss and broad traffic patches, with alternating woven fibres.
        wear=np.clip((lo+.12)*.48+.18 + np.exp(-((X-.42)**2+(Y-.52)**2)*12)*.27,0,.66)
        rgb=rgb*(1-wear[:,:,None])+np.array([113,97,77])*wear[:,:,None]
        grime=np.exp(-((X-.72)**2+(Y-.33)**2)*68)*.22
        rgb*=1-grime[:,:,None]
        fibres=np.sin(X*N*np.pi*.76)*np.sin(Y*N*np.pi*.75)
        rgb+=(fibres*4+mid*9+noise*2.2)[:,:,None]
    else:
        wave=np.sin(X*N*np.pi*.65)*np.sin(Y*N*np.pi*.71)*6+lo*23+mid*10+noise*1.7
        rgb=np.asarray(base)+wave[:,:,None]
    row=1-i//4;col=i%4
    out[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(rgb,0,255))
    packed=np.zeros((N,N,4),dtype=np.uint8)
    packed[:,:,0]=int(metal*255);packed[:,:,3]=np.uint8(np.clip((smooth+lo*.10-mid*.06)*255,0,255))
    ms[row*N:(row+1)*N,col*N:(col+1)*N]=packed
dest=Path(__file__).resolve().parents[3]/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms/Detailed'
Image.fromarray(out).save(dest/'StoryAtlas.png')
Image.fromarray(ms).save(dest/'StoryMetallicSmoothness.png')
