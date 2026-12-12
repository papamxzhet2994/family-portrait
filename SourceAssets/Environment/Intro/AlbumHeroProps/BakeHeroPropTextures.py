from PIL import Image,ImageFilter,ImageDraw
from pathlib import Path
import math,random,sys
out=Path(sys.argv[1])
N=384
for kind, seed in (('LeatherGrain',307),('MetalPatina',449),('WoolGrain',821),('SkinGrain',101),('CellCaseGrain',167)):
  r=random.Random(seed)
  coarse=Image.new("L",(18,18));coarse.putdata([r.randint(92,246) for _ in range(324)])
  coarse=coarse.resize((N,N),Image.Resampling.BICUBIC)
  p=coarse.load(); img=Image.new("RGB",(N,N)); out_p=img.load()
  for y in range(N):
    for x in range(N):
      v=p[x,y]
      if kind=="LeatherGrain": color=228+(v-165)*.35+r.gauss(0,7)+7*math.sin(1.47*x+2.18*y)
      elif kind=="MetalPatina": color=220+(v-165)*.61+r.gauss(0,5)+13*math.cos(.247*x+.011*y)
      elif kind=="WoolGrain": color=224+(v-165)*.21+r.gauss(0,5)+10*math.cos(2.23*x)*math.cos(2.20*y)
      elif kind=="SkinGrain": color=245+(v-165)*.10+r.gauss(0,2.4)
      else: color=230+(v-165)*.23+r.gauss(0,4)
      n=int(max(0,min(255,color)))
      out_p[x,y]=(n,n,n)
  if kind in ('LeatherGrain','MetalPatina'):
    g=ImageDraw.Draw(img)
    for i in range(54):
      x,y=r.randrange(N),r.randrange(N)
      n=r.randrange(141,213)
      g.line((x,y,x+r.randint(2,14),y+r.randint(1,9)), fill=(n,n,n),width=1)
    img=img.filter(ImageFilter.GaussianBlur(.39))
  img.save(out/(kind+".png"),optimize=True)
