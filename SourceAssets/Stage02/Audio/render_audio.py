#!/usr/bin/env python3
"""Synthesize original temporary FAMILY PORTRAIT game audio. No external recordings."""
from pathlib import Path
import math
import sys
import wave

import numpy as np
from scipy import signal

RATE = 32000
ROOT = Path(__file__).resolve().parents[3]
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "Assets/_Game/Audio/Stage02"
OUT.mkdir(parents=True, exist_ok=True)
TAU = 2*np.pi

def time(seconds):
    return np.arange(round(seconds*RATE)) / RATE


def filt(x, low, high):
    return signal.sosfilt(signal.butter(2, (low, high), btype='bandpass', fs=RATE, output='sos'), x)


def norm(x):
    return x / max(np.std(x), 1e-8)


def amp(t, attack, decay):
    return (1-np.exp(-t/attack))*np.exp(-t/decay)


def pulse(t, f0, f1, sweep):
    return np.sin(TAU*(f1*t+(f0-f1)*sweep*(1-np.exp(-t/sweep))))


def tail(x, seconds=.015):
    n = min(len(x), round(RATE*seconds))
    gain=np.linspace(1.,0.,n)
    x[-n:] *= gain[:,None] if x.ndim > 1 else gain
    return x


def prepare(x, peak):
    return np.asarray(np.round(np.clip(x*(peak / max(np.max(np.abs(x)), 1.e-8)), -1, 1)*32767), dtype='<i2')


def write(name, x, peak=.55, loop=False):
    if not loop:
        x = tail(x)
    data = prepare(x, peak)
    with wave.open(str(OUT / (name+'.wav')), 'wb') as f:
        f.setnchannels(1 if data.ndim == 1 else data.shape[1])
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(data.tobytes())


def metallic(x, rng, mix, base=.017):
    out = x.copy()
    for j in range(1,5):
        d = round(RATE*(j*base+rng.uniform(-.002,.002)))
        out[d:] += x[:-d] * mix*(-.51)**(j-1)
    return out


def voice(seed, overloaded=False):
    rng = np.random.default_rng(seed)
    t = time(.218 if overloaded else .184)
    # A glottal source with a fast fall in pitch, irregular shimmer and moving formants.
    start=146.+rng.uniform(-13,15); end=82.+rng.uniform(-10,14)
    animated_pitch=end+(start-end)*np.exp(-t/.055)+7*np.sin(TAU*24*t)
    phase=np.cumsum(animated_pitch)/RATE
    buzz=sum(np.sin(TAU*phase*j+(.46 if j%2 else 1.1))*j**(-1.3) for j in range(1,23))
    rasp=rng.normal(size=len(t))
    source=buzz+.22*norm(filt(rasp,280,6200))
    form=(.55*norm(filt(source,420+rng.uniform(-45,40),680))+
          .32*norm(filt(source,920,1460+rng.uniform(-50,110)))+
          .15*norm(filt(source,1680,2590)))
    low=.17*pulse(t,99,51,.028)
    envelope=amp(t,.008,.040)*(1+.13*np.sin(TAU*34*t))
    x=np.tanh((form*.75+low)*envelope*(2.45 if overloaded else 1.4))
    if overloaded:
        x=np.tanh(x*1.72+.21*norm(filt(rasp,650,2200))*amp(t,.003,.035))
    return filt(metallic(x,rng,.34 if overloaded else .22),110,3550)


def foley(name, seed, duration, bands, tones, strike=.004, decay=.14):
    rng=np.random.default_rng(seed)
    t=time(duration); x=np.zeros(len(t))
    for k, (low,high,strength,fall,delay) in enumerate(bands):
        shifted=np.maximum(0,t-delay)
        x += strength*norm(filt(rng.normal(size=len(t)),low,high))*amp(shifted,strike,fall)
    for f0,f1,strength,fall,delay in tones:
        shifted=np.maximum(0,t-delay)
        x += strength*pulse(shifted,f0,f1,.06)*amp(shifted,strike,fall)
    write(name,metallic(np.tanh(x),rng,.15), .46 if name.startswith('Step') else .61)


