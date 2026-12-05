"""Build the dry opening shout and continuous throat resonance for a held attack."""
import argparse
import subprocess
from pathlib import Path

import numpy as np
from scipy.io import wavfile

from build_adam_voice import BAGGO_SHA, VOICE_SHA, VOICE, OUTPUT, RATE, band, cuts, decode, digest, normalize, shaped


def stretch(x, tempo, pitch):
    data = x.astype("<f4").tobytes()
    opts = f"rubberband=tempo={tempo}:pitch={pitch}:transients=smooth:formant=preserved:pitchq=quality"
    out = subprocess.check_output(
        ["ffmpeg", "-v", "error", "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-i", "-",
         "-af", opts, "-f", "f32le", "-"], input=data)
    return np.frombuffer(out, dtype="<f4").astype(float)


def n(t):
    return round(RATE*t)


def fit(a, size):
    return np.pad(a[:size], (0, max(0, size-len(a))))


def make_open(actor, air, hot):
    # Long, downward, mostly raspy first vowel. No second syllable, gulp,
    # pitch scoop or high breath transient before the voiced sound.
    vocal = stretch(cuts(actor, .173, .317), .52 if hot else .63, .78 if hot else .88)
    voice = normalize(band(vocal, 107 if hot else 135, 3530 if hot else 3880))
    breath = stretch(cuts(air, 13.384, 13.650), 1.12, .91)
    breath = normalize(band(breath, 210, 2420))
    span = n(.330 if hot else .294)
    voice = fit(shaped(voice, .018, .091 if hot else .072), span)
    breath = fit(shaped(breath, .027, .067), span)
    signal = np.tanh((1.02 if hot else .69)*voice + (.20 if hot else .15)*breath)
    return shaped(band(signal, 122, 4490), .009, .042)


def make_bed(actor, air, hot):
    # The source material is different from the first shout: resonant center
    # of the other vowel plus the nonverbal exhalation. No attack transients.
    vocal = stretch(cuts(actor, .636, .792), .154, .69 if hot else .81)
    vocal = normalize(band(vocal, 118, 2940 if hot else 2190))
    breath = stretch(cuts(air, 20.86, 21.02), .145, .87)
    breath = normalize(band(breath, 148, 2360))
    length = min(len(vocal), len(breath))
    y = np.tanh((.79 if hot else .49)*vocal[:length] + (.24 if hot else .18)*breath[:length])
    y = band(y, 108, 3260)
    # Level the sustained source so the blend doesn't acquire a second rhythmic
    # "uh", then splice internally around a single shared zero-time seam.
    env = np.sqrt(np.convolve(y*y, np.ones(n(.023))/n(.023), mode="same"))
    y /= np.maximum(env, .13)**.68
    left, right, w = n(.10), n(.10)+min(n(.49), length-n(.22)), n(.026)
    assert right-left >= n(.25), (length, right-left)
    f = .5-.5*np.cos(np.linspace(0, np.pi, 2*w))
    seam = y[right-w:right+w]*(1-f)+y[left-w:left+w]*f
    loop = y[left:right].copy()
    loop[-w:] = seam[:w]
    loop[:w] = seam[w:]
    return loop


def verify(name, y):
    seconds = len(y)/RATE
    peak = np.max(np.abs(y))
    assert .24 < seconds < .55 and .14 < peak < .44, name
    if "Resonance" in name:
        pair = np.concatenate((y[-1024:], y[:1024]))
        delta = np.abs(np.diff(pair))
        assert delta[1023] < max(.009, np.quantile(delta,.99)*1.3), (name,delta[1023])
        rms = np.sqrt(np.mean(y[:len(y)//1024*1024].reshape(-1,1024)**2,axis=1))
        assert 20*np.log10(max(rms)/min(rms)) < 9., (name,rms)
    else:
        assert y[0] == y[-1] == 0
    print(name, f"{seconds*1000:.0f} ms; {20*np.log10(peak):.1f} dBFS peak")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("breaths", type=Path)
    parser.add_argument("--out", type=Path, default=OUTPUT)
    args = parser.parse_args()
    assert digest(VOICE) == VOICE_SHA and digest(args.breaths) == BAGGO_SHA
    actor, air = decode(VOICE), decode(args.breaths)
    args.out.mkdir(parents=True, exist_ok=True)
    for hot in (False, True):
        for role, builder, gain in (
            ("Attack",make_open,-7.7 if hot else -9.0),
            ("Resonance",make_bed,-13.1 if hot else -15.0),
        ):
            name = ("Overdrive" if hot else "Scream") + " " + role
            y = builder(actor,air,hot)
            y *= 10**(gain/20)/max(abs(y))
            pcm = np.rint(y*32767).astype("<i2")
            verify(name, pcm.astype(float)/32768.)
            wavfile.write(args.out/(name+".wav"), RATE, pcm)


if __name__ == "__main__":
    main()
