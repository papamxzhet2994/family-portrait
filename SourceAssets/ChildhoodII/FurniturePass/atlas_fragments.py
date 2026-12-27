"""Original aged ash, woven green, faded plush and silvered glass 2K atlas."""
from pathlib import Path
import numpy as np
from PIL import Image
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/N
out=np.zeros((N*2,N*4,3),dtype=np.uint8);ms=np.zeros((N*2,N*4,4),dtype=np.uint8)
for i,(base,metal,smooth) in enumerate([
 ((110,87,58),0,.29),((68,45,29),0,.23),((53,73,62),0,.12),((126,109,75),0,.10),
 ((116,91,49),.8,.34),((39,34,32),0,.14),((181,165,130),0,.19),((135,156,152),.96,.79)
]):
 rng=np.random.default_rng(20261231+i)
 def cloud(n):
  return np.asarray(Image.fromarray(np.uint8(rng.random((n,n))*255)).resize((N,N),Image.Resampling.BICUBIC))/255-.5
 lo,mid,hi=cloud(7),cloud(42),cloud(160);noise=rng.normal(0,1,(N,N))
 edge=np.minimum.reduce([X,1-X,Y,1-Y]);rgb=np.zeros((N,N,3))
 if i in (0,1):
  u=X+.019*np.sin(Y*13)+lo*.03
  grain=3*np.sin(u*270)+2*np.sin(u*630)-12*np.maximum(0,np.cos(u*162+.8*np.sin(Y*10)))**12
  knot=np.sqrt((X-.62)**2+(Y-.70)**2*.10)
  grain+=np.sin(knot*260)*np.exp(-knot*18)*10-np.exp(-knot*25)*25
  wave=grain+lo*20+mid*9+noise*1.3-np.exp(-edge*30)*12
  rgb=np.asarray(base)+wave[:,:,None]*[1,.9,.72]
 elif i in (2,3):
  weave=np.sin(X*N*.85*np.pi)*np.sin(Y*N*.65*np.pi)*6
  stain=np.exp(-((X-.63)**2+(Y-.35)**2)*36)*18
  wave=lo*21+mid*13+noise*2.7+weave-stain-np.exp(-edge*15)*10
  if i==3:wave+=hi*15
  rgb=np.asarray(base)+wave[:,:,None]*[1,.87,.70]
 elif i==4:
  wave=lo*26+mid*13+noise*1.6+hi*7-np.maximum(0,hi+.09)**2*50
  rgb=np.asarray(base)+wave[:,:,None]*[1,.8,.55]
 elif i==7:
  silverloss=np.clip((lo+mid*.4+.14)*.45 + np.exp(-edge*22)*.45,0,.65)
  wave=lo*6+mid*4+noise*.9
  rgb=(np.asarray(base)+wave[:,:,None])*(1-silverloss[:,:,None])+np.array([63,67,55])*silverloss[:,:,None]
  # fine vintage-glass scuffs rather than a painted reflection
  rgb+=np.maximum(0,np.cos((X+Y*.23)*590))[:,:,None]**45*3
 else:
  wave=lo*16+mid*8+noise*1.3-np.exp(-edge*24)*12
  rgb=np.asarray(base)+wave[:,:,None]*[1,.9,.7]
 row=1-i//4;col=i%4
 out[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(rgb,0,255))
 packed=np.zeros((N,N,4),dtype=np.uint8);packed[:,:,0]=int(metal*255);packed[:,:,3]=np.uint8(np.clip((smooth+lo*.07-mid*.04)*255,0,255))
 ms[row*N:(row+1)*N,col*N:(col+1)*N]=packed
dest=Path(__file__).resolve().parents[3]/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms/Detailed'
Image.fromarray(out).save(dest/'FragmentsAtlas.png')
Image.fromarray(ms).save(dest/'FragmentsMetallicSmoothness.png')
