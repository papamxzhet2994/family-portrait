from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageEnhance,ImageOps
root=Path.cwd()
out=root/'Assets/_Game/Resources/ChildhoodIFurniture/FamilyAlbum'
modern=root/'Assets/_Game/Resources/RewardModels/family_portrait/FamilyPrint.png'
legacy=root/'Assets/_Game/Art/Environment/Childhood/Textures/Household.png'
rng=np.random.default_rng(197904)
N=1024
base=np.zeros((N,N,3),float)
y,x=np.indices((N,N))
noise=rng.normal(0,1,(N,N))
grain=np.asarray(Image.fromarray(rng.integers(30,225,(32,32),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(float)/255-.5
# cover/old prints paper; dark warm brown linen, aged page, compressed
# page edges, muted paper corner mounts and thread.
for (l,t,r,b),color in [((0,512,512,1024),(190,173,136)),((512,512,1024,1024),(190,173,136)),((0,0,512,512),(190,173,136)),((512,256,768,512),(94,66,50)),((768,256,1024,512),(201,186,149)),((512,0,768,256),(169,148,111)),((768,0,1024,256),(127,99,70))]:
 light=12*grain[t:b,l:r]+1.8*noise[t:b,l:r]
 if l==512 and t==256:
  yy,xx=np.indices((b-t,r-l));light+=3*np.sin(xx*1.12)*np.sin(yy*1.03)
 if l==512 and t==0:
  yy,xx=np.indices((b-t,r-l));light+=6*np.sin(yy*1.6)+2*np.sin(yy*.45)
 base[t:b,l:r]=np.asarray(color)+light[...,None]
atlas=Image.fromarray(np.uint8(np.clip(base,0,255)))
def print_into(im,cell,modern=False):
 # Preserve actual photo and composition. The legacy 112px artwork is
 # upsampled without inventing features; paper/rim adds believable print grain.
 im=im.convert('RGB')
 if modern:im=ImageEnhance.Color(im).enhance(.58)
 page=Image.new('RGB',(476,476),(184,165,128));d=ImageDraw.Draw(page)
 # Match photo to album print; image is stretched in legacy original face
 # so use full contents but frame cover to preserve proportions.
 pict=im.resize((450,450),Image.Resampling.BICUBIC)
 page.paste(pict,(13,13))
 d=ImageDraw.Draw(page);d.rectangle((7,7,468,468),outline=(139,117,87),width=2)
 arr=np.asarray(page).astype(float);yy,xx=np.indices((476,476));edge=np.maximum(abs(xx-238)/238,abs(yy-238)/238)**9
 arr-=edge[...,None]*np.array([3,5,7]);arr+=rng.normal(0,.8,(476,476))[...,None]
 page=Image.fromarray(np.uint8(np.clip(arr,0,255)))
 l=(cell%2)*512+18;t=(1-cell//2)*512+18
 atlas.paste(page,(l,t))
print_into(Image.open(modern),0,True)
old=Image.open(legacy)
print_into(old.crop((8,520,120,632)),1)
print_into(old.crop((136,520,248,632)),2)
atlas.save(out/'AlbumShell.png')
hh=.13*noise+.23*grain
dy,dx=np.gradient(hh);nor=np.stack((-dx*.18,-dy*.18,np.ones_like(hh)),axis=2);nor/=np.linalg.norm(nor,axis=2)[...,None]
Image.fromarray(np.uint8((nor*.5+.5)*255)).save(out/'AlbumNormal.png')
