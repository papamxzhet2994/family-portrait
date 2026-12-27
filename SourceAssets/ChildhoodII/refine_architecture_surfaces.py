"""Generate seamless, original PBR architecture textures for the Childhood II shell.

Run from repository root with Python, numpy, scipy and Pillow.
No prefab, UV scale, material GUID, collider or room arrangement is altered.
The earlier author_room_surfaces.py/author_rooms.py are historical first-pass sources.
"""
from pathlib import Path
import math
import re
import uuid
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import map_coordinates, gaussian_filter

N = 1024
Y, X = np.mgrid[0:N, 0:N].astype(np.float32)
X /= N
Y /= N
ROOT = Path("Assets/_Game/Floors/ChildhoodII")
MAT = ROOT / "Materials"
SURF = ROOT / "RoomSurfaces"


def smoothstep(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def noise(rng, nx, ny=None):
    """Toroidal cubic interpolation of a coarse random lattice, in normalized units."""
    ny = nx if ny is None else ny
    lattice = rng.normal(0, 1, (ny, nx))
    value = map_coordinates(lattice, [Y*ny, X*nx], order=3, mode="grid-wrap")
    return value / max(.001, value.std())


def rgb(base, variation, shade=(1, 1, 1)):
    return np.asarray(base)[None, None, :] + variation[:, :, None]*np.asarray(shade)[None, None, :]


def seams(v, count, offset=0):
    t = (v*count + offset) % 1
    return np.minimum(t, 1-t)/count


def parquet(seed):
    rng = np.random.default_rng(seed)
    row = np.floor(Y*8).astype(int)
    shift = np.array([0,.36,.71,.18,.53,.9,.29,.65])[row]
    row_frac = (Y*8)%1
    col = ((X*2+shift)%2).astype(int)
    split = np.minimum(seams(Y,8), seams(X,2,shift))
    groove = 1-smoothstep(.0012,.0038,split)
    lip = np.exp(-((split-.0045)/.0025)**2)
    plank = rng.uniform(-5,5,(8,2))[row,col]
    phase = noise(rng,6,16)*.8
    grain = (np.sin(2*math.pi*(Y*150+.045*np.sin(X*math.tau*3)+phase))*1.6
             +noise(rng,9,180)*2.4+noise(rng,3,68)*3.2+noise(rng,12,370)*1.3)
    knot = np.zeros_like(X)
    for cx,cy,r in [(0.23,.184,.023),(.72,.79,.016),(.48,.558,.020)]:
        dx=(X-cx+.5)%1-.5;dy=(Y-cy+.5)%1-.5
        dist=np.sqrt((dx*.50)**2+(dy*1.6)**2)
        knot += np.cos(dist*420)*np.exp(-dist*dist/r**2)*4.5-7*np.exp(-(dist/(r*.32))**2)
    damp=smoothstep(.1,1.8,noise(rng,5)+noise(rng,12)*.18)
    abrasion=smoothstep(.15,1.7,noise(rng,12)*.8+noise(rng,37)*.2)
    v=plank+grain+knot+noise(rng,44)*.9+lip*5-groove*19-damp*8+abrasion*4
    color=rgb((79,86,87),v,(1.05,1,.95))
    color-=damp[:,:,None]*np.array([2,0,-1])
    height=.58-groove*.55+lip*.035+grain*.011+noise(rng,90)*.007
    rough=np.clip(.77+abrasion*.11-damp*.12+groove*.13+noise(rng,30)*.025,.48,.96)
    return color,height,rough


def wallpaper(seed):
    rng=np.random.default_rng(seed)
    # Four faded wallpaper drops and a restrained, old vine/lozenge motif.
    u=(X*4)%1
    v=(Y*4)%1
    dx=u-.5;dy=v-.5
    leaves=np.zeros_like(X)
    for ox,oy,a in [(.15,-.15,.62),(-.15,.15,.62),(-.15,-.15,-.62),(.15,.15,-.62)]:
        qx=dx-ox;qy=dy-oy;z=qx*math.cos(a)+qy*math.sin(a);w=-qx*math.sin(a)+qy*math.cos(a)
        leaf=np.sqrt((z/.075)**2+(w/.19)**2)
        leaves=np.maximum(leaves,1-smoothstep(.90,1.05,leaf))
    stem=np.exp(-((dx-.03*np.sin(dy*math.tau))/.014)**2)*(abs(dy)<.28)
    ornament=np.maximum(leaves,stem)
    stripe=np.exp(-((abs(dx)-.42)/.019)**2)*.7+np.exp(-((abs(dx)-.35)/.012)**2)*.35
    join=1-smoothstep(.0008,.0028,seams(X,4))
    broad=noise(rng,5,4)*2+noise(rng,13,9)*1.5
    wet=smoothstep(.25,1.9,noise(rng,4,3)+noise(rng,9)*.35)
    fade=np.clip(.75+.16*noise(rng,6,9),.24,1)
    tornfield=noise(rng,10,8)*.8+noise(rng,43,33)*.19+noise(rng,130,100)*.065
    tear=smoothstep(1.49,1.54,tornfield)
    edge=smoothstep(1.39,1.48,tornfield)*(1-tear)
    fibers=noise(rng,220,82)*.8+noise(rng,75,240)*.7
    value=broad+fibers-wet*10-ornament*9*fade-stripe*6*fade-join*8
    color=rgb((121,129,123),value,(1.0,1.0,.90))
    under=rgb((95,90,77),noise(rng,75)*3+noise(rng,14)*4+noise(rng,180)*2)
    color=color*(1-tear[:,:,None])+under*tear[:,:,None]+edge[:,:,None]*np.array([14,12,8])
    height=.60-join*.12+ornament*.018+stripe*.025-tear*.35+edge*.06+fibers*.008
    rough=np.clip(.90+tear*.055-wet*.07+noise(rng,22)*.025,.71,.97)
    return color,height,rough


def plaster(seed):
    rng=np.random.default_rng(seed)
    stains=smoothstep(.05,1.7,noise(rng,4,5)+noise(rng,8,7)*.4)
    mottled=noise(rng,17)*2.1+noise(rng,43)*1.6+noise(rng,150)*.8
    pits=smoothstep(.9,1.8,noise(rng,160,91))*smoothstep(-.4,.9,noise(rng,21))
    tide=np.exp(-((stains-.58)/.06)**2)*.5
    color=rgb((131,138,149),mottled-12*stains-4*tide-8*pits,(1.10,1,.90))
    color-=stains[:,:,None]*np.array([1,-1,1])
    height=.60+mottled*.017-pits*.13
    rough=np.clip(.91-stains*.10+pits*.025+noise(rng,19)*.015,.72,.98)
    return color,height,rough


def lino(seed):
    rng=np.random.default_rng(seed)
    row=(Y*8).astype(int);shift=(row%2)*.5
    col=((X*4+shift)%4).astype(int)
    split=np.minimum(seams(X,4,shift),seams(Y,8))
    seam=1-smoothstep(.001,.0024,split)
    tile = rng.uniform(-4,4,(8,4))[row,col]
    marbling=noise(rng,11,45)*2.0+noise(rng,54,170)*.8
    rubbed=smoothstep(.05,1.8,noise(rng,9)*.8+noise(rng,21)*.25)
    stain=smoothstep(.1,1.5,noise(rng,5))
    # Irregular sparse hairline cracks, never traversing the whole gameplay floor.
    img=Image.new("L",(N,N));d=ImageDraw.Draw(img)
    for i in range(10):
        xx=int(rng.integers(30,N-90));yy=int(rng.integers(25,N-80))
        p=[(xx,yy)]
        for j in range(5):p.append((p[-1][0]+int(rng.integers(2,12)),p[-1][1]+int(rng.integers(-6,8))))
        d.line(p,fill=180,width=2)
    crack=np.asarray(img,dtype=float)/255
    v=tile+marbling+rubbed*6-stain*7-13*seam-crack*13
    color=rgb((101,119,125),v,(1,1,.93))
    height=.60-.27*seam-.20*crack+marbling*.007
    rough=np.clip(.70-stain*.07+rubbed*.12+seam*.11+noise(rng,30)*.02,.52,.94)
    return color,height,rough


def ceramic(seed, mosaic=False):
    rng=np.random.default_rng(seed)
    count=8 if mosaic else 4
    ix=(X*count).astype(int);iy=(Y*count).astype(int)
    ed=np.minimum(seams(X,count),seams(Y,count))
    grout=1-smoothstep(.0018 if mosaic else .0024,.004 if mosaic else .005,ed)
    bevel=smoothstep(.003,.008,ed)
    age=smoothstep(.0,1.5,noise(rng,5)+noise(rng,21)*.35)
    tile=rng.uniform(-7,7,(count,count))[iy,ix]
    old_stone=noise(rng,45)*1.4+noise(rng,130)*.8+noise(rng,18)*1.7
    chip=smoothstep(1.32,1.8,noise(rng,95))*np.exp(-(ed/.007)**2)*(1-grout)
    base=(88,112,107) if mosaic else (133,151,145)
    color=rgb(base,tile+old_stone-age*8-chip*13)
    # Distinct darker, dirty grout and small worn glaze pinholes.
    gr=rgb((63,76,73) if mosaic else (91,103,96),-age*6+noise(rng,190)*2)
    color=color*(1-grout[:,:,None])+gr*grout[:,:,None]
    height=.28+bevel*.33-chip*.095+old_stone*.004
    rough=np.clip((.65 if mosaic else .53)+age*.19+grout*.28+chip*.09+noise(rng,25)*.025,.41,.98)
    return color,height,rough


def guid_for(p):
    return uuid.uuid5(uuid.NAMESPACE_URL,"family-portrait/childhood-ii/architecture/"+p.name).hex


def image(array, mode):
    return Image.fromarray(np.uint8(np.clip(array,0,255)),mode)


def save_maps(folder,name,record):
    color,h,rough=record
    # Tile-safe gradients; Unity tangent normal green points in increasing texture V.
    h=gaussian_filter(h,.65,mode="wrap")
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5
    dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
    nrm=np.stack((-dx*7,dy*7,np.ones_like(h)),axis=2)
    nrm/=np.linalg.norm(nrm,axis=2,keepdims=True)
    image(color,"RGB").save(folder/(name+".png"),optimize=True)
    image((nrm*.5+.5)*255,"RGB").save(folder/(name+" Normal.png"),optimize=True)
    metallic=np.zeros((N,N,4));metallic[:,:,3]=(1-rough)*255
    image(metallic,"RGBA").save(folder/(name+" Smoothness.png"),optimize=True)
    albedo_meta=folder/(name+".png.meta")
    template=albedo_meta.read_text()
    def meta(t,normal=False,smoothness=False):
        for key,val in {"filterMode":2,"aniso":8,"maxTextureSize":1024,"textureCompression":1,
                        "sRGBTexture":0 if normal or smoothness else 1,"textureType":1 if normal else 0}.items():
            t=re.sub(r"(?m)^(\s*"+key+r":) \d+$",rf"\g<1> {val}",t)
        if smoothness and "alphaSource:" not in t:t=t.replace("  alphaIsTransparency:","  alphaSource: 1\n  alphaIsTransparency:")
        return t
    albedo_meta.write_text(meta(template))
    refs={}
    for suffix in ("Normal","Smoothness"):
        p=folder/(name+" "+suffix+".png.meta")
        g=guid_for(p);refs[suffix]=g
        t=re.sub(r"(?m)^guid: \w+$","guid: "+g,template)
        p.write_text(meta(t,normal=suffix=="Normal",smoothness=suffix=="Smoothness"))
    path=folder/(name+".mat");mat=path.read_text()
    mat=mat.replace("m_ValidKeywords: []","m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP")
    for slot,suffix in (("_BumpMap","Normal"),("_MetallicGlossMap","Smoothness")):
        mat=re.sub(r"(- "+slot+r":\n        m_Texture: )\{[^}]+\}",rf"\g<1>{{fileID: 2800000, guid: {refs[suffix]}, type: 3}}",mat)
    mat=re.sub(r"(?m)^(    - _Smoothness:) .*",r"\g<1> 1",mat)
    # Metallic channel of packed map is zero; material multiplier remains zero as well.
    path.write_text(mat)
    print(name,"mean RGB",np.round(color.mean(axis=(0,1)),2),"roughness",round(float(rough.mean()),2))


RECORDS = [
    (MAT,"Watermarked parquet",parquet,27001),
    (MAT,"Torn silver wallpaper",wallpaper,27002),
    (SURF,"Wet hallway plaster",plaster,27003),
    (SURF,"Cracked linoleum",lino,27004),
    (SURF,"Discoloured bath tile",ceramic,27005),
    (SURF,"Soap stained mosaic",lambda s:ceramic(s,True),27006),
]

if __name__=="__main__":
    for folder,name,fn,seed in RECORDS:
        save_maps(folder,name,fn(seed))
