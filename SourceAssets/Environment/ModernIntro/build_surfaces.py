"""Generate original, tileable URP base/normal pairs for the intro set.

Requires Python 3, NumPy and Pillow. No reference images or external artwork.
"""
from pathlib import Path
import hashlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / "Assets/_Game/Art/Textures/Intro/ModernSet"


def guid(path):
    return hashlib.md5(("FamilyPortrait.ModernSet/" + path).encode()).hexdigest()


def metadata(name, normal=False):
    return f"""fileFormatVersion: 2
guid: {guid(name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 1
    sRGBTexture: {0 if normal else 1}
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  maxTextureSize: 1024
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 8
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  compressionQuality: 70
  textureType: {1 if normal else 0}
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 70
    crunchedCompression: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def noise(n, f, rng):
    """Periodic bicubic interpolation, with overscan to protect tile seams."""
    pattern = rng.random((f, f)).astype(np.float32)
    tile = (n // f) * f
    source = Image.fromarray(np.pad(pattern, 2, mode="wrap"))
    enlarged = source.resize((int(tile * (f+4)/f),)*2, Image.Resampling.BICUBIC)
    crop = enlarged.crop((2 * tile // f, 2 * tile // f, 2 * tile // f + tile, 2 * tile // f + tile))
    if n != tile:
        crop = crop.resize((n, n), Image.Resampling.BILINEAR)
    return np.asarray(crop, dtype=np.float32) - .5


def dist_repeat(value, count):
    return abs((value*count+.5) % 1 - .5)


def write(name, pixels, normal=False):
    path = OUT / (name + ".png")
    Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8)).save(path, optimize=True)
    path.with_suffix(".png.meta").write_text(metadata(path.name, normal), encoding="utf-8")


def surface(name, n, seed, color, mode):
    rng = np.random.default_rng(seed)
    y,x = np.meshgrid(np.arange(n)/n,np.arange(n)/n,indexing="ij")
    low,med,small = [noise(n,f,rng) for f in (4,16,64)]
    grit = rng.normal(0,.27,(n,n))
    stain = low*med
    bump = small*.16
    tone = low*.042 + med*.035 + small*.014 + grit*.011 - abs(stain)*.145
    if mode == "paper":
        stripe = np.cos(x*8*np.pi) + .42*np.cos(x*24*np.pi)
        curl = np.sin(y*12*np.pi + .8*np.sin(x*8*np.pi))
        damask = np.exp(-13*dist_repeat(x+.01*curl,4))*(.36+.64*curl**4)
        tone += stripe*.026 - damask*.042 - .025*(stain<-.072)
        bump += stripe*.045 + damask*.20
    elif mode == "walnut":
        rings = np.sin(2*np.pi*(y*12 + .48*low + .18*np.cos(x*2*np.pi)))
        grain = np.sin(2*np.pi*(y*98 + .24*med + .45*rings))
        tone += rings*.052 + grain*.022 + low*.030
        bump += .32*rings + .18*grain
    elif mode == "floor":
        edge = np.minimum(dist_repeat(x,2),dist_repeat(y,2))
        joint = np.exp(-200*edge**2) * np.exp(-80*edge)
        chips=np.exp(-18*abs(small-.02))
        tone += chips*.033 + grit*.043 - joint*.10
        bump += chips*.19 - joint*.50
    elif mode == "cloth":
        weave = np.sin(2*np.pi*144*x)*np.sin(2*np.pi*142*y)
        slub = np.cos(2*np.pi*(y*24+.45*small))
        tone += weave*.021 + slub*.018
        bump += weave*.10 + slub*.11
    elif mode == "paint":
        gloss = np.sin(2*np.pi*(y*28+med*.32))
        tone += gloss*.018 - .090*np.maximum(0,(small-.27))
        bump += .23*small + .14*gloss

    rgb = np.array(color)[None,None,:]*(1+tone[:,:,None])
    write(name + "-base", rgb)
    dy = (np.roll(bump,-1,0) - np.roll(bump,1,0))*.77
    dx = (np.roll(bump,-1,1) - np.roll(bump,1,1))*.77
    normal = np.stack((-dx,dy,np.ones_like(dx)),axis=-1)
    normal /= np.linalg.norm(normal,axis=-1,keepdims=True)
    write(name + "-normal", (normal*.5+.5)*255, True)


def shopping_note():
    img=Image.new("RGB",(512,640),(214,203,177))
    d=ImageDraw.Draw(img)
    sans="/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
    bold="/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    font=lambda path, size: ImageFont.truetype(path,size)
    d.rectangle((19,21,493,213),fill=(59,74,55))
    d.rectangle((31,33,481,201),outline=(184,173,136),width=2)
    d.text((57,67),"БЛОКНОТ",font=font(bold,55),fill=(221,210,177))
    d.text((59,141),"для дома",font=font(sans,30),fill=(202,190,157))
    for y in range(263,578,45):
        d.line([(37,y),(475,y)],fill=(170,151,117),width=1)
    for i, word in enumerate(("Хлеб","Чай","Батарейки","Открытка","Свечи")):
        d.text((60,235+i*45),word,font=font(sans,26),fill=(94,78,66))
    for i in (0,1,2):
        y=248+i*45
        d.line([(54,y-2),(202,y+3)],fill=(108,60,54),width=2)
    d.text((226,525),"чек в прихожей",font=font(sans,23),fill=(108,60,54))
    write("shopping-note",np.asarray(img))


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True,parents=True)
    OUT.with_suffix(".meta").write_text(
        f"fileFormatVersion: 2\nguid: {guid('folder')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n",
        encoding="utf-8")
    surface("wallpaper",1024,133,(198,188,167),"paper")
    surface("walnut",1024,217,(121,83,60),"walnut")
    surface("linoleum",1024,116,(147,129,111),"floor")
    surface("linen",512,102,(197,183,158),"cloth")
    surface("wool",512,278,(128,105,87),"cloth")
    surface("paint",512,662,(152,154,141),"paint")
    shopping_note()
