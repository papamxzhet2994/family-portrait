"""Original fictional intercom labels, deliberately no extra stickers or added symbols."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import random
root=Path(__file__).resolve().parents[3];out=root/'Assets/_Game/Resources/RewardModels/second_voice'
im=Image.new('RGB',(256,128),'#c3b087');d=ImageDraw.Draw(im);rng=random.Random(137)
d.rounded_rectangle((2,2,253,59),6,fill='#baa87d',outline='#776b52',width=2)
d.rectangle((6,7,249,55),outline='#a28f68')
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf',26)
d.text((128,29),'КВ. 07',font=font,fill='#5b503c',anchor='mm')
d.rounded_rectangle((2,67,253,125),radius=6,fill='#333d36',outline='#171c19',width=2)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed.ttf',22)
d.text((128,95),'ГОВОРИТЕ',font=font,fill='#c1bd9f',anchor='mm')
px=im.load()
for _ in range(2200):
    x=rng.randrange(256);y=rng.randrange(128);r,g,b=px[x,y];q=rng.randrange(-12,10)
    px[x,y]=(max(0,r+q),max(0,g+q),max(0,b+q))
# A single old adhesive stain and hairline fold near the right corner, out of text.
for y in range(60):
    for x in range(256):
        age=max(0,1-((x-241)/31)**2-((y-52)/20)**2)
        r,g,b=px[x,y];px[x,y]=(max(0,int(r-age*12)),max(0,int(g-age*19)),max(0,int(b-age*20)))
d.line([(248,56),(242,50),(237,52),(228,47)],fill='#978969',width=1)
d.line([(249,57),(243,51),(238,53),(229,48)],fill='#d1c3a0',width=1)
im.save(out/'Legends.png',optimize=True)
