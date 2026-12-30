from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import random,math,re,uuid
root=Path("Assets/_Game/Floors/ChildhoodII")
source=root/"Materials"
out=root/"RoomSurfaces"
out.mkdir(exist_ok=True,parents=True)
base=(source/"Watermarked parquet.mat").read_text(encoding="utf-8-sig")
import_template=(source/"Watermarked parquet.png.meta").read_text(encoding="utf-8-sig")
material_meta=(source/"Watermarked parquet.mat.meta").read_text(encoding="utf-8-sig")
def guid(p):
 if p.exists(): return re.search(r"(?m)^guid: (\w+)$",p.read_text(encoding="utf-8-sig"))[1]
 return uuid.uuid5(uuid.NAMESPACE_URL, "family-portrait/childhood-ii/"+p.name).hex
n=128
def make(name,style,rgb,seed):
 rng=random.Random(seed)
 img=Image.new("RGB",(n,n))
 px=img.load(); line=ImageDraw.Draw(img)
 for y in range(n):
  for x in range(n):
   fr=(math.sin(x*math.tau/n*3+.73*math.sin(y*math.tau/n*2))+math.cos(y*math.tau/n*4+x*math.tau/n*2))*7
   fr+=rng.choice((-7,-4,-1,2,4,9))
   if style=="tile":
    tx,ty=x%32,y%32
    fr+=(9 if (x//32+y//32)%2==0 else -18)
    if min(tx,ty,31-tx,31-ty)<2:fr-=39
    elif min(tx,ty)<3:fr+=25
   elif style=="floor":
    tx=(x+16*((y//16)%2))%32; ty=y%16
    if tx<1 or ty<1:fr-=29
    else:fr+= (x//32+y//16)%3*4-7
    fr+=7*math.sin(y*math.tau/8+.15*math.sin(x*.13))
   elif style=="cloth":
    fr+=4*(1 if ((x//2+y//2)&1)==0 else -1)
    if 13<abs(x-n//2)<21 or 29<abs(y-n//2)<34:fr+=16
   elif style=="wall":
    tx=x%32
    fr+=(11 if tx<7 else -5)
    odd=(x//16+y//16)%2
    if (x+5*y)%30<4 and odd: fr+=12
   elif style=="print":
    ax=(x%32)-16; ay=(y%32)-16
    fr+=20 if min(abs(ax),abs(ay))<2 else -9
   else:
    fr+=6*math.cos(x*math.tau/32+y*math.tau/64)
   px[x,y]=tuple(max(0,min(255,round(value+fr))) for value in rgb)
 # Finite scratches and hairline fractures are drawn in the texture tile, not UV seam.
 for k in range(13 if style=="tile" else 23):
  x,y=rng.randint(9,115),rng.randint(9,115)
  lx=rng.randint(2,7); ly=rng.randint(1,7)
  ink=tuple(max(0,v-rng.randrange(18,39)) for v in rgb)
  line.line([(x,y),(x+lx,y+ly),(x+lx//2,y+ly+4)],fill=ink,width=1)
 if style=="print":
  for ox,oy in ((10,20),(70,62),(42,92)):
   ink=(101,107,130)
   line.line([(ox,oy+12),(ox+9,oy),(ox+19,oy+11),(ox+19,oy+22),(ox,oy+22),(ox,oy+12)],fill=ink,width=1)
   line.line([(ox-3,oy+5),(ox+21,oy+22)],fill=(107,79,84),width=2)
 image=(Path("Assets/_Game/Art/Environment/Apartment") if name=="Washed ash veneer" else out)/(name+".png");cfg=Path(str(image)+".meta");m=out/(name+".mat");cfgm=Path(str(m)+".meta")
 img.save(image,optimize=True)
 g=guid(cfg);gm=guid(cfgm)
 cfg.write_text(re.sub(r"(?m)^guid: \w+$","guid: "+g,import_template),encoding="utf8")
 cfgm.write_text(re.sub(r"(?m)^guid: \w+$","guid: "+gm,material_meta),encoding="utf8")
 data=base.replace("m_Name: Watermarked parquet","m_Name: "+name)
 data=data.replace("80d1cd0a8cb73fe6e87f420df8e5d5de",g)
 data=re.sub(r"(?m)^    - _BaseColor: .*","    - _BaseColor: {r: 1, g: 1, b: 1, a: 1}",data)
 data=re.sub(r"(?m)^    - _Color: .*","    - _Color: {r: 1, g: 1, b: 1, a: 1}",data)
 data=re.sub(r"(?m)^    - _Smoothness: .*","    - _Smoothness: 0.1",data)
 m.write_text(data,encoding="utf8")
for record in (
 ("Discoloured bath tile","tile",(136,157,152),101),
 ("Soap stained mosaic","tile",(88,116,112),102),
 ("Cracked linoleum","floor",(102,122,128),103),
 ("Wet hallway plaster","wall",(132,140,159),104),
 ("Chipped enamel","metal",(115,128,127),105),
 ("Threadbare green fabric","cloth",(79,102,92),106),
 ("School paper and chalk","print",(176,169,151),107),
 ("Washed ash veneer","metal",(118,106,108),108),
):
 make(*record)
print("8 authored polar surfaces")
