"""Seeded original wooden-toy lacquer and wear atlas, no external artwork."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
name=sys.argv[1];out=Path('Assets/_Game/Resources/ChildhoodIFurniture')/name
N=256; rng=np.random.default_rng(21619);grid=np.mgrid[0:N,0:N];y,x=grid;u=x/N;v=y/N
colors=[(169,79,63),(63,112,135),(105,145,111),(185,145,73)]
letters=['А','Б','В','Г'];nums=['1','2','3','4']
atlas=Image.new('RGB',(1024,1024));surf=Image.new('RGBA',(1024,1024))
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',112)
# Tiles 0-3 painted face; 4-7 stenciled letters; 8-11 number/symbol; 12 natural beech; 13 dark endgrain; 14 yellow roof; 15 raw edge.
for i in range(16):
 phase=rng.uniform(0,6.28,7)
 # Long, non-periodic irregular grain lines under old thin lacquer.
 grain=np.zeros((N,N))
 for j,f in enumerate((5,11,19,32,49,73,109)):
  grain+=np.sin(2*np.pi*(f*v+.095*np.sin(2*np.pi*u*(.5+j*.21)+phase[j])+.11*np.sin(u*11+phase[(j+1)%7]))+phase[j])*(5/(1+j*.35))
 g=grain+rng.normal(0,.9,(N,N))
 natural=np.array([158,112,69],float)+g[:,:,None]*np.array([1.2,.98,.70])
 if i<12 or i==14:
  col=np.array(colors[i%4] if i<12 else (174,133,66),float)
  pic=np.zeros((N,N,3),float);pic[:]=col
  pic+=g[:,:,None]*np.array([.52,.47,.42])
  # Patchy edge wear preferentially exposes wood where a child handled corners.
  d=np.minimum.reduce([x,y,N-1-x,N-1-y]);soft=np.asarray(Image.fromarray(np.uint8(rng.random((16,16))*255)).resize((N,N),Image.Resampling.BICUBIC))/255
  edge=np.clip((8+10*soft-d)/13,0,1)*(.35+.65*soft)
  # Small chips and scratches with irregular rounded edges.
  chip=Image.new('L',(N,N));dr=ImageDraw.Draw(chip)
  for n in range(16):
   side=int(rng.integers(0,4));p=int(rng.integers(3,N-6));r=int(rng.integers(1,6));q=int(rng.integers(1,8))
   cx,cy=[(q,p),(N-q,p),(p,q),(p,N-q)][side]
   dr.ellipse((cx-r,cy-r*.6,cx+r,cy+r*.6),fill=int(rng.integers(92,230)))
  if name=='StackingRings' and i<4:
   # sparse chipped lacquer on handled edges, bigger than hairline damage only on two small spots.
   for n in range(5):
    cx=int(rng.integers(16,240));cy=int(rng.integers(25,210));r=int(rng.integers(2,5));q=int(rng.integers(3,10))
    dr.polygon([(cx-r,cy),(cx-r//2,cy-q),(cx+r,cy-q//2),(cx+r+1,cy+q//2),(cx,cy+q)],fill=int(rng.integers(105,195)))
  for n in range(5):
   cx,cy=map(int,rng.integers(18,N-18,2));ln=int(rng.integers(10,31));dr.line((cx,cy,cx+ln,cy+int(rng.integers(-2,3))),fill=60,width=1)
  edge=np.maximum(edge,np.asarray(chip.filter(ImageFilter.GaussianBlur(.45)))/255)
  pic=pic*(1-edge[:,:,None])+natural*edge[:,:,None]
  smooth=np.clip(103+g*1.1-edge*46,30,145)
  if (4<=i<12) and name=='WoodBuildingBlocks':
   mask=Image.new('L',(N,N));d=ImageDraw.Draw(mask)
   text=letters[i%4] if i<8 else nums[i%4]
   # modest worn silk-screen stamp with thin rounded border
   f=font;box=d.textbbox((0,0),text,font=f)
   d.rounded_rectangle((34,34,222,222),radius=15,outline=125,width=4)
   d.text((128-(box[2]-box[0])/2,119-(box[3]-box[1])/2-box[1]),text,font=f,fill=192)
   ink=(np.asarray(mask)/255)*(1-edge)*(.75+.25*soft)
   pic=pic*(1-ink[:,:,None])+np.array([222,209,171])[None,None,:]*ink[:,:,None]
 else:
  pic=natural
  if i==13:pic=pic*.84
  if i==15:pic=pic*.94
  smooth=np.clip(83+g*1.3,25,120)
 o=(i%4*N,(3-i//4)*N);atlas.paste(Image.fromarray(np.uint8(np.clip(pic,0,255))),o)
 pack=np.zeros((N,N,4),dtype=np.uint8);pack[:,:,3]=np.uint8(smooth)
 surf.paste(Image.fromarray(pack),o)
atlas.save(out/'ToyLacquer.png');surf.save(out/'ToySurface.png')
