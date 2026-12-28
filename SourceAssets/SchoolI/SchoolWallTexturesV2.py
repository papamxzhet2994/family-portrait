"""School I v2 architectural paint and mineral panel textures.

Original, periodic 1024px albedo + URP packed surfaces (R metallic, G occlusion,
B height, A smoothness). Deliberately matte, muted, with localized wear rather than large
high-contrast turbulence. Run after the school authoring and SchoolIPBR passes.
Requires NumPy (available in Blender's Python). No external texture sources.
Native School meshes lack tangent streams; no normal maps are produced.
"""
import math
import re
import struct
import uuid
import zlib
from pathlib import Path
import numpy as np

N = 1024
ROOT = Path(__file__).resolve().parents[2] / "Assets/_Game/Floors/SchoolI/Materials"
PALETTE = {
    # Low-sheen limewash, three oil-painted school colours, red equipment paint,
    # and matte pressed/mineral ceiling slab. "brick" is a paint material used
    # by small equipment switches/cables, not masonry; do not draw brick joints.
    "wash":    ((184, 183, 170), (152, 149, 134), .84, "plaster"),
    "mint":    ((104, 127, 110), (146, 142, 122), .76, "paint"),
    "blue":    ((92, 113, 127), (139, 137, 122), .74, "paint"),
    "rustRed": ((119, 77, 65), (149, 136, 117), .76, "paint"),
    "brick":   ((135, 78, 64), (139, 131, 117), .68, "hardware"),
    "ceiling": ((191, 190, 177), (155, 151, 136), .86, "mineral"),
}
Y, X = np.mgrid[0:N, 0:N].astype(np.float32)
X, Y = (X+.5)/N, (Y+.5)/N

def smooth(a):
    t = np.clip(a,0,1)
    return t*t*(3-2*t)

def periodic(rng, nx, ny):
    """Toroidal cubic interpolation of a seed-stable random lattice."""
    def axis(k):
        q = (np.arange(N, dtype=np.float32)+.5)*k/N
        i = q.astype(np.int32)
        return i % k, (i+1) % k, smooth(q-i)
    a, b, tx = axis(nx)
    c, d, ty = axis(ny)
    v = rng.uniform(-1,1,(ny,nx)).astype(np.float32)
    top = v[c[:,None],a[None,:]]*(1-tx) + v[c[:,None],b[None,:]]*tx
    bot = v[d[:,None],a[None,:]]*(1-tx) + v[d[:,None],b[None,:]]*tx
    return top*(1-ty[:,None])+bot*ty[:,None]

def wrap_delta(v, c):
    return (v-c+.5)%1-.5

def paint_marks(rng, mode):
    """Sparse layered wear: flakes, shallow scuffs, mineral pores.
    Every island is drawn in wrap-aware coordinates, so it tiles without seams.
    A chip has an irregular boundary, thin darker recess and exposed substrate.
    """
    flakes=np.zeros((N,N),np.float32)
    rim=np.zeros_like(flakes)
    scuffs=np.zeros_like(flakes)
    jitter=periodic(rng,81,73)
    chip_count={"plaster":11,"paint":22,"hardware":12,"mineral":4}[mode]
    for _ in range(chip_count):
        cx, cy = rng.uniform(0,1,2)
        dx, dy = wrap_delta(X,cx), wrap_delta(Y,cy)
        rx=rng.uniform(.003,.016)
        ry=rx*rng.uniform(.22,.85)
        if mode=="plaster":
            rx*=1.24; ry*=1.55
        ang=rng.uniform(-math.pi,math.pi)
        a=dx*math.cos(ang)+dy*math.sin(ang)
        b=-dx*math.sin(ang)+dy*math.cos(ang)
        dist=np.sqrt((a/rx)**2+(b/ry)**2)+jitter*.34
        core=1-smooth((dist-.72)/.28)
        lip=np.maximum(0,(1-smooth((dist-.91)/.25))-core)
        flakes=np.maximum(flakes,core*rng.uniform(.58,1))
        rim=np.maximum(rim,lip*.72)
    # Thin, tapering rubbing marks left by desks and daily contact. Subtle
    # marks use a finite local length, not uniform horizontal striping.
    for _ in range(24 if mode in ("paint","hardware") else 9):
        cx,cy=rng.uniform(0,1,2)
        dx,dy=wrap_delta(X,cx),wrap_delta(Y,cy)
        angle=rng.choice((0.,.11,-.16,.33,-.55,1.49))
        a=dx*math.cos(angle)+dy*math.sin(angle)
        b=-dx*math.sin(angle)+dy*math.cos(angle)
        length=rng.uniform(.008,.045)
        width=rng.uniform(.001,.0027)
        w=np.clip(1-np.abs(a)/length,0,1)
        mark=w*(1-smooth(abs(b+jitter*.0007)/(width*(.32+.68*w))))
        scuffs=np.maximum(scuffs,mark*rng.uniform(.3,.85))
    return flakes,rim,scuffs

