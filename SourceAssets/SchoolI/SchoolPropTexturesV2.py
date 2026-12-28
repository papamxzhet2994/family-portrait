"""Original 512px tileable School I furniture material set, authored from
microstructure rather than baked lighting. Requires NumPy (bundled with Blender).
No photos, no artificial shadow blobs, no painted highlights. RGB albedo sRGB;
packed RGBA surface linear: metalness, neutral occlusion, height, smoothness.
No normal maps: the older baked School native meshes lack tangent streams.

Usage: python SchoolPropTexturesV2.py OUTPUT
Writes only the declared texture set, preserving Unity metadata in the project
when copied into Materials/. Use --bind when regenerating inside existing Materials/ (or run(folder,bind=True) from SchoolIAuthor). Run --preview to generate a separate contact sheet.
"""
import argparse, hashlib, math, re, struct, zlib
from pathlib import Path
import numpy as np

N = 512
PALETTE = {
    # nominal RGB, material class, roughness, metallic
    "wood": ((153, 114, 78), "wood", .62, 0),
    "varnish": ((140, 101, 68), "wood", .46, 0),
    "metal": ((113, 118, 119), "metal", .65, .35),
    "chrome": ((170, 174, 177), "metal", .35, .76),
    "enamel": ((182, 180, 161), "enamel", .42, 0),
    "chalkboard": ((65, 87, 74), "chalk", .88, 0),
    "paper": ((208, 197, 171), "paper", .84, 0),
    "fabric": ((77, 97, 106), "woven", .87, 0),
    "felt": ((108, 104, 78), "felt", .91, 0),
    "rubber": ((70, 72, 67), "rubber", .82, 0),
    "ceramic": ((192, 192, 179), "ceramic", .32, 0),
    "glassGreen": ((106, 139, 125), "glass", .31, 0),
    "screen": ((83, 106, 96), "glass", .34, 0),
    "stageRunner": ((101, 69, 64), "woven", .85, 0),
}
Q = (np.arange(N)+.5)/N
U,V = np.meshgrid(Q,Q)
TAU = math.tau
def smooth(x):
    x=np.clip(x,0,1); return x*x*(3-2*x)
def field(rng,nx,ny):
    """Toroidal cubic interpolation; continuity across both repeating seams."""
    values=rng.uniform(-1,1,(ny,nx)); x=U*nx; y=V*ny
    i=x.astype(int); j=y.astype(int)
    a=smooth(x-i); b=smooth(y-j)
    return ((1-a)*(1-b)*values[j%ny,i%nx]+a*(1-b)*values[j%ny,(i+1)%nx]
            +(1-a)*b*values[(j+1)%ny,i%nx]+a*b*values[(j+1)%ny,(i+1)%nx])
def scratch_field(rng,count,longitudinal=False):
    """Tiny restrained abrasions; no broad fake shadows or stains."""
    ret=np.zeros((N,N))
    for _ in range(count):
        x,y=rng.integers(0,N,2)
        length=rng.integers(8,41)
        angle=rng.choice((-1,1))*math.pi/2+rng.uniform(-.12,.12) if longitudinal else rng.uniform(0,TAU)
        k=np.arange(length)
        xx=(x+np.rint(k*math.cos(angle)).astype(int))%N
        yy=(y+np.rint(k*math.sin(angle)).astype(int))%N
        amp=rng.uniform(.25,.65)*np.sin(math.pi*(k+.5)/length)**.7
        np.maximum.at(ret,(yy,xx),amp)
    return ret
