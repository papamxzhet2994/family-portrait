"""Оригинальные карты дерева, металла, ткани и рисунков для декора CHILDHOOD II."""
from pathlib import Path
import random
import re
import uuid
import numpy as np
from PIL import Image, ImageDraw

game = Path(__file__).resolve().parents[3] / 'Assets/_Game'
art = game / 'Art/Environment'
out = art / 'ChildhoodII/EverydayDetails'
out.mkdir(exist_ok=True)
rng = np.random.default_rng(763)
pen = random.Random(788)
size = 256
y, x = np.indices((size, size))
u, v = x / size, y / size
edge = np.minimum.reduce([x, y, size-1-x, size-1-y])
color = Image.new("RGB", (1024, 1024))
surface = Image.new("RGBA", color.size)
normal = Image.new("RGB", color.size)

def noise(w, h):
    a = rng.standard_normal((h, w)).astype('float32')
    return np.asarray(Image.fromarray(a).resize((size, size), Image.Resampling.BICUBIC))

def pack(a):
    return Image.fromarray(np.uint8(np.clip(a, 0, 255)))

def drawings(p, index):
    brown, red, blue = (81,56,41), (150,56,41), (51,85,91)
    def crayon(points, ink=brown, width=4):
        for repeat in range(3):
            p.line([(i+pen.randint(-3,3),j+pen.randint(-3,3)) for i,j in points],ink,width-repeat)
    if index == 10:
        crayon([(47,121),(54,202),(201,206),(202,110),(128,55),(36,119),(218,117)],red,6)
        crayon([(117,203),(119,150),(150,149),(152,203)])
        crayon([(68,142),(97,144),(98,167),(68,166),(68,142)],blue)
        p.ellipse((41,41,75,77),outline=(177,116,43),width=6)
        for i in range(8):
            a = i*np.pi/4
            crayon([(58+r*np.cos(a),57+r*np.sin(a)) for r in (21,34)],red,3)
    elif index == 11:
        for i, h in [(66,70),(132,110),(194,48)]:
            p.ellipse((i-24,h-18,i+24,h+21),outline=brown,width=6)
            crayon([(i,h+21),(i,174),(i-26,214),(i,174),(i+20,211)],blue)
            crayon([(i-30,h+76),(i,h+38),(i+32,h+64)])
        for k in range(12):
            crayon([(153,pen.randrange(30,85)),(213,pen.randrange(36,86))],red,3)
    elif index == 12:
        for i in range(12):
            crayon([(45+i*16,45),(25+i*16,89)],blue,3)
        crayon([(120,211),(136,115),(180,96),(136,127),(88,89),(128,125),(142,212)],brown,6)
        crayon([(35,205),(111,199),(213,211)],blue)
    elif index == 13:
        for j in range(52,208,19):
            start=pen.randrange(31,60)
            while start<174:
                n=pen.randrange(5,16)
                p.line([(start+i*4,j+pen.randrange(-6,5)) for i in range(n)],blue,2)
                start+=n*4+10
        p.ellipse((157,142,221,206),outline=red,width=4)
        p.ellipse((165,150,213,198),outline=red,width=2)
        p.line([(152,192),(223,162)],red,4)
    elif index == 14:
        p.rounded_rectangle((24,26,231,228),radius=18,outline=red,width=6)
        for i in range(3):
            p.line((55,108+i*31,204,108+i*31),blue,5)
    elif index == 15:
        for i in range(78):
            a,b=pen.randrange(20,215),pen.randrange(16,246)
            p.line((a,b,a+pen.randrange(6,35),b+pen.randrange(-3,4)),(88,103,88),1)
        for i in range(4):
            crayon([(19+5*i,101),(17+5*i,127)],(145,148,127),3)
        crayon([(15,125),(40,107)],(145,148,127),3)

# Two timbers, old enamel, oxidised steel, brass, black iron, red lacquer, ivory,
# woven cotton, paper, three crayon sheets, correspondence, tags and blackboard.
palette = [(134,81,49),(177,129,79),(120,157,146),(131,149,151),
           (193,143,76),(62,61,56),(157,58,43),(197,185,148),
           (104,133,117),(203,183,145),(212,197,158),(201,177,142),
           (177,183,159),(194,178,143),(214,187,133),(54,75,69)]
