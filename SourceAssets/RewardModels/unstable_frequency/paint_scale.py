"""Old analog calibration scale. Fictional display artwork, no functioning electronics."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import random,math
root=Path(__file__).resolve().parents[3];out=root/'Assets/_Game/Resources/RewardModels/unstable_frequency';out.mkdir(parents=True,exist_ok=True)
im=Image.new('RGB',(480,196),'#30322a');d=ImageDraw.Draw(im);rng=random.Random(741)
d.rounded_rectangle((4,4,475,191),radius=10,outline='#716d53',width=2)
# A low arc of ticks and a right-hand muted fault sector. Large tick marks carry downsampled.
cx,cy=240,213;R=181
pale='#bdb696'
def xy(a,r):return (cx+r*math.cos(a),cy-r*math.sin(a))
for k in range(25):
    a=math.radians(153-k*126/24)
    rr=R-20 if k%4==0 else R-10
    color='#9e6643' if k>=21 else pale
    d.line([xy(a,R),xy(a,rr)],fill=color,width=3 if k%4==0 else 2)
p=[xy(math.radians(153-k*126/80),R+2) for k in range(81)]
d.line(p,fill='#a5a080',width=3)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed.ttf',20)
for a,txt in ((144,'220'),(90,'440'),(36,'660')):
    x,y=xy(math.radians(a),R-43);d.text((x,y),txt,font=font,fill=pale,anchor='mm')
d.text((240,139),'Hz',font=font,fill='#8f8c72',anchor='mm')
px=im.load()
for _ in range(8500):
    x=rng.randrange(480);y=rng.randrange(196);r,g,b=px[x,y];q=rng.randrange(-7,8)
    px[x,y]=(max(0,r+q),max(0,g+q),max(0,b+q))
im.save(out/'AnalogScale.png',optimize=True)
