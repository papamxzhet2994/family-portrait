"""Cut, pitch and layer the original recording offline using Blender's numpy."""
from pathlib import Path
import numpy as np
import wave,sys
src=Path(__file__).resolve().parent
dst=src.parents[2]/'Assets/_Game/Floors/ChildhoodII/Resources/PuppetFoley'
dst.mkdir(parents=True,exist_ok=True)
with wave.open(sys.argv[1],'rb') as file:
    hz=file.getframerate()
    raw=np.frombuffer(file.readframes(file.getnframes()),dtype='<i2').reshape(-1,file.getnchannels()).mean(axis=1)
rate=32000
def take(a,b):
    v=raw[round(a*hz):round(b*hz)].copy()
    v-=v.mean()
    # Suppress subsonic noise and give every cut quiet endpoints.
    v-=np.convolve(v,np.ones(1101)/1101,mode='same')
    v[:90]*=np.linspace(0,1,90);v[-1100:]*=np.linspace(1,0,1100)
    return v/max(abs(v))
def write(file,v):
    with wave.open(str(file),'wb') as w:
        w.setparams((1,2,rate,len(v),'NONE','not compressed'))
        w.writeframes((v*32767).astype('<i2').tobytes())
def mix(*layers):
    waveforms=[]
    for clip,speed,delay,gain in layers:
        data=clip if speed>0 else clip[::-1]
        pitched=np.interp(np.arange(0,len(data)-1,abs(speed)*hz/rate),np.arange(len(data)),data)
        waveforms.append(np.pad(pitched*gain,(round(delay*rate),0)))
    sound=np.zeros(max(map(len,waveforms)))
    for layer in waveforms:sound[:len(layer)]+=layer
    return sound
winding=take(.014,.91);pawl=take(.67,1.22)
creak=take(1.945,2.627);squeal=take(2.51,3.126)
clip=take(3.66,4.08);shear=take(5.53,6.20);scuff=take(5.53,5.855)
rush=take(7.31,7.828);air=take(7.516,8.37)
knock=take(8.97,9.23);joint=take(9.32,9.83)
smash=take(10.764,11.86);bass=take(12.58,13.96)
bank={}
def cue(name,*layers):
    v=mix(*layers)
    gain=min(.168/(np.sqrt(np.mean(v*v))+.00001),2.1/np.max(abs(v)))
    v=.86*np.tanh(v*gain)
    active=np.where(abs(v)>.009)[0]
    v=v[max(0,active[0]-400):active[-1]+1600]
    v[:72]*=np.linspace(0,1,72);v[-800:]*=np.linspace(1,0,800)
    bank[name]=v
    write(dst/(name+'.wav'),v)
cue('Wind',(winding,1.59,0,.81),(creak,1.21,.015,.52),(rush,1.22,.13,.31))
cue('Rake',(smash,1.53,0,.79),(clip,1.4,.001,.56),(clip,.91,.04,.5),(shear,1.18,.03,.44),(bass,1.36,0,.34))
cue('Tension',(creak,1.32,0,.8),(squeal,.91,.041,.59),(scuff,-.78,.083,.32))
cue('Slash',(rush,1.76,0,.98),(clip,1.06,.02,.8),(joint,1.33,.115,.39))
cue('Blades',(scuff,.73,0,.86),(pawl,1.38,.22,.52),(knock,.89,0,.48))
cue('Shear',(knock,.76,0,.98),(clip,1.25,0,.76),(joint,.81,.077,.59),(smash,1.87,.002,.45))
cue('Unfold',(joint,.82,0,.76),(creak,1.12,.033,.42),(knock,1.13,.201,.64),(joint,1.27,.28,.45))
cue('Swing',(rush,1.05,0,.87),(knock,1.35,.052,.38),(joint,1.38,.338,.71))
cue('Brace',(creak,1.34,0,.46),(pawl,1.13,.17,.86),(knock,.65,0,.37))
cue('Rush',(air,1.48,0,.82),(rush,1.09,0,.64),(bass,1.47,.16,.28))
cue('Catch',(clip,.91,0,.75),(smash,1.21,0,.76),(joint,.78,.08,.53))
cue('Chain',(winding,1.19,0,.6),(creak,.91,.054,.78),(squeal,.8,.125,.54))
cue('Weight',(bass,1.03,0,.9),(rush,.89,0,.54),(shear,.86,.021,.26))
cue('Lift',(rush,-.73,.014,.7),(squeal,.71,.006,.42),(winding,1.42,.09,.43))
cue('Crash',(bass,.89,0,.84),(smash,.83,.009,1.0),(joint,.81,.234,.39),(knock,.67,.47,.21))
cue('Pull',(pawl,1.28,0,.77),(rush,1.41,.006,.53),(knock,.85,.31,.52))
# A listening copy follows the order of the seven moves in the lab.
reel=[]
for name,at in [('Wind',0),('Rake',.68),('Tension',1.68),('Slash',2.35),('Slash',2.97),
    ('Blades',3.65),('Slash',4.31),('Shear',4.77),('Unfold',5.81),('Swing',6.6),('Swing',7.05),
    ('Brace',8),('Rush',8.5),('Catch',9.03),('Chain',10.06),('Rush',10.92),('Weight',11.44),
    ('Lift',13),('Crash',14.04),('Pull',14.87)]:
    reel.append((bank[name],rate/hz,at,1))
v=mix(*reel);write(src/'AttackSounds.wav',v*.91/max(abs(v)))
