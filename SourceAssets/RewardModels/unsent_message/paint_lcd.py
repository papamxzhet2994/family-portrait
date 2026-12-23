"""Original 2000s monochrome display and rubber legends, no dialogue or plot text."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import random, math
root=Path(__file__).resolve().parents[3];out=root/'Assets/_Game/Resources/RewardModels/unsent_message';out.mkdir(parents=True,exist_ok=True)
rng=random.Random(301)
# Pixel LCD: dark olive inactive dots; actual envelope and a tiny pending-clock badge.
low=Image.new('RGB',(84,58),'#9dba79');d=ImageDraw.Draw(low)
for j in range(58):
 for i in range(84):
    v=rng.randint(-6,6);low.putpixel((i,j),(156+v,179+v,113+v))
ink='#344a2e'
# Era-appropriate monochrome status glyphs only.
for i in range(4):d.rectangle((5+i*3,11-i*2,6+i*3,12),fill=ink)
d.rectangle((66,5,77,11),outline=ink);d.rectangle((78,7,79,9),fill=ink);d.rectangle((68,7,74,9),fill=ink)
d.line((4,16,79,16),fill='#84965e')
# Envelope (unopened/pending); two sides meet the diagonal flap.
d.rectangle((17,23,61,46),fill=ink);d.rectangle((19,25,59,44),fill='#9dba79')
d.line((20,26,39,38,57,26),fill=ink,width=2)
d.line((20,43,33,35),fill=ink,width=1);d.line((58,43,46,35),fill=ink,width=1)
d.ellipse((53,35,72,54),fill='#adbf81');d.ellipse((55,37,70,52),outline=ink,width=2)
d.line((63,40,63,45,67,45),fill=ink,width=2)
lcd=low.resize((336,232),Image.Resampling.NEAREST);px=lcd.load()
# Fine visible inactive LCD grid in close-ups, plus slight angle/clouding. No invented plot text.
for y in range(lcd.height):
 for x in range(lcd.width):
    r,g,b=px[x,y];edge=min(x,y,lcd.width-x-1,lcd.height-y-1);q=-5*(x%4==0 or y%4==0)-int(7*max(0,1-edge/12))
    px[x,y]=(max(0,r+q),max(0,g+q),max(0,b+q))
d=ImageDraw.Draw(lcd)
# A single branching hairline at upper right, kept away from the readable envelope.
d.line([(330,0),(311,22),(304,42),(290,54),(279,81),(258,91)],fill='#4c5c43',width=3)
d.line([(304,42),(316,61),(320,76)],fill='#58694b',width=2)
d.line([(312,22),(312,11),(300,0)],fill='#65734e',width=2)
d.line([(328,1),(309,23),(302,43),(288,55),(277,82),(257,92)],fill='#d1dda9',width=1)
lcd.save(out/'MonochromeLCD.png',optimize=True)
# Actual rubber key legends atlas. 3 columns × 4 rows, call / end / navigation glyphs.
key=Image.new('RGB',(384,512),'#494944');d=ImageDraw.Draw(key)
bold='/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'
norm='/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed.ttf'
f=ImageFont.truetype(bold,52);sm=ImageFont.truetype(norm,22)
labels=[('1',''),('2','ABC'),('3','DEF'),('4','GHI'),('5','JKL'),('6','MNO'),('7','PQRS'),('8','TUV'),('9','WXYZ'),('*',''),('0','+'),('#','')]
for i,(a,b) in enumerate(labels):
    x=(i%3)*128;y=(i//3)*128
    d.rounded_rectangle((x+1,y+1,x+126,y+126),radius=10,fill='#55554e')
    d.text((x+64,y+46),a,font=f,anchor='mm',fill='#dbd4bb')
    if b:d.text((x+64,y+92),b,font=sm,anchor='mm',fill='#c6c1a8')
px=key.load()
for _ in range(9000):
    x=rng.randrange(384);y=rng.randrange(512);r,g,b=px[x,y];q=rng.randint(-12,10)
    px[x,y]=(max(0,r+q),max(0,g+q),max(0,b+q))
key.save(out/'KeyLegends.png',optimize=True)