def tex(name):
    base, substrate, roughness, mode=PALETTE[name]
    rng=np.random.default_rng(int.from_bytes(name.encode(),"little")+20261228)
    broad=periodic(rng,4,4)
    trowel=periodic(rng,17,13)
    roller=periodic(rng,71,91)
    grain=periodic(rng,234,217)
    dust=periodic(rng,38,53)
    # Fine mineral porosity, not image-space noise speckles forming "blobs".
    small=rng.uniform(-1,1,(N,N)).astype(np.float32)
    pores=smooth((-.61-grain-.13*small)/.38)
    weather=smooth((-broad+.24*dust-.20)/.64)
    if mode=="plaster":
        q=2.7*broad+2.6*trowel+1.5*roller+1.5*grain+.5*small-4.8*weather-3.5*pores
    elif mode=="mineral":
        q=1.5*broad+1.5*trowel+1.8*roller+1.2*grain+.7*small-2.7*pores
    else:
        q=1.8*broad+1.3*trowel+.65*roller+.75*grain+.40*small-2.8*weather-1.6*pores
    flake,rim,scuffs=paint_marks(rng,mode)
    if mode in ("paint", "plaster"):
        # Old runs under the oil paint and bloom where the wash absorbed damp.
        runs=periodic(rng,61,6)
        damp=smooth((weather+.25*runs+.16*trowel-.40)/.67)
        q+=3.8*trowel+2.6*runs-10*damp-2.6*pores
        flake=np.maximum(flake,smooth((damp+.24*grain+.15*dust-.97)/.31))
    strength=.74 if mode=="plaster" else .62 if mode=="mineral" else .87
    worn=np.clip(flake*strength,0,.9)
    color=np.array(base,dtype=np.float32)[None,None,:]+q[...,None]
    color=color*(1-worn[...,None])+np.array(substrate,dtype=np.float32)[None,None,:]*worn[...,None]
    # Avoid saturated stains under existing cyan room lighting.
    color+=scuffs[...,None]*np.array([12,11,8])-rim[...,None]*13
    color+=weather[...,None]*np.array([.15,-.7,-1.45])
    rough=np.clip(roughness-(.14 if mode=="paint" else 0)+.044*roller+.08*weather+.07*pores+.16*flake+.09*scuffs,.42,.95)
    ao=np.clip(.99-.028*pores-.055*rim-.015*flake,.90,1.)
    rgb=np.round(np.clip(color,0,255)).astype(np.uint8)
    mask=np.zeros((N,N,4),np.uint8)
    mask[:,:,1]=np.round(ao*255).astype(np.uint8)
    relief=.62+.066*trowel+.041*roller+.03*grain-.13*pores-.38*flake+.10*rim-.16*scuffs
    mask[:,:,2]=np.round(np.clip(relief,0,1)*255).astype(np.uint8)
    mask[:,:,3]=np.round((1-rough)*255).astype(np.uint8)
    return rgb, mask

def png(arr):
    h,w,c=arr.shape
    # Sub filter cuts disk size while preserving every 8-bit texel.
    prev=np.concatenate((np.zeros((h,1,c),np.uint8),arr[:,:-1]),axis=1)
    sub=(arr-prev).reshape(h,-1)
    scan=np.concatenate((np.ones((h,1),np.uint8),sub),axis=1).tobytes()
    def chunk(tag,data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2 if c==3 else 6,0,0,0))+chunk(b"IDAT",zlib.compress(scan,9))+chunk(b"IEND",b"")

def config(meta, guid, linear=False):
    meta=re.sub(r"(?m)^guid: \w+","guid: "+guid,meta)
    values={"sRGBTexture":0 if linear else 1,"filterMode":2,"aniso":8,
            "maxTextureSize":N,"textureCompression":1,"alphaIsTransparency":0,"enableMipMap":1}
    for key,v in values.items():
        meta,count=re.subn(r"(?m)^(\s*"+key+r": ).*$",lambda m:m[1]+str(v),meta)
        assert count==1,(guid,key)
    if linear:
        if re.search(r"(?m)^\s*alphaSource:",meta):
            meta=re.sub(r"(?m)^(\s*alphaSource: ).*$",r"\g<1>1",meta)
        else:
            meta=meta.replace("  alphaIsTransparency: 0","  alphaSource: 1\n  alphaIsTransparency: 0")
    return meta

