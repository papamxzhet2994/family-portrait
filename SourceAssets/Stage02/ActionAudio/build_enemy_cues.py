#!/usr/bin/env python3
"""Re-edit the project's temporary Stage02 Foley for the six creature voices."""

import array
import hashlib
import math
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
AUDIO = ROOT/'Assets/_Game/Audio/Stage02'
DEST = AUDIO/'Creatures'
RATE = 32000

ROLES = {
    'Whisper': {
        'Spawn': (.42, ('WhisperTell', 0, .73, .13, 1, 150, 2100)),
        'Movement': (.24, ('Step2', 0, 1.15, 0, .7, 150, 3800), ('WhisperTell', .025, 1.48, .16, .3, 300, 6100)),
        'MovementAlternate': (.23, ('Step3', 0, 1.17, 0, .8, 145, 4200)),
        'Hurt': (.28, ('Hit', 0, .92, 0, .69, 150, 3400), ('WhisperTell', .02, 1.22, .14, .45, 260, 4400)),
        'HurtAlternate': (.27, ('WhisperAttack', 0, 1.14, 0, .54, 220, 4200), ('Hit', .023, .99, 0, .58, 135, 2500)),
        'Death': (.49, ('EnemyDeath', 0, .85, 0, .76, 80, 3200), ('WhisperTell', .07, .78, .12, .43, 290, 4200)),
    },
    'Watcher': {
        'Spawn': (.45, ('WatcherTell', .03, .86, .08, .74, 240, 4500), ('Step4', 0, 1.07, 0, .24, 380, 4200)),
        'Movement': (.21, ('Step1', 0, 1.50, .018, .78, 340, 3800), ('WatcherTell', .02, 1.9, .16, .37, 420, 4000)),
        'Hurt': (.26, ('WatcherTell', .012, 1.24, .12, .72, 360, 5400), ('Hit', 0, 1.29, 0, .64, 190, 3100)),
        'Death': (.48, ('WatcherAttack', 0, .77, 0, .69, 260, 3400), ('EnemyDeath', .089, .98, 0, .62, 200, 3200)),
    },
    'Toy': {
        'Spawn': (.38, ('ToyTell', 0, 1.15, .12, .70, 260, 4700), ('Break', .09, 1.58, .08, .58, 340, 6600)),
        'Movement': (.23, ('ToyTell', 0, 1.36, .12, .68, 490, 5800), ('Break', .032, 2.0, 0, .76, 300, 5100)),
        'MovementAlternate': (.25, ('Break', 0, 1.58, .035, .82, 420, 6500), ('ToyTell', .077, 1.6, .15, .35, 430, 4800)),
        'Hurt': (.24, ('ToyAttack', 0, 1.45, .05, .69, 370, 5700), ('Hit', .015, 1.05, 0, .54, 250, 3200)),
        'Death': (.52, ('Break', 0, .83, 0, .86, 100, 5500), ('ToyTell', .11, .83, .069, .62, 290, 5600)),
    },
    'Crawler': {
        'Spawn': (.37, ('Step2', 0, .78, .019, .84, 150, 4400), ('WhisperTell', .06, 1.30, .143, .46, 300, 5400)),
        'Movement': (.22, ('Step3', 0, 1.56, .01, .87, 190, 6100), ('Step1', .063, 1.70, .022, .36, 280, 4750)),
        'MovementAlternate': (.19, ('Step1', 0, 1.32, .03, .76, 220, 4900), ('Step4', .061, 1.82, .01, .48, 260, 5400)),
        'Tell': (.49, ('WhisperTell', .019, 1.13, .08, .68, 240, 5500), ('Step4', 0, .72, .019, .48, 220, 4600)),
        'Strike': (.23, ('WhisperAttack', 0, 1.40, 0, .73, 220, 5200), ('Hit', .028, 1.52, 0, .51, 160, 3200)),
        'Hurt': (.22, ('Hit', 0, 1.29, 0, .63, 180, 4000), ('WhisperAttack', .018, 1.55, .045, .43, 380, 5200)),
        'Death': (.47, ('EnemyDeath', .02, 1.19, 0, .82, 150, 3900), ('Step2', .083, .67, .012, .64, 125, 3600)),
    },
    'Mockery': {
        'Spawn': (.49, ('WhisperTell', 0, .63, .028, .65, 150, 1900), ('EnemyDeath', .05, .78, .14, .29, 200, 2600)),
        'Movement': (.27, ('Step4', 0, .71, .032, .8, 125, 2600), ('WhisperTell', .033, 1.24, .11, .23, 220, 4300)),
        'Tell': (.73, ('WhisperTell', 0, .73, .031, 1, 160, 2500), ('WhisperTell', .173, .91, .062, .79, 160, 3000),
                 ('WhisperTell', .361, 1.06, .171, .67, 175, 3500), ('EnemyDeath', .48, .82, .11, .29, 150, 1900)),
        'Strike': (.46, ('WhisperAttack', 0, .72, 0, .88, 140, 4700), ('WatcherAttack', .095, .85, .01, .61, 190, 3900)),
        'Hurt': (.32, ('Hit', 0, .71, 0, .67, 150, 2500), ('WhisperTell', .046, .82, .16, .55, 190, 3200)),
        'Death': (.53, ('EnemyDeath', 0, .72, 0, .95, 110, 2800), ('WhisperTell', .12, .59, .071, .51, 145, 1600)),
    },
    'Tantrum': {
        'Spawn': (.43, ('WhisperTell', .019, 1.40, .044, .64, 260, 3900), ('Step3', 0, .81, 0, .58, 130, 3800)),
        'Movement': (.20, ('Step3', 0, 1.26, 0, .88, 180, 3800), ('ToyTell', .048, 1.07, .19, .22, 380, 4600)),
        'Tell': (.51, ('WhisperTell', .015, 1.14, .04, .84, 170, 3900), ('ToyTell', 0, .93, .12, .33, 325, 5500)),
        'Strike': (.34, ('WhisperAttack', 0, 1.14, 0, .66, 160, 4100), ('Hit', .039, .95, 0, .65, 120, 3300)),
        'Hurt': (.28, ('Hit', 0, 1.12, 0, .81, 170, 3300), ('ToyTell', .036, 1.31, .12, .47, 270, 4600)),
        'Death': (.54, ('EnemyDeath', 0, .82, 0, .83, 145, 3600), ('WhisperAttack', .125, .58, .028, .52, 150, 3900)),
        'Frenzy': (.77, ('WhisperTell', 0, 1.38, .08, .84, 260, 4150),
                   ('WhisperAttack', .19, 1.13, 0, .74, 170, 3700), ('WhisperAttack', .24, .81, .02, .44, 140, 3800),
                   ('ToyAttack', .47, .77, 0, .59, 100, 4400)),
    },
}


