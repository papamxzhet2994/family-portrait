"""Draw the Family Album interface assets without external art. Requires Pillow."""
from pathlib import Path
from random import Random
from math import hypot, sin
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Assets/_Game/Art/UI/FamilyAlbum"
OUT.mkdir(parents=True, exist_ok=True)

def sheet(name, width, height, seed, squared=False):
    ratio = width / height
    rng = Random(seed)
    img = Image.new("RGBA", (width, height))
    d = ImageDraw.Draw(img)
    wobble = lambda value: value + rng.choice((-2, -1, 0, 0, 1, 2))
    n = 7 if min(width, height) >= 210 else 3
    xs = list(range(n, width-n, max(3,width//45)))+[width-n]
    ys = list(range(n, height-n, max(3,height//46)))+[height-n]
    outline = ([(x, wobble(n)) for x in xs] + [(wobble(width-n), y) for y in ys]
               + [(x, wobble(height-n)) for x in reversed(xs)] + [(wobble(n), y) for y in reversed(ys)])
    d.polygon(outline, fill=(229, 204, 157, 255))
    p = img.load()
    for y in range(height):
        for x in range(width):
            if not p[x, y][3]:
                continue
            e = min(x-n, y-n, width-n-x, height-n-y)
            worn = 15 * max(0, 1-e/24) + 8 * (x/width)**3 + 4*(y/height)**2
            ripple = sin(x/57 + y/86) * 2.4 + sin(x/23 - y/18) * 1.2
            noise = rng.choice((-5,-3,-1,0,1,2,4,6))
            v = (229, 208, 169) if squared else (233, 209, 166)
            p[x,y] = tuple(max(0,min(255,round(k-worn+ripple+noise))) for k in v)+(255,)
    marks = Image.new("RGBA", img.size)
    m = ImageDraw.Draw(marks)
    if squared:
        for x in range(19, width-11, 24):
            m.line((x, 13, x, height-14), fill=(54, 80, 77, 32), width=1)
    if ratio < 2:
        for y in range(24, height-10, 25):
            m.line((n+9, y, width-n-8, y+1), fill=(77, 62, 44, 21 if not squared else 30), width=1)
        if height > 400:
            m.line((int(width*.13), 14, int(width*.13)+2, height-14), fill=(126, 46, 40, 35), width=2)
    for _ in range((width*height)//320):
        x,y = rng.randrange(n+4,width-n-4),rng.randrange(n+4,height-n-4)
        l = rng.randint(1,3)
        m.line((x,y,x+l,y-1), fill=(77,51,32,rng.randrange(9,43)),width=1)
    if height > 300:
        for center in [(width-int(width*.13),int(height*.2)), (int(width*.26),int(height*.76))]:
            x,y=center
            m.arc((x-41,y-25,x+43,y+30),15,305,fill=(110,61,34,25),width=3)
    img = Image.alpha_composite(img,marks)
    d = ImageDraw.Draw(img)
    d.line(outline+[outline[0]], fill=(97, 63, 43, 210), width=2)
    img.quantize(colors=112,method=Image.Quantize.FASTOCTREE).save(OUT/(name+".png"),optimize=True)

def mark(name, size, render, seed):
    scale=3
    canvas=Image.new("RGBA",(size[0]*scale,size[1]*scale))
    maker=ImageDraw.Draw(canvas); rng=Random(seed)
    def line(points,width,ink=(255,255,255,255)):
        maker.line([(round(x*scale),round(y*scale)) for x,y in points],fill=ink,width=round(width*scale),joint="curve")
    render(line, maker, rng, scale)
    canvas.resize(size,Image.Resampling.LANCZOS).save(OUT/(name+".png"),optimize=True)

def selecting(line,d,rng,s):
    for i in range(19):
        dy=i*2.35
        line([(5+rng.randint(-4,7),7+dy),(61,5+dy),(148,7+dy),(234,5+dy),(310+rng.randint(-9,6),4+dy)],
             rng.uniform(2.5,4.4),(255,255,255,rng.randint(158,223)))
    line([(9,50),(88,47),(172,45),(289,43)],1.9,(255,255,255,180))
    line([(12,5),(132,6),(275,5),(304,7)],1.3,(255,255,255,130))

def stitch(line,d,rng,s):
    line([(6,42),(14,35),(22,18),(36,9),(43,7)],5.2)
    line([(23,42),(24,30),(19,23),(13,20)],1.8)
    line([(32,27),(35,21),(37,14),(33,11)],1.6)
    line([(4,36),(9,37),(10,44),(8,46)],1.6)
    line([(40,4),(46,5),(47,11),(45,14)],1.6)

def doodle(line,d,rng,s):
    main=(121,44,40,231); thin=(124,42,37,105)
    body=[(27,105),(22,78),(25,59),(36,37),(60,26),(86,26),(105,37),(117,52),(124,73),(123,99)]
    line(body,4.2,main)
    line([(x+3,y-3) for x,y in body],2.1,thin)
    for coords in [[(22,76),(15,77),(13,88),(16,103),(25,112),(37,108),(39,97),(31,79),(22,76)],
                   [(122,76),(132,78),(134,88),(131,105),(120,111),(111,107),(110,93),(114,80),(122,76)]]:
        line(coords,3.8,main)
    line([(118,112),(114,127),(124,142),(114,148),(92,145),(74,152),(53,149),(44,151),(39,160)],2.8,main)
    for xs,ys in [(28,29),(126,42),(146,94),(63,136)]:
        line([(xs-6,ys),(xs,ys-1),(xs+4,ys+5)],1.5,thin)

def slash(line,d,rng,s):
    line([(4,6),(16,18),(28,15),(43,24),(59,19),(84,29),(113,23),(141,34),(169,30),(192,38)],4.3)
    line([(8,9),(27,14),(55,20),(91,25),(138,31),(183,36)],1.4,(255,255,255,140))

sheet("AlbumCover",460,590,19)
sheet("NotePaper",372,404,21)
sheet("LabelPaper",475,100,29,True)
mark("PencilSelection",(320,55),selecting,140)
mark("ThreadStitch",(50,50),stitch,64)
mark("RedHeadphones",(158,168),doodle,80)
mark("ScratchUnderline",(197,44),slash,49)