def textures(name):
    color,kind,roughness,metal=PALETTE[name]
    rng=np.random.default_rng(zlib.crc32(("SchoolPropV2/"+name).encode("ascii")))
    low=field(rng,5,7); medium=field(rng,19,17); fine=field(rng,99,87)
    powder=field(rng,137,139)
    scratch=scratch_field(rng,32,kind=="wood") if kind in {"wood","metal","enamel","ceramic","rubber"} else np.zeros_like(low)
    # Subtle particulate grain. Albedo models material color rather than lighting.
    delta=1.6*low+1.5*medium+1.2*fine
    R=roughness+.025*low+.025*fine
    M=np.full_like(low,metal); A=np.ones_like(low)
    hue=0
    height=.56+.035*fine-.18*scratch
    if kind=="wood":
        # Longitudinal oak/birch veneer fibres with small variable spacing.
        # The door FBX maps wall-height to V; grain flows along the full leaf.
        # Vary ring width naturally across the radial grain. Gentle continuous
        # bends stay nearly parallel to the length, unlike circular noise.
        advect=.025*field(rng,7,3)+.006*field(rng,15,7)
        phase=U+advect
        band=field(rng,31,4)
        fibre=field(rng,113,8)
        wave=TAU*(21*phase+.34*field(rng,11,3))
        growth=np.sin(wave)
        latewood=(.5+.5*np.cos(wave-.55))**7
        narrow=(.5+.5*np.cos(TAU*(67*phase+.6*fibre)))**11
        pores=smooth((field(rng,167,61)-.45)/.55)*smooth((fibre+.75)/1.2)
        pore_streak=smooth((field(rng,141,37)-.70)/.30)
        # Sparse elongated rubbed fibres, not irregular dark splotches.
        rub=smooth((field(rng,39,12)-.70)/.30)
        delta=4.5*growth+6.0*fibre+4.7*band-7.5*latewood-5.0*narrow-6.0*pores-4.0*pore_streak+1.2*low+8.0*scratch+5.5*rub
        R+=.048*fibre+.06*pores+.13*scratch+.12*rub
        hue=1.7*growth+1.4*band
        height+=.05*growth+.052*fibre-.095*latewood-.11*pores-.09*pore_streak
        R-=.055*(1-rub)
    elif kind=="metal":
        brush=field(rng,11,190)
        grain=field(rng,42,110)
        delta+=3.0*brush+1.5*grain+3.0*scratch
        R+=.065*brush+.12*scratch
        height+=.046*brush+.022*grain
    elif kind=="enamel":
        # Tiny hairline substrate scratches, never random large paint loss.
        delta+=1.3*powder-6.0*scratch
        R+=.045*powder+.18*scratch
    elif kind=="chalk":
        # Finely abraded mineral slate, weak erased-chalk dry streaks.
        erase=field(rng,8,68)*smooth((medium+.55)/1.5)
        residue=smooth((field(rng,13,87)-.35)/.65)*smooth((field(rng,6,9)+.25)/1.25)
        delta+=7.0*erase+3.1*powder+17.0*residue
        R+=.035*erase+.04*residue
    elif kind=="paper":
        fibres=field(rng,50,195)
        delta+=1.8*powder+1.9*fibres
        R+=.028*fibres
    elif kind=="woven":
        # Dense woven threads; non-directional from the distant overhead camera.
        dx=np.sin(TAU*74*U); dy=np.sin(TAU*76*V)
        weave=dx*dy
        delta+=3.6*weave+1.4*powder
        height+=.14*weave
        R+=.035*weave
    elif kind=="felt":
        delta+=3.0*powder+2.8*fine
    elif kind=="rubber":
        delta+=2.8*powder+3.1*scratch
        R+=.055*scratch
    elif kind=="ceramic":
        delta=.8*low+1.2*medium+.6*fine+2.3*scratch
        R+=.08*scratch
    elif kind=="glass":
        delta=.8*low+.75*medium+.32*fine
    RGB=np.uint8(np.rint(np.clip(np.stack([color[0]+delta+hue,color[1]+delta,color[2]+delta-hue*.75],axis=-1),0,255)))
    # G is neutral: no fictitious dark cavities in planar painted/albedo pixels.
    surface=np.uint8(np.rint(np.clip(np.stack([M,A,height,1-np.clip(R,.16,.96)],axis=-1)*255,0,255)))
    assert RGB.std(axis=(0,1)).max()<10
    assert RGB.min()>30 and RGB.max()<245
    # Opposite adjacent edge differences should be no greater than internal
    # adjacent differences + tiny quantization tolerance, in a periodic field.
    for image in (RGB,surface):
        image=image.astype(float)
        for axis in (0,1):
            seam=np.abs(np.take(image,0,axis=axis)-np.take(image,-1,axis=axis)).mean()
            interior=np.abs(np.diff(image,axis=axis)).mean()
            assert seam<=interior*1.35+.9,(name,axis,seam,interior)
    return RGB,surface
def png(a):
    h,w,c=a.shape
    # PNG Sub filter exploits the repeated channels and small physical color changes.
    rows=np.empty((h,w*c+1),np.uint8); rows[:,0]=1
    filtered=a.copy(); filtered[:,1:]=a[:,1:]-a[:,:-1]
    rows[:,1:]=filtered.reshape(h,w*c)
    def chunk(tag,data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    return (b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2 if c==3 else 6,0,0,0))
            +chunk(b"IDAT",zlib.compress(rows.tobytes(),9))+chunk(b"IEND",b""))

