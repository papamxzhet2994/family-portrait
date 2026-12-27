"""Mr Cuddles: non-musical CC0 Foley edit; no synth or borrowed music.
Input files are mono 32 kHz WAV conversions of verified Freesound CC0 clips.
See Sources.md for author and source URLs. Output is game-ready PCM16 mono.
"""
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter,sosfiltfilt
R=32000
NAMES=('rip','cloth','soft','drop','stomp')
src={k:wavfile.read(k+'.wav')[1].astype(float)/32768 for k in NAMES}
def cut(k,start,duration,speed=1.,lo=45.,hi=6500.,fadein=.009,fadeout=.045):
    n=round(duration*R); a=np.arange(n)*speed+start*R; x=np.interp(a,np.arange(len(src[k])),src[k],left=0,right=0)
    x=sosfiltfilt(butter(2,[lo,hi],fs=R,btype='bandpass',output='sos'),x)
    t=np.arange(n)/R; x*=np.minimum(1,t/fadein)*np.minimum(1,(duration-t-1/R).clip(0)/fadeout)
    return x/max(np.max(np.abs(x)),1e-8)
def mix(name,dur,peak,layers):
    x=np.zeros(round(dur*R))
    for delay,gain,params in layers:
        y=cut(*params);i=round(delay*R);n=min(len(y),len(x)-i); x[i:i+n]+=y[:n]*gain
    x=np.tanh(x*1.12);x*=peak/max(np.max(abs(x)),1e-8)
    x[:160]*=np.linspace(0,1,160);x[-960:]*=np.linspace(1,0,960)
    assert np.isfinite(x).all() and max(abs(x))<=.87 and abs(x[0])+abs(x[-1])<1e-8
    p=Path('output')/(name+'.wav');p.parent.mkdir(exist_ok=True);wavfile.write(p,R,np.rint(x*32767).astype('<i2'))
    print(name,len(x)/R,'peak dB',round(20*np.log10(max(abs(x))),1),'rms',round(20*np.log10(np.sqrt(np.mean(x*x))),1))
def main():
    mix('Windup',.36,.52,[(0,.8,('cloth',20.30,.36,.83,90,4100)),(.08,.26,('cloth',29.06,.25,.93,240,6000))])
    mix('StepLeft',.27,.61,[(0,.78,('stomp',.28,.25,.79,50,1800)),(.018,.28,('cloth',22.37,.23,.93,130,4800))])
    mix('StepRight',.28,.61,[(0,.82,('stomp',.61,.27,.87,50,1900)),(.014,.25,('cloth',23.24,.24,.89,130,4600))])
    mix('Grip',.49,.78,[(0,.82,('soft',.065,.36,.74,45,3300)),(.023,.54,('cloth',20.30,.40,.73,115,6000)),(.045,.15,('rip',.08,.22,1.12,320,4800))])
    mix('GripMiss',.37,.54,[(0,.87,('cloth',21.85,.35,1.13,110,5500)),(.035,.20,('soft',.067,.27,.91,90,3500))])
    mix('Landing',.78,.84,[(0,.90,('drop',.115,.70,.70,32,1750)),(.006,.68,('stomp',4.30,.43,.78,43,3600)),(.065,.30,('cloth',20.35,.58,.67,150,5600))])
    mix('Stomp',.48,.81,[(0,.88,('stomp',3.30,.43,.76,36,3300)),(.008,.44,('soft',.065,.37,.79,48,1750)),(.045,.16,('cloth',22.35,.36,.75,150,5700))])
    mix('OuterStomp',.64,.84,[(0,.85,('stomp',4.30,.56,.67,32,2300)),(.012,.62,('drop',.125,.56,.78,32,1500)),(.07,.20,('cloth',23.22,.44,.74,140,6000))])
    mix('RipLeft',.46,.75,[(0,.86,('rip',.05,.43,.80,120,6700)),(.028,.31,('cloth',20.35,.36,.97,140,4300))])
    mix('RipRight',.44,.75,[(0,.91,('rip',.06,.41,.94,110,7200)),(.013,.32,('cloth',22.30,.36,.82,150,5300))])
    mix('Collapse',.92,.78,[(0,.38,('cloth',21.8,.65,.56,120,4300)),(.18,.84,('drop',.11,.69,.65,35,2100)),(.20,.31,('soft',.06,.56,.58,48,1500))])
if __name__=='__main__':main()
