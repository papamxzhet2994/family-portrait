"""Original procedural appliance Foley. PCM mono at 32 kHz, no recordings or copyrighted music."""
import wave
from pathlib import Path
import numpy as np
from scipy import signal
OUT=Path('Assets/_Game/Audio/Boss/NoSignal')
sr=32000
rng=np.random.default_rng(59136)
def track(name,duration,peak,build):
    t=np.arange(int(duration*sr))/sr
    sos=signal.butter(2,[195,2100],btype='bandpass',fs=sr,output='sos')
    noise=signal.sosfilt(sos,rng.normal(0,1,len(t)))
    value=np.asarray(build(t,noise))
    edge=np.clip(t/.016,0,1)*np.clip((duration-t)/.070,0,1)
    value *= edge
    value *= peak/max(.001,np.max(np.abs(value)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(sr)
        f.writeframes((value*32766).astype('<i2').tobytes())
def tone(t,hz,sweep=0):
    return np.sin(2*np.pi*(hz*t+sweep*t*t/2))
def tail(t,length):
    return np.exp(-length*t)
def tune(t,n):
    value=.28*tone(t,216,-77)+.12*tone(t,392,-185)+.38*n
    return value*(.54+.46*np.sin(np.pi*t/1.125)**2)*tail(t,1.42)
def buzz(t,n):
    return (.24*tone(t,96,60)+.14*tone(t,213,16)+.38*n)*np.sin(np.pi*t/.655)**1.4
def broadcast(t,n):
    return (.22*tone(t,274,-118)+.19*tone(t,369,-193)+.41*n)*tail(t,3.8)*(.74+.26*tone(t,11))
def cable(t,n):
    flick=.55*n + .31*tone(t,105,-220)+.14*tone(t,1080,-900)
    return flick*tail(t,7.3)
def off(t,n):
    return (.39*tone(t,198,-115)+.15*tone(t,349,-193)+.16*n)*tail(t,3.1)
for n,d,p,f in [('ChannelTurn',1.125,.39,tune),('StaticCharge',.655,.36,buzz),
    ('Broadcast',.65,.43,broadcast),('CableStrike',.39,.53,cable),('PowerDown',1.30,.40,off)]:
    track(n,d,p,f)
