from pathlib import Path
import numpy as np, wave, json, hashlib, os
P=Path(os.environ['FP_FOLEY_WORK'])
RATE=32000
RAW=P/'source'
REF=Path(os.environ['FP_PROJECT_ROOT'])/'SourceAssets/Enemies/ChildhoodI/Foley'
S={f.stem:np.load(f) for f in RAW.glob('*.npy')}
for f in REF.glob('*.wav'):
 with wave.open(str(f),'rb') as w:
  assert w.getsampwidth()==2 and w.getframerate()==RATE and w.getnchannels()==1
  S[f.stem]=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(np.float32)/32768
# Source, start, duration in source seconds, playback rate, relative level,
# low/high rolloff, onset in output, fade-in/out.
def L(n,s,d,v,g,h,l,t,i=.006,o=.028): return [n,s,d,v,g,h,l,t,i,o]
# Acoustic motion: warn is tension or breath, strike is actual contact, death is material failure.
# Every cue is distinct edit of real authorized recorded material, not oscillators.
C={
'Puppet':[
 (.36,[L('wood',.035,.33,.98,.85,120,5200,0,.026,.07),L('cotton',18.10,.28,1.08,.40,230,6700,.025,.02,.055),L('twigs2',.035,.14,1.12,.34,230,6100,.21)]),
 (.32,[L('twigs3',.055,.25,1.1,.95,115,6000,0),L('scratch',1.53,.20,1.18,.37,350,7200,.015),L('wood',.40,.26,1.08,.43,125,4800,.062)]),
 (.54,[L('wood',.085,.46,.88,.62,95,4900,0),L('twigs4',.02,.37,.99,.84,145,6800,.105),L('cotton',7.29,.21,.9,.28,230,5700,.26),L('twigs1',.015,.15,.93,.35,200,6000,.36)])],
'Hollow':[
 (.51,[L('wolf',13.74,.56,1.13,1,125,4200,0,.036,.10),L('cotton',3.24,.39,.90,.25,260,6300,.045,.04,.10)]),
 (.42,[L('bulldog',46.55,.47,1.16,.83,110,5100,0,.012,.075),L('creature',.02,.23,.95,.46,100,4300,.04),L('plate',.015,.12,1.05,.20,350,6200,.067)]),
 (.68,[L('wolf',29.43,.57,.91,.85,95,4000,0,.016,.13),L('wetcloth',22.16,.45,.90,.42,135,4700,.08,.03,.10),L('ceramic',3.52,.23,1.05,.30,240,6500,.29)])],
'Twins':[
 (.42,[L('cotton',14.3,.24,.98,.53,160,5900,0,.015,.04),L('twigs1',.02,.15,.94,.85,140,5000,.048),L('twigs2',.095,.20,.98,.67,190,6500,.21)]),
 (.43,[L('smash',.005,.19,1.17,.77,90,4800,0),L('fruit',.065,.16,1.06,.31,105,4100,.016),L('twigs4',.105,.195,.97,.76,160,6800,.143),L('scratch',.44,.15,1.12,.28,290,6500,.20)]),
 (.63,[L('towel',.018,.22,.93,.65,80,4400,0),L('twigs2',.04,.23,.90,.53,180,5500,.09),L('wood',.30,.42,.90,.63,95,5300,.14),L('ceramic',2.73,.27,1.04,.35,330,6800,.31)])],
'Grudge':[
 (.57,[L('snarl',31.66,.58,1.03,.95,65,3300,0,.035,.085),L('wood',.125,.39,.79,.53,70,4100,.03,.018,.065),L('claws',.59,.41,.88,.28,190,5300,.11)]),
 (.49,[L('smash',.12,.44,.92,.78,55,4100,0),L('towel',.012,.27,.87,.86,50,3600,.022),L('claws',2.75,.26,.88,.31,130,4700,.145)]),
 (.73,[L('smash',.275,.45,.76,.80,55,4000,.02),L('snarl',35.32,.56,.94,.62,65,3250,0,.009,.15),L('towel',.018,.30,.80,.52,55,3300,.32)])],
'Reflection':[
 (.47,[L('scratch',2.40,.34,.92,.77,300,7400,0,.027,.075),L('plate',.11,.24,.92,.32,530,6200,.064,.035,.07),L('cotton',.55,.33,1.02,.44,240,6100,.07,.02,.07)]),
 (.33,[L('glass',.001,.23,.92,.93,210,8400,0,.002,.025),L('scratch',3.38,.22,1.09,.45,330,6500,.014),L('plate',.006,.095,1.15,.22,320,7200,.073)]),
 (.57,[L('ceramic',6.20,.40,1.09,.72,250,7600,.06,.003,.055),L('glass',.003,.20,.79,.55,210,6700,0),L('plate',.1,.35,.92,.43,400,5800,.12,.02,.10)])],
'BrokenDoll':[
 (.48,[L('clockwork1',.42,.39,.94,.76,150,6100,0,.009,.05),L('ratchet',3.15,.31,1.01,.60,170,6900,.115,.008,.04),L('cotton',1.65,.23,.97,.26,240,5700,.15)]),
 (.38,[L('ratchet2',.17,.21,1.13,.73,150,6200,0,.003,.025),L('ceramic',4.77,.25,1.08,.90,170,6900,.026),L('twigs3',.26,.14,1.02,.38,145,5900,.13)]),
 (.67,[L('clockwork1',1.4,.51,.88,.55,135,5700,0),L('ceramic',1.53,.48,.88,1,120,7400,.025,.003,.08),L('ratchet1',.59,.31,.89,.45,170,5700,.29),L('plate',.12,.24,.83,.26,315,6500,.34)])]
}
def db(x):return float(20*np.log10(abs(x)+1e-12))
def rms(a):return float(np.sqrt(np.mean(a*a)))
def band(x,hi,lo):
 # Smooth zero-phase roll-off; no new tone generation.
 n=len(x);pad=min(2048,n-1)
 y=np.pad(x,(pad,pad),mode='reflect')
 f=np.fft.rfftfreq(len(y),1/RATE)
 gain=(1-np.exp(-(f/max(hi,1))**2))*np.exp(-.5*(f/max(lo,1))**6)
 return np.fft.irfft(np.fft.rfft(y)*gain,n=len(y))[pad:pad+n]
