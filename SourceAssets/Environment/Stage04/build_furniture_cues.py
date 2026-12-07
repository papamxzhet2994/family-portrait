"""Original wind-up taps, wooden spring release and hand-painted birthday snapshot."""
from math import exp, pi, sin
from pathlib import Path
from random import Random
import struct
import wave
from PIL import Image, ImageDraw

R=Path(__file__).resolve().parents[3] / "Assets/_Game/Resources"
RATE=24000


def toy_sound(snap):
    duration=.33 if snap else 1.27
    times=(.009,.025,.060) if snap else (.03,.30,.55,.77,.94,1.08,1.20)
    rng=Random(32 if snap else 27)
    frames=bytearray()
    for i in range(round(RATE*duration)):
        t=i/RATE
        n=rng.uniform(-1,1)
        total=0.
        for j,start in enumerate(times):
            age=t-start
            if age<0:
                continue
            gain=(.22 if j==0 else .13) if snap else (.115+.014*j)
            resonance=sin(2*pi*((385 if snap else 705)+j*41)*age)
            rustle=n*(.15 if snap else .11)
            total+=gain*(resonance+rustle)*exp(-age*(54 if snap else 83))*min(1,age*900)
        frames.extend(struct.pack("<h",round(total*min(1,(duration-t)*25)*32767)))
    with wave.open(str(R/("ToyChestSnap.wav" if snap else "ToyChestWindup.wav")),"wb") as target:
        target.setparams((1,2,RATE,0,"NONE","not compressed"))
        target.writeframes(frames)


def birthday_print():
    im=Image.new("RGBA",(256,256))
    d=ImageDraw.Draw(im)
    d.polygon([(34,55),(212,44),(226,196),(46,219)],fill="#c9b895",outline="#3d352c",width=5)
    d.polygon([(46,69),(201,59),(212,171),(52,194)],fill="#37342d")
    d.polygon([(48,154),(211,140),(213,169),(53,192)],fill="#857965")
    # A tiny old snapshot: paper flags, a cake and the one flame in the room.
    d.line([(51,95),(94,83),(143,79),(201,86)],fill="#a09376",width=3)
    for i,(x,y) in enumerate(((63,93),(94,89),(124,83),(155,83),(185,89))):
        d.polygon([(x-7,y),(x+8,y),(x+3,y+13)],fill=("#a29778","#6d7060","#77604a")[i%3])
    d.ellipse((77,142,177,177),fill="#524b3e")
    d.polygon([(82,136),(163,128),(169,153),(89,168)],fill="#9a7155")
    d.ellipse((81,124,165,148),fill="#bba184")
    d.line([(118,135),(115,113)],fill="#e1cba5",width=6)
    d.polygon([(112,113),(108,106),(112,98),(116,104),(116,110)],fill="#dca867")
    for x,y in [(96,143),(109,143),(137,140),(152,135)]:
        d.ellipse((x,y,x+7,y+6),fill="#e0c89d")
    d.line([(70,200),(108,196),(127,197),(143,193),(169,192)],fill="#897454",width=3)
    rng=Random(192)
    for _ in range(270):
        x,y=rng.randrange(45,212),rng.randrange(62,183)
        d.point((x,y),fill=("#574f40","#968873","#767061")[rng.randrange(3)])
    im.save(R/"OldBirthdayPrint.png")


if __name__=="__main__":
    toy_sound(False)
    toy_sound(True)
    birthday_print()
