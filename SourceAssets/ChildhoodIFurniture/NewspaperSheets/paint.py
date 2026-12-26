"""Original generic newspaper typography; abstract body-type marks, no real articles or story details."""
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter
import sys
from pathlib import Path
out=Path(sys.argv[1]);r=np.random.default_rng(998746);N=512
A=np.zeros((N*2,N*3,3),np.uint8);S=np.zeros((N*2,N*3,4),np.uint8)
y,x=np.mgrid[0:N,0:N]
serif='/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'
sans='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def font(f,n):return ImageFont.truetype(f,n)
def rows(d,x0,y0,x1,y1,ink,spacing=8):
 # tiny irregular typeset marks suggest body text without inventing article content.
 for yy in range(y0,y1,spacing):
  xx=x0
  stop=x1-int(r.integers(0,18)) if yy%5==0 else x1
  while xx<stop-3:
   n=int(r.integers(3,14));end=min(stop,xx+n)
   tone=tuple(int(np.clip(v+r.integers(-8,9),0,255)) for v in ink)
   d.line((xx,yy,end,yy),fill=tone,width=2)
   # type ascenders/descenders, varied ink and paragraph lengths
   if n>5:d.line((xx+2,yy-2,xx+2,yy+1),fill=tone,width=1)
   xx=end+int(r.integers(2,5))
def photo(tile,d,x0,y0,x1,y1,ink,back,variant=0):
 # Original abstract archival halftone, intentionally non-specific place.
 w=x1-x0+1;h=y1-y0+1
 py,px=np.mgrid[0:h,0:w]
 sky=168+7*np.cos(py/h*2)-4*np.sin(px/w*3)
 im=Image.fromarray(np.uint8(np.clip(sky,0,255)));q=ImageDraw.Draw(im)
 q.polygon([(0,int(h*.60)),(int(w*.30),int(h*.48)),(int(w*.62),int(h*.58)),(w,int(h*.46)),(w,h),(0,h)],fill=112)
 buildings=[(-.08,.40,.22),(.16,.53,.22),(.36,.43,.26),(.60,.62,.20),(.81,.37,.22)] if variant==0 else [(-.03,.47,.23),(.22,.38,.20),(.41,.66,.23),(.65,.48,.34)]
 for j,(xx,hh,ww) in enumerate(buildings):
  a=int(xx*w);b=int(h*(1-hh));c=a+int(ww*w);depth=max(3,int(w*.05));shade=int(r.integers(87,120))
  q.polygon([(a,b),(c,b+2),(c,h),(a,h)],fill=shade)
  q.polygon([(c,b+2),(c+depth,b-3),(c+depth,h),(c,h)],fill=shade-19)
  roof=int(r.integers(3,max(4,int(h*.07))))
  q.polygon([(a-2,b),(a+int((c-a)*.62),b-roof),(c+depth,b-3),(c+2,b+3)],fill=shade-22)
  for yy in range(b+8,h-8,11):
   for xx0 in range(a+4,c-4,9):
    tone=int(r.integers(78,150));q.rectangle((xx0,yy,xx0+3,yy+5),fill=tone)
    if r.random()>.3:q.line((xx0+1,yy,xx0+1,yy+5),fill=tone+8,width=1)
 from PIL import ImageFilter
 im=im.filter(ImageFilter.GaussianBlur(radius=.75))
 ar=np.array(im,dtype=float);ar+=r.normal(0,7,(h,w));ar+=((px+py)%2)*7
 ar=np.clip(ar,0,255);rgb=np.stack((ar+6,ar+5,ar-7),axis=2).astype(np.uint8)
 tile.paste(Image.fromarray(rgb),(x0,y0));d.rectangle((x0,y0,x1,y1),outline=ink,width=1)