def effects():
    for k in range(4):
        write(f"Scream{k+1}",voice(91+k),.61)
    for k in range(3):
        write(f"Overload{k+1}",voice(119+k,True),.66)
    for k in range(4):
        foley(f"Step{k+1}",410+k,.19,[(310,1200,.19,.031,0),(1700,4200,.10,.045,.018)],[(104+6*k,58,.32,.053,0),(250,119,.14,.037,.039)])
    foley("DoorClose",50,.47,[(220,1150,.38,.085,.12),(900,4400,.17,.054,.21)],[(159,63,.54,.10,.13),(287,190,.23,.049,.21),(83,32,.26,.099,.12)])
    foley("DoorOpen",82,.53,[(420,1900,.24,.086,.02),(1050,3900,.14,.042,.28)],[(389,151,.21,.17,.021),(270,202,.13,.050,.27)],.013)
    foley("Hit",218,.23,[(280,1750,.37,.056,.005),(1800,3900,.17,.020,.013)],[(190,56,.41,.054,.002)])
    foley("WhisperTell",274,.35,[(710,2990,.30,.13,.02),(305,850,.20,.11,.015)],[(380,537,.15,.082,.11),(534,214,.14,.061,.17)],.039)
    foley("WhisperAttack",277,.22,[(670,3600,.29,.068,.012)],[(249,82,.31,.057,.0),(304,118,.19,.04,.021)])
    foley("WatcherTell",275,.46,[(770,1800,.13,.10,.028)],[(286,439,.22,.11,.01),(510,731,.23,.13,.109),(694,886,.24,.095,.165)], .027)
    foley("WatcherAttack",278,.26,[(670,2900,.28,.052,.009)],[(730,166,.32,.051,.0),(1200,266,.15,.046,.023)])
    foley("ToyTell",276,.36,[(730,3900,.29,.042,.035),(880,5200,.24,.037,.17),(340,1100,.22,.08,.17)],[(420,128,.25,.079,.087)], .009)
    foley("ToyAttack",279,.27,[(240,1750,.35,.08,.033),(1600,4780,.18,.029,.045)],[(188,55,.46,.085,.027),(355,153,.17,.063,.049)])
    foley("Pickup",301,.59,[(410,2400,.11,.082,.015)],[(392,390,.20,.12,.02),(586,584,.19,.138,.07),(831,830,.22,.146,.149)],.012)
    foley("Death",304,.91,[(220,1300,.23,.15,.065),(510,2340,.18,.12,.03)],[(224,49,.46,.24,.015),(122,32,.27,.273,.096),(78,32,.19,.132,.38)],.034)
    foley("EnemyDeath",306,.54,[(290,1400,.30,.10,.035),(980,3600,.12,.057,.145)],[(317,69,.38,.13,.015),(90,33,.23,.11,.19)],.014)
    foley("Break",308,.44,[(640,3200,.30,.09,.017),(1500,5100,.23,.049,.14),(1100,4100,.15,.035,.28)],[(267,126,.25,.078,.015),(473,290,.14,.10,.11)],.002)


def add(buf, t, x):
    start=round(t*RATE)%len(buf)
    available=min(len(x),len(buf)-start)
    buf[start:start+available]+=x[:available]
    if available < len(x):
        buf[:len(x)-available]+=x[available:]


def stereo(x, pan):
    return np.stack((x*np.sqrt(1-pan),x*np.sqrt(1+pan)),axis=1)


