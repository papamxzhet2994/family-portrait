from pathlib import Path
import random
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[3]
p=root/'Assets/_Game/Resources/RewardModels/overdrive'
im=Image.new('RGB',(256,72),'#a18b60');d=ImageDraw.Draw(im)
d.rounded_rectangle((2,2,253,69),radius=6,outline='#68563c',width=2)
d.rectangle((5,6,250,65),outline='#a89770',width=1)
d.text((128,35),'OVERDRIVE',font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf',27),fill='#443b2d',anchor='mm')
rng=random.Random(78);px=im.load()
for _ in range(1400):
    x=rng.randrange(256);y=rng.randrange(72);r,g,b=px[x,y];q=rng.randrange(-12,10)
    px[x,y]=(max(0,r+q),max(0,g+q),max(0,b+q))
im.save(p/'VoltsLabel.png',optimize=True)