for i in range(6):
 grain=gaussian_filter(r.normal(size=(N,N)),(1,1));grain/=grain.std()
 cloud=gaussian_filter(r.normal(size=(N,N)),(12,14));cloud/=cloud.std()
 streak=gaussian_filter(r.normal(size=(N,N)),(25,2));streak/=streak.std()
 coarse=gaussian_filter(r.normal(size=(N,N)),(6,7));coarse/=coarse.std()
 edge=np.exp(-np.minimum.reduce([x,y,N-x,N-y])/23)
 # restrained old cream newspaper, slight uneven tint and a fold rub pattern
 base=np.array([[165,157,126],[175,166,135],[161,150,117]][i%3])
 fold=7*np.exp(-((x-N*.5)/5)**2)+5*np.exp(-((y-N*.51)/5)**2)
 c=base+(grain*1.3+cloud*3.0+coarse*2-edge*12+fold)[...,None]
 tile=Image.fromarray(np.clip(c,0,255).astype(np.uint8));d=ImageDraw.Draw(tile)
 ink=(72,75,66) if i<3 else (109,109,91)
 faint=(96,96,79) if i<3 else (122,119,99)
 if i%3==0:
  d.text((256,35),'ГАЗЕТА',font=font(serif,57),anchor='mm',fill=ink)
  d.line((24,70,488,70),fill=ink,width=3);d.line((24,78,488,78),fill=faint,width=1)
  d.text((30,96),'СПРАВОЧНАЯ ИНФОРМАЦИЯ',font=font(sans,17),fill=ink)
  d.line((24,118,488,118),fill=faint,width=1)
  for x0,x1 in ((25,166),(185,326),(346,487)):
   rows(d,x0,135,x1,210,ink)
  photo(tile,d,25,226,326,390,ink,(157,153,132),variant=0)
  rows(d,346,224,487,390,ink)
  rows(d,25,408,166,486,ink);rows(d,185,408,326,486,ink);rows(d,346,408,487,486,ink)
 elif i%3==1:
  d.text((256,39),'ОБЪЯВЛЕНИЯ',font=font(serif,38),anchor='mm',fill=ink)
  d.line((24,70,488,70),fill=ink,width=3)
  for col,(x0,x1,title) in enumerate(((24,169,'СПРАВОЧНАЯ'),(183,328,'РАСПИСАНИЕ'),(342,488,'СЕРВИС'))):
   d.text((x0,91),title,font=font(sans,14),fill=ink);d.line((x0,110,x1,110),fill=faint,width=1)
   rows(d,x0,125,x1,205,ink)
   for yy in (225,310,395):
    d.rectangle((x0,yy,x1,yy+70),outline=faint,width=1)
    rows(d,x0+6,yy+11,x1-6,yy+60,ink,spacing=9)
 elif i%3==2:
  d.text((256,34),'ГОРОДСКАЯ ГАЗЕТА',font=font(serif,33),anchor='mm',fill=ink)
  d.line((24,66,488,66),fill=ink,width=3);d.line((24,73,488,73),fill=faint,width=1)
  d.text((28,88),'КУЛЬТУРА',font=font(sans,23),fill=ink)
  photo(tile,d,25,125,236,262,ink,(153,148,126),variant=1)
  rows(d,255,124,487,270,ink)
  d.line((24,284,488,284),fill=faint,width=2)
  d.text((28,296),'СПРАВОЧНАЯ',font=font(sans,17),fill=ink)
  rows(d,25,325,165,486,ink);rows(d,183,325,326,486,ink);rows(d,344,325,487,486,ink)
 # Preserve age throughout ink and paper: gently rubbed fold, tiny grain, edges.
 p=np.asarray(tile).astype(float);rub=fold*.82
 p=np.clip(p+rub[...,None]+grain[...,None]*.7-edge[...,None]*3.5,0,255).astype(np.uint8)
 yy=(1-i//3)*N;xx=(i%3)*N;A[yy:yy+N,xx:xx+N]=p
 smooth=24+grain*3;S[yy:yy+N,xx:xx+N,3]=np.clip(smooth,0,255).astype(np.uint8)
Image.fromarray(A).save(out/'NewspaperAlbedo.png')
Image.fromarray(S).save(out/'NewspaperSurface.png')
