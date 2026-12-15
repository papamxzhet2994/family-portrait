"""Original procedural Foley. No samples or service dependency."""
import math as m
import random as r
import struct
import wave
from pathlib import Path
out=Path('Assets/_Game/Floors/ChildhoodI/MinorEnemies/Sound')
out.mkdir(parents=True,exist_ok=True)
sr=24000

def render(kind, cue, seed):
    rand=r.Random(seed)
    spec={
      'Spawn':(.30,[.013,.105,.17]), 'Move':(.16,[.006,.042,.087]),
      'Tell':(.29,[.008,.11,.182]), 'Attack':(.31,[.013,.044,.124]),
      'Hurt':(.23,[.011,.052]), 'Death':(.56,[.017,.087,.164,.23])
    }
    length, strikes=spec[cue]
    tone={'Mite':(560,1420,.31), 'Fly':(132,286,.36),
          'Dustling':(91,161,.14), 'WindUp':(342,955,.53)}[kind]
    data=[]; lag=0.; slower=0.
    for i in range(round(sr*length)):
        t=i/sr
        raw=rand.uniform(-1,1); lag+=.16*(raw-lag); slower+=.033*(raw-slower)
        bright=raw-lag; soft=lag-.35*slower
        sample=0.
        for j,k in enumerate(strikes):
            q=t-k
            if q<0: continue
            decay=m.exp(-q*(72 if kind=='Mite' else 44 if kind=='WindUp' else 27))
            body=m.exp(-q*(27 if cue!='Death' else 15))
            f,g,vol=tone
            if kind=='WindUp':
                motor=m.sin(2*m.pi*g*q)*.23+m.sin(2*m.pi*(f+60*j)*q)*.32
                sample+=(bright*.26*decay+motor*body)*(.86**j)
            elif kind=='Fly':
                flutter=.62+.37*m.sin(2*m.pi*(26*t+29*t*t))
                sample+=(m.sin(2*m.pi*(f*q+130*q*q))*.33+ m.sin(2*m.pi*g*q)*.12+soft*.48)*body*flutter
            elif kind=='Dustling':
                sample+=(soft*.91 + bright*.11*decay + .13*m.sin(2*m.pi*(f+20*j)*q))*body
            else:
                whisk=m.sin(2*m.pi*(g*q-780*q*q))
                sample+=(bright*.65*decay + .21*whisk*body + .14*m.sin(2*m.pi*f*q)*body)*(.81**j)
        if cue=='Tell' and kind=='WindUp':
            sample+=(.24*bright+.15*soft)*max(0,m.sin(2*m.pi*(12*t+30*t*t)))*min(1,t*22)
        ramp=min(1.,t/.010,(length-t)/.043)
        sample*=ramp
        data.append(sample)
    peak=max(abs(i) for i in data)
    limit={'Spawn':.33,'Move':.22,'Tell':.54,'Attack':.65,'Hurt':.47,'Death':.59}[cue]
    with wave.open(str(out/(kind+'-'+cue+'.wav')),'wb') as wav:
        wav.setparams((1,2,sr,0,'NONE','not compressed'))
        wav.writeframes(struct.pack('<'+'h'*len(data),*(int(s*32760*limit/peak) for s in data)))

for a,kind in enumerate(('Mite','Fly','Dustling','WindUp')):
    for b,cue in enumerate(('Spawn','Move','Tell','Attack','Hurt','Death')):
        render(kind,cue,11497+a*971+b*117)