def guitar(note, seconds, seed, drive):
    f=440*2**((note-69)/12)
    t=time(seconds); rng=np.random.default_rng(seed)
    # Slightly detuned, plucked strings, saturate into a simple band-limited amp.
    partials=np.zeros_like(t)
    for detune,mix in [(1.0,1.0),(.996,.42)]:
        for i in range(1,12):
            partials += mix*np.sin(TAU*f*detune*t*i+rng.uniform(-.23,.23))*np.exp(-t*(1.9+.38*i))/i**1.25
    finger=.045*norm(filt(rng.normal(size=len(t)),2100,4500))*amp(t,.0009,.025)
    x=np.tanh((partials+finger)*drive)*(1-np.exp(-t/.004))
    return tail(filt(x,72,4100), .080)


def room_ambience(seconds):
    rng=np.random.default_rng(411)
    t=time(seconds)
    # Periodic harmonics and FFT-shaped noise; a continuous mains/room sound.
    freq=np.fft.rfftfreq(len(t),1/RATE)
    n=rng.normal(size=len(t)); band=1/np.sqrt(1+(freq/220)**3)
    band *= freq/(freq+50)
    hush=.14*norm(np.fft.irfft(np.fft.rfft(n)*band))
    hum=.21*np.sin(TAU*50*t)+.06*np.sin(TAU*100*t+.86)+.027*np.sin(TAU*150*t+.39)
    air=hush*(1+.29*np.sin(TAU*.2*t))
    return np.column_stack((air+hum,np.roll(air,127)+hum))


def loops():
    beat=.625; bars=8; seconds=beat*4*bars
    count=round(seconds*RATE); safe=np.zeros((count,2)); battle=np.zeros_like(safe)
    percussive=np.zeros_like(safe)
    rng=np.random.default_rng(404)
    roots=(40,40,43,38,40,40,46,38)
    for j,root in enumerate(roots):
        base=j*4*beat
        # Unresolved E-centred hook, ghost notes wander across the loop rather than playing a cover.
        for n,(tick,note,gain,pan) in enumerate([(0,root,.26,-.46),(1,root+12,.13,.27),
                     (1.75,root+19,.15,-.25),(2.5,root+(15 if j%2==0 else 17),.10,.50),(3.25,root+12,.09,.20)]):
            riff=guitar(note,(1.5 if n in (0,2) else .79),100+j*13+n,1.15)
            add(safe,base+tick*beat,stereo(riff*gain,pan))
            add(safe,base+tick*beat+.173,stereo(riff*gain*.22,-pan))
        for k,tick in enumerate((0,.5,1.5,2,2.75,3.5)):
            if (j+k)%11 == 3:
                continue
            low=guitar(root-12+((k==4)*7),.33,142+j*17+k,2.9)
            side=guitar(root+7,.31,143+j*19+k,2.3)
            add(battle,base+tick*beat,stereo(low*.16,-.16))
            add(battle,base+tick*beat+.006,stereo(side*.065,.54))
        for tick in (0,1.5,2,3.75) if j%2 else (0,1.75,2.5):
            t=time(.31); k=pulse(t,119,38,.037)*amp(t,.002,.078)
            add(percussive,base+tick*beat,stereo(tail(k*.25),0.))
        for tick in (1,3):
            t=time(.24); d=filt(rng.normal(size=len(t)),260,6500)
            k=pulse(t,235,94,.057)*amp(t,.001,.038)
            add(percussive,base+tick*beat,stereo(tail(.105*norm(d)*amp(t,.001,.066)+.07*k),.13))
        for k in range(8):
            t=time(.15); cym=norm(filt(rng.normal(size=len(t)),2500,7200))*amp(t,.001,.027)
            add(percussive,base+k*.5*beat,stereo(tail(cym*(.030 if k%2 else .038)),(-.33 if k%2 else .24)))
    # Long layers align at the sample level; individual events wrap to the start.
    write("Safe Guitar",safe,.61,True)
    write("Combat Strings",battle,.64,True)
    write("Combat Machinery",percussive,.70,True)
    write("Bedroom Air",room_ambience(10),.41,True)


if __name__ == '__main__':
    effects()
    loops()
