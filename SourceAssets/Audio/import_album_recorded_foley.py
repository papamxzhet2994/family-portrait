"""Prepare the Family Album's recorded CC0 Foley from the public previews.
Usage: python import_album_recorded_foley.py INPUTS OUTPUTS
Read SourceAssets/Audio/README.md for the source links and original authors.
Requires PyAV. Not needed in Unity or at runtime.
"""
import array, math, sys, wave
from pathlib import Path
import av

rate = 32000
# source, cut start/end in seconds, peak, high-pass, low-pass
specs = {
    "Camera shutter": ("shutter", .68, .87, .55, 190, 6200),
    "Phone on wood buzz": ("buzz", .385, .825, .38, 70, 800),
    "Chair on floor": ("chair", .665, 1.45, .47, 105, 3200),
    "Phone muted touch": ("tap", .106, .255, .28, 230, 1600),
    "Album leaf": ("page", .255, .63, .49, 150, 4900),
    "Key seats": ("insertion", .229, .625, .48, 110, 3400),
    "Key turns in lock": ("lock", .289, .535, .54, 100, 3300),
    "Cotton sleeve": ("cloth", .025, 1.43, .40, 270, 4600),
    "Knock on wood": ("knock", 0, .163, .60, 75, 2800),
    "Mirror and chips": ("break", .435, 1.025, .72, 125, 6900),
}
source, destination=map(Path,sys.argv[1:3])
destination.mkdir(parents=True,exist_ok=True)
for name,(key,begin,end,peak,high,low) in specs.items():
    c=array.array("h")
    with av.open(str(source/f"{key}-cc0.mp3")) as inp:
        resampler=av.AudioResampler(format="s16",layout="stereo",rate=rate)
        for f in inp.decode(audio=0):
            for out in resampler.resample(f):
                c.frombytes(bytes(out.planes[0])[:out.samples*4])
        for out in resampler.resample(None):
            c.frombytes(bytes(out.planes[0])[:out.samples*4])
    clip=c[2*round(begin*rate):2*round(end*rate)]
    # Choose the cleaner, stronger channel rather than fold phase-opposed
    # stereo phone / fabric recordings down and amplify the noise floor.
    channels=(clip[0::2],clip[1::2])
    raw=max(channels,key=lambda a:sum(v*v for v in a))
    assert len(raw) >= rate*.13, name
    lo_alpha=1-math.exp(-2*math.pi*low/rate)
    hi_alpha=1-math.exp(-2*math.pi*high/rate)
    low_state=base=0
    data=[]
    for v in raw:
        base+=hi_alpha*(v-base)
        low_state+=lo_alpha*(v-base-low_state)
        data.append(low_state)
    gain=(peak*32767)/max(abs(v) for v in data)
    release=rate*(.075 if key in ("cloth","break","chair") else .035)
    pcm=array.array("h",(round(v*gain*min(1,i/(rate*.004),(len(data)-1-i)/release))
                         for i,v in enumerate(data)))
    with wave.open(str(destination/(name+".wav")),"wb") as w:
        w.setparams((1,2,rate,len(pcm),"NONE","not compressed"))
        w.writeframes(pcm.tobytes())
    print(f"{name}: {len(pcm)/rate:.3f}s, peak {max(abs(v) for v in pcm)/32768:.3f}")
