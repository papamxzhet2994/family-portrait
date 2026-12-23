"""Use the approved Family Portrait floor interlude as the actual photograph.
Run with system Python 3 + Pillow and ffmpeg before building the Blender mesh.
No new generation/reinterpretation of the four characters; frame 0, de-skewed.
"""
from pathlib import Path
import tempfile, subprocess
from PIL import Image,ImageEnhance,ImageFilter,ImageDraw
import random

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/family_portrait'
SOURCE=Path('Assets/_Game/Floors/ChildhoodII/Resources/FloorTransitions/family-portrait.mp4')

def main():
    OUT.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory() as d:
        clip=ROOT/SOURCE
        if not clip.exists(): # Support shallow/sparse working copies as well.
            clip=Path(d)/'source.mp4'
            clip.write_bytes(subprocess.check_output(['git','-C',str(ROOT),'show','HEAD:'+SOURCE.as_posix()]))
        frame=Path(d)/'frame.png'
        subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-i',str(clip),'-frames:v','1',str(frame)],check=True)
        im=Image.open(frame).convert('RGB')
        if im.size!=(354,250):raise ValueError('Interlude has changed: review photograph crop.')
        im=im.transform((476,322),Image.Transform.QUAD,(32,31,43,246,331,212,313,10),Image.Resampling.BICUBIC)
        # Keep the original graphite values while lifting the reproduction out of the picture frame's shadow.
        im=ImageEnhance.Brightness(im).enhance(1.18); im=ImageEnhance.Contrast(im).enhance(1.04)
        im=Image.blend(im,Image.new('RGB',im.size,(161,134,91)),.095)
        base=Image.new('RGB',(512,352),(194,173,133));base.paste(im,(18,15))
        rng=random.Random(434)
        pix=base.load()
        for y in range(base.height):
            for x in range(base.width):
                t=min(x,y,base.width-1-x,base.height-1-y)
                v=(rng.random()-.5)*5-6*max(0,1-t/8)
                pix[x,y]=tuple(max(0,min(255,round(a+v))) for a in pix[x,y])
        base.save(OUT/'FamilyPrint.png',optimize=True)

if __name__=='__main__':main()