def bind_folder(folder):
    """Apply texture imports and URP Lit slots to existing School materials.
    Run after the old SchoolIAuthor material pass. Only owns PALETTE entries.
    Existing base material and texture GUIDs are never replaced."""
    for name in PALETTE:
        base=folder/(name+".png.meta")
        original=base.read_text()
        identity=re.search(r"(?m)^guid: (\w+)$",original)[1]
        packed=folder/(name+"-Surface.png.meta")
        prior=packed.read_text() if packed.exists() else None
        packed_id=re.search(r"(?m)^guid: (\w+)$",prior)[1] if prior else hashlib.md5(("FamilyPortrait.SchoolI:Materials/"+name+"-Surface.png").encode()).hexdigest()
        def importer(meta,identifier,linear):
            for key,val in {"guid":identifier,"sRGBTexture":0 if linear else 1,"filterMode":2,
                    "aniso":8,"maxTextureSize":N,"textureCompression":1,
                    "alphaIsTransparency":0,"enableMipMap":1}.items():
                meta,n=re.subn(r"(?m)^(\s*"+key+r": ).*$",lambda x:x[1]+str(val),meta)
                assert n==1,(identifier,key,n)
            if linear:
                if "  alphaSource:" in meta:
                    meta=re.sub(r"(?m)^  alphaSource: .*","  alphaSource: 1",meta)
                else:meta=meta.replace("  alphaIsTransparency:","  alphaSource: 1\n  alphaIsTransparency:")
            return meta
        base.write_text(importer(original,identity,False),encoding="utf8",newline="\n")
        packed.write_text(importer(prior or original,packed_id,True),encoding="utf8",newline="\n")
        p=folder/(name+".mat");mat=p.read_text()
        found=re.search(r"(?m)^    - _BaseMap:\n        m_Texture: (.+)\n        m_Scale: (.+)$",mat)
        assert found and identity in found[1],name
        scale=found[2]
        keyword_block=re.search(r"(?ms)^  m_ValidKeywords:(.*?)(?=^  m_InvalidKeywords:)",mat)[1]
        keys=set(re.findall(r"(?m)^  - (\S+)$",keyword_block))
        keys.update(("_METALLICSPECGLOSSMAP","_OCCLUSIONMAP"))
        keys.discard("_NORMALMAP")
        keys.discard("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A")
        mat=re.sub(r"(?ms)^  m_ValidKeywords:.*?(?=^  m_InvalidKeywords:)","  m_ValidKeywords:\n"+"".join("  - "+k+"\n" for k in sorted(keys)),mat)
        for slot in ("MetallicGlossMap","OcclusionMap"):
            mat,n=re.subn(r"(?m)(    - _"+slot+r":\n        m_Texture: ).*\n        m_Scale: .*",lambda q:q[1]+f"{{fileID: 2800000, guid: {packed_id}, type: 3}}\n        m_Scale: "+scale,mat)
            assert n==1,(name,slot)
        for key,val in {"Smoothness":1,"SmoothnessTextureChannel":0,"OcclusionStrength":0.0,"WorkflowMode":1}.items():
            mat,n=re.subn(r"(?m)^(    - _"+key+r": ).*$",lambda q:q[1]+str(val),mat)
            assert n==1,(name,key)
        mat,n=re.subn(r"(?m)(    - _BumpMap:\n        m_Texture: ).*$",lambda q:q[1]+"{fileID: 0}",mat)
        assert n==1
        p.write_text(mat,encoding="utf8",newline="\n")

def run(out,preview=False,bind=False):
    out.mkdir(parents=True,exist_ok=True)
    colors=[]
    for name in PALETTE:
        rgb,surface=textures(name)
        (out/(name+".png")).write_bytes(png(rgb))
        (out/(name+"-Surface.png")).write_bytes(png(surface))
        colors.append(rgb[::2,::2])
        print(name, "RGB mean",rgb.mean(axis=(0,1)).round(1), "std",rgb.std(axis=(0,1)).round(1),
              "smoothness",surface[:,:,3].mean().round(1)/255)
    if bind: bind_folder(out)
    if preview:
        # Row-major palette order; last two cells left dark as empty.
        sheet=np.zeros((4*256,4*256,3),np.uint8)+36
        for i,col in enumerate(colors):
            j,k=divmod(i,4);sheet[j*256:(j+1)*256,k*256:(k+1)*256]=col
        (out/"PropPalettePreview.png").write_bytes(png(sheet))
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("output",type=Path);p.add_argument("--preview",action="store_true");p.add_argument("--bind",action="store_true")
    args=p.parse_args();run(args.output,args.preview,args.bind)
