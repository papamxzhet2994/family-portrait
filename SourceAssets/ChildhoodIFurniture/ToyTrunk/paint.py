"""Original hand-painted, directionally grained toy trunk atlas (2048x1024)."""
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
N=512;rng=np.random.default_rng(374128)
Y,X=np.mgrid[0:N,0:N].astype(float)/N
A=np.zeros((N*2,N*4,3),np.uint8); S=np.zeros((N*2,N*4,4),np.uint8)
def noise(sx,sy):
 return np.asarray(Image.fromarray(np.uint8(rng.random((sy,sx))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
for t,b in enumerate([(130,91,54),(82,55,34),(92,91,78),(125,112,76),(88,66,46),(126,70,55),(95,117,91),(153,119,72)]):
 edge=np.exp(-np.minimum(Y,1-Y)*46)+.65*np.exp(-np.minimum(X,1-X)*45)
 if t in (0,1,4,5,6,7):
  # Long fibers follow local U. Natural grain bends around knots and fades under old paint.
  w=Y+noise(4,17)*.025+noise(8,68)*.012
  for kx,ky in [(.69,.33),(.20,.72)]:
   dx=X-kx;dy=Y-ky; r=np.sqrt((dx*.70)**2+(dy*1.6)**2)
   w+=.035*np.tanh(dy*45)*np.exp(-(r/.16)**2)
  ridge=np.interp((w%1).ravel(),np.linspace(0,1,320),rng.normal(0,1,320)).reshape(N,N)
  ridge2=np.interp((w%1).ravel(),np.linspace(0,1,110),rng.normal(0,1,110)).reshape(N,N)
  tone=3*ridge+6*ridge2+14*noise(7,170)+7*noise(18,225)+11*noise(8,12)+8*noise(19,31)
  if t in (5,6):
   # Worn painted toy blocks, restrained chipped paint near edges, not uniformly dirty.
   tone*=.65;chip=np.clip((edge*.65+noise(38,40)*.42-.35)*1.5,0,.8)
   rgb=np.clip((np.array(b)+tone[:,:,None]*[1,.76,.53])*(1-chip[:,:,None])+np.array([153,117,73])*chip[:,:,None],0,255)
  else:
   tone+=edge*(8+9*noise(18,18));tone+=4*np.exp(-((X-.35)/.48)**2-((Y-.64)/.30)**2)
   rgb=np.clip(np.array(b)+tone[:,:,None]*[1,.78,.57],0,255)
  metallic=np.zeros((N,N),np.uint8); smooth=np.uint8(np.clip((95 if t<2 else 78)+23*noise(20,65)-14*edge,42,148))
 else:
  oxidation=14*noise(12,10)+11*noise(30,34)+6*noise(130,100)
  rub=13*edge+6*np.exp(-((X-.45)/.15)**2)
  patina=np.maximum(0,noise(15,35)-.09)
  rgb=np.clip(np.array(b)+(oxidation+rub)[:,:,None]*[1.10,1,.80]+patina[:,:,None]*([-24,5,-12] if t==2 else [-37,10,-10]),0,255)
  metallic=np.uint8(np.clip((161 if t==2 else 189)+42*noise(40,40),90,220));smooth=np.uint8(np.clip(120+28*noise(50,65)+24*edge,70,183))
 im=Image.fromarray(np.uint8(rgb)).convert('RGBA');marks=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(marks,'RGBA')
 for _ in range(120 if t<2 else 34):
  x=int(rng.uniform(8,500));y=int(rng.uniform(8,500));l=int(rng.uniform(4,38 if t<2 else 14)); off=int(rng.uniform(-2,3))
  d.line((x,y,min(511,x+l),y+off),fill=(191,154,112,int(rng.uniform(6,24) if t!=2 else rng.uniform(12,35))),width=1)
 im=Image.alpha_composite(im,marks).convert('RGB');ox=t%4*N;oy=t//4*N
 A[oy:oy+N,ox:ox+N]=np.asarray(im);S[oy:oy+N,ox:ox+N,0]=metallic;S[oy:oy+N,ox:ox+N,3]=smooth
Image.fromarray(A).save(out/'TrunkAlbedo.png');Image.fromarray(S).save(out/'TrunkSurface.png')
