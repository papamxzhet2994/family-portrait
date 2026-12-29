"""Cut an unused, isolated natural ceramic shatter from the existing CC0 source.
Run in Blender's Python: blender -b --python prepare_piggy_break.py -- INPUT_MP3 OUTPUT_WAV
Source: Brsjak, Ceramic_Break.wav, Freesound 623130, CC0 1.0.
No synthesized layers, no music, no changes to the shared wood-break cue.
"""
import aud
import numpy as np
import sys
import wave
from pathlib import Path
src,out=(Path(p) for p in sys.argv[sys.argv.index("--")+1:])
rate=32000
raw=aud.Sound.file(str(src)).rechannel(aud.CHANNELS_MONO).resample(rate).data().flatten()
# 3.742..4.421 covers the clean 3.75 ceramic strike, natural shatter and tail.
x=raw[round(3.742*rate):round(4.421*rate)].astype(np.float64).copy()
x-=x.mean()
# Very short edge tapers; no oscillator or artificial reverb.
intro=round(.003*rate); tail=round(.048*rate)
x[:intro]*=np.linspace(0,1,intro)
x[-tail:]*=np.linspace(1,0,tail)
# Preserve the natural recorded waveform with a mild 8 ms look-ahead
# gain-envelope compressor. It lifts small following shards rather than
# clipping the strike. No oscillator, generated noise or artificial reverb.
threshold=.065
window=round(.008*rate)
envelope=np.sqrt(np.convolve(x*x,np.ones(window)/window,mode="same"))
gain=np.minimum(1.0,(threshold/np.maximum(envelope,1e-8))**(.72))
x*=gain
# A short peak limiter on the real waveform catches the remaining spikes.
x=np.tanh(x*2.7)
x*=.86/max(np.max(np.abs(x)),1e-8)
pcm=np.asarray(np.clip(x,-1,1)*32767,dtype="<i2")
with wave.open(str(out),"wb") as w:
    w.setparams((1,2,rate,len(pcm),"NONE","not compressed"))
    w.writeframes(pcm.tobytes())
print(f"{out.name}: {len(pcm)/rate:.3f}s mono {rate}Hz PCM16, peak {20*np.log10(np.max(np.abs(x))):.2f} dBFS, RMS {20*np.log10(np.sqrt(np.mean(x*x))):.2f} dBFS")