"""Original reprint of the legacy abstract mountains/sun motif, paper wear and vinyl grooves."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path('Assets/_Game/Resources/ChildhoodIFurniture/RecordSleeve');rng=np.random.default_rng(9422)
A=Image.new('RGB',(1024,1024));S=Image.new('RGBA',(1024,1024))
def save_tile(img,smooth,loc,metal=0):
 A.paste(Image.fromarray(np.uint8(np.clip(img,0,255))),loc);p=np.zeros((*smooth.shape,4),dtype=np.uint8);p[:,:,0]=metal;p[:,:,3]=np.uint8(np.clip(smooth,0,255));S.paste(Image.fromarray(p),loc)
N=512;y,x=np.mgrid[0:N,0:N];u=x/N;v=y/N
# Original old graphic has two dark peaks, gold sun and three narrow cream rules.
# Reprint the same non-commercial abstract identity at high resolution, no names/brands.
img=Image.new('RGB',(N*2,N*2),(76,92,90));d=ImageDraw.Draw(img);K=N*2
p=lambda q:[(int(a*K),int(b*K))for a,b in q]
d.polygon(p([(.11,.76),(.43,.285),(.56,.47),(.69,.31),(.94,.76)]),fill=(44,59,63))
# very restrained second tone inside the original dark mountain silhouette.
d.polygon(p([(.43,.285),(.56,.47),(.64,.76),(.48,.76)]),fill=(54,70,72))
d.ellipse((int(.492*K),int(.105*K),int(.67*K),int(.283*K)),fill=(173,131,75))
# Keep the three original cream graphic bands, now cleanly printed.
for a,b,c,e in [(.15,.826,.83,.844),(.15,.858,.80,.874),(.15,.936,.82,.950)]:
 d.rounded_rectangle((int(a*K),int(b*K),int(c*K),int(e*K)),radius=3,fill=(196,172,118))
img=img.resize((N,N),Image.Resampling.LANCZOS);pic=np.asarray(img).astype(float)
coarse=np.asarray(Image.fromarray(np.uint8(rng.random((14,14))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
dust=rng.normal(0,2.1,(N,N))+coarse*7;pic+=dust[:,:,None]
# Faint seam/rub and paper aging; controlled corner scuff, small actual printed chips.
dist=np.minimum.reduce([x,y,N-1-x,N-1-y]);edge=np.clip((8+10*(coarse+.5)-dist)/14,0,1)*(.55+.35*(coarse+.5))
for cx,cy,r in [(8,9,38),(N-8,8,26),(8,N-8,32),(N-9,N-9,44)]:
 edge=np.maximum(edge,np.exp(-((x-cx)**2+(y-cy)**2)/(r*r))*.47)
# A sleeve often develops a faint broken circular abrasion where vinyl presses against paper.
rr=np.hypot((x-.51*N)/N,(y-.50*N)/N);theta=np.arctan2(y-.50*N,x-.51*N);rubring=np.exp(-((rr-.427)/.018)**2)*(.055+.095*(coarse+.5))*(.24+.76*np.clip(np.sin(theta*3.2+1.4),0,1))
edge=np.maximum(edge,rubring)
mask=Image.new('L',(N,N));md=ImageDraw.Draw(mask)
# A few short creases and scuffed spots (not dense scratches or random clutter).
for q in [(8,32,49,7),(9,480,48,500),(480,10,502,31),(480,497,505,471),(30,115,66,108),(443,422,477,414),(7,448,27,479),(28,480,47,497)]:
 md.line(q,fill=78,width=2)
for j in range(10):
 cx,cy=map(int,rng.integers(10,N-12,2));ln=int(rng.integers(5,16));md.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=int(rng.integers(12,46)),width=1)
sc=np.asarray(mask.filter(ImageFilter.GaussianBlur(.35)))/255;wear=np.maximum(edge,sc)
pic=pic*(1-wear[:,:,None])+np.array([183,159,115])*wear[:,:,None]
save_tile(pic,80+coarse*9-wear*30,(0,0))
# Reverse/cardboard: warm buff jacket paper with faint spine fold and age.
for i,loc,base in [(0,(512,0),(157,137,102)),(1,(0,512),(88,72,51)),(2,(512,512),(176,150,110))]:
 n=512;Y,X=np.mgrid[0:n,0:n];c=np.asarray(Image.fromarray(np.uint8(rng.random((10,10))*255)).resize((n,n),Image.Resampling.BICUBIC))/255-.5;g=c*10+rng.normal(0,1.8,(n,n))
 p0=np.zeros((n,n,3));p0[:]=base;p0+=g[:,:,None]
 if i==0:
  ed=np.minimum.reduce([X,Y,n-1-X,n-1-Y]);p0-=np.exp(-ed/17)[:,:,None]*8
 save_tile(p0,62+c*14,loc)
# Replace lower-left tile with physical vinyl record, UV mapped from disk XY.
n=512;Y,X=np.mgrid[0:n,0:n];r=np.hypot((X-(n-1)/2)/(n/2),(Y-(n-1)/2)/(n/2))
# densely spaced concentric grooves, irregular alternating pressed areas.
g=(np.sin(r*2*np.pi*122)*1.8+np.sin(r*2*np.pi*91)*1.2+np.sin(r*2*np.pi*19)*.9)
p0=np.zeros((n,n,3));p0[:]=[35,36,33];p0+=g[:,:,None]+rng.normal(0,.35,(n,n))[:,:,None]
# center label is separate mesh hidden beneath original sleeve; vinyl remains dark.
save_tile(p0,155+g*8,(0,512))
A.save(out/'SleeveArt.png');S.save(out/'SleeveSurface.png')