def layer(x,duration):
 n,s,d,v,g,hi,lo,t,fi,fo=x
 raw=S[n];start=int(round(s*RATE));end=min(len(raw),start+int(round(d*RATE)))
 assert end-start>100,(n,s,d,len(raw)/RATE)
 raw=raw[start:end]
 a=np.interp(np.arange(0,len(raw)-1,v),np.arange(len(raw)),raw)
 a=band(a,hi,lo)
 # normalize layers by RMS but cap gain on extremely sparse source.
 a*=min(.15/(rms(a)+1e-10),.75/(max(abs(a))+1e-10))
 a*=g
 a=a[:max(0,int(round((duration-t)*RATE)))]
 if not len(a):raise RuntimeError(x)
 for secs,reverse in [(fi,False),(fo,True)]:
  m=min(len(a),max(2,round(secs*RATE)))
  win=np.linspace(0,1,m)**1.35
  if reverse:a[-m:]*=win[::-1]
  else:a[:m]*=win
 return a,int(round(t*RATE))
def render(duration,layers,event):
 a=np.zeros(round(duration*RATE),dtype=np.float64)
 for lay in layers:
  b,j=layer(lay,duration);a[j:j+len(b)]+=b
 a=band(a,45,9700)
 f=round(.003*RATE);a[:f]*=np.linspace(0,1,f)
 f=round(.024*RATE);a[-f:]*=np.linspace(1,0,f)
 target={'Warn':-21.0,'Attack':-17.8,'Death':-19.8}[event]
 # Gentle recorded-transient peak control only, no added waves or looping.
 a*=10**(target/20)/(rms(a)+1e-12)
 if np.max(abs(a))>.80:
  a=np.tanh(a*1.10)/1.10
  a*=min(10**(target/20)/(rms(a)+1e-12),.82/max(abs(a)))
 return a
def write(p,a):
 p.parent.mkdir(parents=True,exist_ok=True)
 i=np.round(np.clip(a,-.999,.999)*32767).astype('<i2')
 with wave.open(str(p),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(i.tobytes())
 # re-read actual PCM output
 with wave.open(str(p),'rb') as w:
  assert w.getnchannels()==1 and w.getsampwidth()==2 and w.getframerate()==RATE
  b=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
 return b
report={}
prev=[]
for enemy,specs in C.items():
 for event,(duration,layers) in zip(('Warn','Attack','Death'),specs):
  p=P/'wav'/f'{enemy}-{event}.wav'
  a=write(p,render(duration,layers,event))
  assert len(a)==round(duration*RATE)
  assert np.max(abs(a))<.86
  onset=int(np.flatnonzero(abs(a)>np.max(abs(a))*.025)[0])/RATE
  report[p.name]={'duration':duration,'frames':len(a),'rms_dbfs':round(db(rms(a)),2),'peak_dbfs':round(db(np.max(abs(a))),2),'onset_sec':round(onset,4),'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'layers':layers}
  print(p.name,report[p.name]['rms_dbfs'],report[p.name]['peak_dbfs'],report[p.name]['onset_sec'])
  prev.append(a);prev.append(np.zeros(round(.24*RATE)))
 # longer space between creatures
 prev.append(np.zeros(round(.55*RATE)))
for index,idx in enumerate((slice(0,21),slice(21,42)),1):
 a=np.concatenate(prev[idx]);write(P/f'ChildhoodII_Enemy_Foley_Preview_{index}.wav',a)
print('preview sizes',[(f.name,round(f.stat().st_size/64000,3)) for f in P.glob('*Preview*.wav')])
(P/'edits.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
(P/'README.txt').write_text('Original non-musical enemy Foley designs from authorized local CC0 recordings in existing approved package FP_ChildhoodI_Enemy_SFX_48.zip and SourceAssets/Enemies/ChildhoodI/Foley. Previous source attribution is sources.json and README.md. Sequence 1: Puppet, Hollow, Twins. Sequence 2: Grudge, Reflection, BrokenDoll. Each creature: warn, attack, death. 0.24 s intra-cue gap; 0.79 s inter-enemy gap. No external download, no oscillators, no music. Source edits and actual PCM readback: edits.json. Blender decoded local MP3 inputs to NumPy; render.py uses only source recordings, filtering, resampling, gain, envelopes and layered timing. No Unity or project changes. Preview only pending approval.',encoding='utf-8')