def bind(mat, guid):
    keywords=mat.split("  m_ValidKeywords:",1)[1].split("  m_InvalidKeywords:",1)[0]
    assert "_NORMALMAP" not in keywords
    keys=set(re.findall(r"(?m)^  - (\S+)$",keywords))
    keys.update(("_METALLICSPECGLOSSMAP","_OCCLUSIONMAP"))
    mat=re.sub(r"(?ms)^  m_ValidKeywords:.*?(?=^  m_InvalidKeywords:)",
               "  m_ValidKeywords:\n"+"".join("  - "+k+"\n" for k in sorted(keys)),mat)
    scale=re.search(r"(?m)^    - _BaseMap:\n.*\n        m_Scale: (.*)$",mat)[1]
    for slot in ("MetallicGlossMap","OcclusionMap"):
        pattern=rf"(?m)(    - _{slot}:\n        m_Texture: ).*\n        m_Scale: .*"
        mat,count=re.subn(pattern,lambda m:m[1]+"{fileID: 2800000, guid: "+guid+", type: 3}\n        m_Scale: "+scale,mat)
        assert count==1
    # Paint should not yield hard white environment highlights. Still retain
    # diffuse and direct lighting from the existing rig.
    for key,v in {"OcclusionStrength":.65,"Smoothness":1}.items():
        mat,count=re.subn(r"(?m)^(    - _"+key+r": ).*$",lambda m:m[1]+str(v),mat)
        assert count==1
    return mat

def run(root=ROOT, preview=None):
    rows=[]
    for name in PALETTE:
        rgb,mask=tex(name)
        base=root/(name+".png")
        meta=base.with_name(base.name+".meta")
        old=meta.read_text()
        guid=re.search(r"(?m)^guid: (\w+)$",old)[1]
        base.write_bytes(png(rgb))
        settings=config(old,guid)
        if settings != old:
            meta.write_text(settings,newline="\n")
        packed=root/(name+"-Surface.png")
        mp=packed.with_name(packed.name+".meta")
        if mp.exists():
            packed_meta=mp.read_text()
            packed_guid=re.search(r"(?m)^guid: (\w+)$",packed_meta)[1]
        else:
            packed_meta=old
            packed_guid=uuid.uuid5(uuid.NAMESPACE_URL,"FamilyPortrait/SchoolI/WallV2/"+name+"/Surface").hex
        packed.write_bytes(png(mask))
        settings=config(packed_meta,packed_guid,True)
        if not mp.exists() or settings != packed_meta:
            mp.write_text(settings,newline="\n")
        mat=root/(name+".mat")
        mat.write_text(bind(mat.read_text(),packed_guid),newline="\n")
        # Repeat edge/normal neighbor differences must be comparable rather
        # than showing a seam. All maps wrap Repeat with mipmaps/trilinear.
        for arr in (rgb,mask):
            values=arr.astype(np.int16)
            for axis in (0,1):
                before=np.take(values,0,axis=axis)
                after=np.take(values,-1,axis=axis)
                seam=np.mean(abs(after-before))
                internal=np.mean(abs(np.diff(values,axis=axis)))
                assert seam<internal*1.35+.18,(name,axis,seam,internal)
        lum=rgb.mean(axis=2)
        print(name, "RGB mean",np.round(rgb.mean(axis=(0,1)),2),
              "luma p5/p95",np.percentile(lum,[5,95]),
              "rough mean",round(1-mask[:,:,3].mean()/255,3))
        if preview is not None:
            # Three swatches: full tile, repeat at 1/4 scale, and neutral
            # shaded preview. This is a material audit, not a Unity capture.
            swatch=rgb[::4,::4]
            repeat=np.tile(rgb[::8,::8],(2,2,1))
            illumination=(.58+.42*np.cos(np.linspace(-math.pi/2,math.pi/2,256)))[:,None,None]
            shaded=np.uint8(np.round(swatch*illumination))
            rows.append(np.concatenate((swatch,repeat,shaded),axis=1))
    if preview is not None:
        preview.write_bytes(png(np.concatenate(rows,axis=0)))

if __name__=="__main__":
    import sys
    run(preview=Path(sys.argv[1]) if len(sys.argv)>1 else None)