def samples(name):
    with wave.open(str(AUDIO/(name+'.wav'))) as source:
        rate = source.getframerate()
        channels = source.getnchannels()
        values = array.array('h', source.readframes(source.getnframes()))
    return rate, [sum(values[i:i+channels])/(32768*channels) for i in range(0,len(values),channels)]


def layer(name, speed, offset, low, high, length):
    rate, source = samples(name)
    position = offset*rate
    increment = speed*rate/RATE
    slow = fast = 0
    low_alpha = 1-math.exp(-math.tau*low/RATE)
    high_alpha = 1-math.exp(-math.tau*high/RATE)
    result = []
    for i in range(length):
        index = int(position)
        if index+1 >= len(source):
            break
        x = source[index]+(source[index+1]-source[index])*(position-index)
        slow += low_alpha*(x-slow)
        fast += high_alpha*(x-fast)
        result.append((fast-slow)*min(1,i/193))
        position += increment
    return result


def normalize(values, peak):
    factor = peak/max(max(map(abs, values), default=0),.0001)
    return [value*factor for value in values]


def write(name, specs):
    duration, *layers = specs
    mixed = [0]*round(RATE*duration)
    for source, delay, speed, offset, gain, low, high in layers:
        start = round(delay*RATE)
        values = normalize(layer(source,speed,offset,low,high,len(mixed)-start),gain)
        for i,value in enumerate(values):
            edge = min(1,(len(values)-i-1)/575)
            mixed[start+i] += value*edge
    pcm = array.array('h', (round(value*32767) for value in normalize(mixed,.34)))
    target = DEST/(name+'.wav')
    with wave.open(str(target),'wb') as output:
        output.setparams((1,2,RATE,0,'NONE','not compressed'))
        output.writeframes(pcm.tobytes())
    guid = hashlib.md5(target.relative_to(ROOT).as_posix().encode()).hexdigest()
    template = (AUDIO/'ToyTell.wav.meta').read_text().splitlines()
    template[1] = 'guid: '+guid
    template = [line if 'userData:' not in line else '  userData: Temporary edits of original Stage02 Foley'
                for line in template]
    target.with_suffix('.wav.meta').write_text('\n'.join(template)+'\n')


if __name__ == '__main__':
    DEST.mkdir(exist_ok=True)
    for role, cues in ROLES.items():
        for cue, sources in cues.items():
            write(f'{role} {cue}',sources)