for index, base in enumerate(palette):
    grain = noise(256,256)
    age = noise(8,8)*6 + noise(32,32)*3 + grain*4
    rgb = age[...,None] + np.array(base)
    relief = age*.35
    gloss = 64 + age*.7
    metal = np.zeros_like(u)
    if index < 2:
        t = 75*v + 1.4*np.sin(u*4+3*v) + noise(4,8)*.6
        rings = 10*np.sin(t)+4*np.sin(t*5)+noise(5,170)*11
        rgb += rings[...,None]
        relief += rings*.55
        gloss += 13
    elif 2 <= index <= 7:
        chips = noise(18,18) + grain*.4 + noise(62,62)*.49 + np.maximum(0,(22-edge)*.12)
        mask = np.clip((chips-2.1)*1.8,0,1)
        rgb = rgb*(1-mask[...,None]) + (np.array((95,57,38))+age[...,None])*mask[...,None]
        relief += 8*mask + grain*1.3
        metal += [.1,.73,.68,.48,.13,.04][index-2]*(1-mask*.82)
        gloss += (103 if index in [3,4] else 55)-58*mask
    elif index == 8:
        weave = np.sin(x*1.52)*np.cos(y*1.52)+.65*np.cos(y*1.51)
        relief += weave*16
        rgb += weave[...,None]*12
        stripe = (abs(y-34)<6)|(abs(y-46)<2)|(abs(y-221)<6)|(abs(y-209)<2)
        rgb[stripe] = np.array((171,158,121))+age[stripe,None]
        for k in range(20,239,8):
            rgb[19:22,k:k+5] += 42
            rgb[234:237,k:k+5] += 42
    else:
        stain = np.clip(20-edge+noise(17,17)*4,0,30)
        rgb -= stain[...,None]*np.array((1.1,1.3,1.6))
        if 9 <= index < 15:
            rgb[124:126] -= 18
            rgb[126:128] += 12
    rgb -= np.clip(20-edge,0,15)[...,None]*1.3
    albedo = pack(rgb)
    drawings(ImageDraw.Draw(albedo), index)
    gy,gx = np.gradient(relief)
    xy = np.stack([-gx,gy,np.full_like(gx,35)],axis=2)
    tile = (size*(index%4), size*(index//4))
    normal.paste(pack(127.5+127.5*xy/np.linalg.norm(xy,axis=2,keepdims=True)),tile)
    color.paste(albedo,tile)
    surface.paste(pack(np.stack([255*metal,255-np.maximum(0,20-edge)*2,0*x,gloss],axis=2)),tile)

def write_yaml(path, data):
    path.write_text('\n'.join(line.rstrip() for line in data.split('\n')), encoding='utf8')

def metadata(path, template):
    meta = path.with_name(path.name+'.meta')
    if not meta.exists():
        s = template.read_text()
        if path.name == 'Everyday_Albedo.png':
            s = (art/'Finishes/Timber Surface.png.meta').read_text().replace('sRGBTexture: 0','sRGBTexture: 1')
        guid = uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/EverydayDetails/'+path.name).hex
        s = re.sub('guid: [0-9a-f]{32}', 'guid: '+guid, s, count=1)
        write_yaml(meta, s.replace('filterMode: 1','filterMode: 2'))
    return re.search('guid: (.*)', meta.read_text())[1]

metadata(out, art/'ChildhoodII/WornDetails.meta')
mat = (game/'Floors/ChildhoodII/RoomSurfaces/Washed ash veneer.mat').read_text()
for layer, im, template in [('Albedo',color,'Apartment/Washed ash veneer'),
                            ('Surface',surface,'Finishes/Timber Surface'),
                            ('Relief',normal,'Finishes/Timber Relief')]:
    target = out/('Everyday_'+layer+'.png')
    im.save(target)
    source = art/(template+'.png.meta')
    mat = mat.replace(re.search('guid: (.*)',source.read_text())[1],metadata(target, source))
material = out/'FP_Everyday.mat'
write_yaml(material, mat.replace('m_Name: Washed ash veneer','m_Name: FP_Everyday'))
metadata(material, game/'Floors/ChildhoodII/RoomSurfaces/Washed ash veneer.mat.meta')

