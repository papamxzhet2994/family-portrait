"""Generate the fixed display texture; a restrained analogue CRT, never a flashing noise sequence."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
rng=np.random.default_rng(42)
height,width=256,384
y,x=np.indices((height,width))
pattern=np.sin(y*1.18)*6+np.sin(.167*y+.08*x)*5 + rng.normal(0,7,(height,width))
curve=(1-.31*(((x-width/2)/(width/2))**2+((y-height/2)/(height/2))**2))
raster=np.clip((np.array([27,53,43])[None,None,:]+pattern[:,:,None])*curve[:,:,None],0,255).astype('uint8')
screen=Image.fromarray(raster)
d=ImageDraw.Draw(screen)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf',31)
label=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf',15)
d.rectangle((26,37,358,219),outline=(57,94,77),width=2)
d.rectangle((44,66,136,91),fill=(43,65,57))
d.text((53,69),'CH 00',font=label,fill=(139,171,140))
d.text((93,110),'NO SIGNAL',font=font,fill=(164,198,161),stroke_width=0)
d.line([(62,174),(161,174),(167,162),(172,188),(178,173),(311,173)],fill=(92,139,112),width=2)
for i in range(7):
    n=i*36
    d.line([(282+n//6,59),(284+n//7,n*.31+70)],fill=(87,121,101),width=1)
d.line([(339,43),(318,60),(329,78),(304,98),(296,118)],fill=(144,171,150),width=1)
d.line([(318,60),(308,60),(300,70),(293,71)],fill=(122,147,127),width=1)
d.line([(326,77),(311,84),(307,92)],fill=(110,135,118),width=1)
screen.save(Path('Assets/_Game/Art/Boss/Resources/NoSignal/NoSignal_Screen.png'))
