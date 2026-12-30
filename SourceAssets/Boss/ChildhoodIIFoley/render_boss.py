from pathlib import Path
import numpy as np,wave,json,hashlib,os
P=Path(os.environ['FP_BOSS_FOLEY_WORK'])
RATE=32000
RAW=Path(os.environ['FP_FOLEY_WORK'])/'source'
PROJECT=Path(os.environ['FP_PROJECT_ROOT'])
S={f.stem:np.load(f) for f in RAW.glob('*.npy')}
def pcm(f):
 with wave.open(str(f),'rb') as w:
  assert w.getsampwidth()==2 and w.getframerate()==RATE and w.getnchannels()==1,f
  return np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(np.float32)/32768
for f in (PROJECT/'SourceAssets/Enemies/ChildhoodI/Foley').glob('*.wav'):S[f.stem]=pcm(f)
for n in ('Knock on wood','Mirror and chips','Key turns in lock','Key seats','Chair on floor','Phone muted touch','Album leaf','Cotton sleeve'):
 S[n]=pcm(PROJECT/'Assets/_Game/Audio/Intro/Recorded Foley'/f'{n}.wav')
def L(n,s,d,v,g,h,l,t,i=.006,o=.028): return [n,s,d,v,g,h,l,t,i,o]
C={}
def cue(boss,name,d,layers,target):C[boss+'-'+name]=(d,layers,target)
def lifecycle(boss,entrance,phase,hurt,defeat):
 for name,d,l,target in [('Entrance',.79,entrance,-19.8),('Phase',.70,phase,-18.5),('Hurt',.135,hurt,-20.4),('Defeat',.91,defeat,-19.0)]:cue(boss,name,d,l,target)
def attack(boss,k,wind,strike):
 cue(boss,f'Tell-{k}',.43,wind,-20)
 cue(boss,f'Release-{k}',.38,strike,-17.9)
# Puppet original supplied 16 attack events stay untouched; these four only complete lifecycle.
lifecycle('PuppetMaster',
 [L('Chair on floor',.10,.60,.84,.72,70,4800,0,.03,.10),L('wood',.0,.48,.94,.55,105,5000,.08),L('Key turns in lock',.01,.22,.85,.39,210,6900,.38),L('Cotton sleeve',.50,.35,1.04,.28,160,5900,.34)],
 [L('Knock on wood',0,.12,1.05,.34,90,5000,0,.002,.025),L('twigs3',.055,.42,.90,.92,100,6500,0),L('wood',.20,.49,.82,.64,85,4700,.07),L('Key seats',.13,.19,1.06,.40,210,6500,.26),L('twigs4',.16,.19,1.08,.41,150,6300,.48)],
 [L('Knock on wood',0,.12,1.0,.8,105,5100,0,.002,.023),L('twigs4',.20,.10,1.1,.42,210,6800,.026)],
 [L('smash',.08,.63,.88,.77,75,5200,0),L('wood',.23,.56,.91,.44,90,5600,.16),L('twigs2',.025,.27,1.02,.52,180,6700,.28),L('cotton',7.29,.34,.82,.35,190,5100,.46,.015,.07)])
cue('PuppetMaster','Breakup',1.2,[L('Knock on wood',0,.15,.93,.45,85,5000,0,.002,.035),L('twigs1',.025,.28,.96,.53,150,6900,0),L('wood',.28,.39,.85,.53,70,4200,.12),L('ceramic',3.57,.26,1.08,.95,220,7300,.73),L('clockwork1',1.38,.36,1.02,.24,270,6400,.76)],-20)
# Other Me: human-like breathing, soft cloth, brittle mirror. No ring tone or tonal chirps.
lifecycle('OtherMe',
 [L('wolf',23.68,.74,1.01,.76,125,4700,0,.045,.10),L('Cotton sleeve',.32,.55,.88,.46,160,5800,.06,.02,.08),L('Mirror and chips',.02,.29,1.01,.32,360,7600,.45,.012,.08)],
 [L('Mirror and chips',.0,.58,.94,.91,180,7700,0,.004,.08),L('wetcloth',29.12,.42,1.02,.39,100,5100,.05,.024,.08),L('wolf',5.51,.35,.98,.46,110,4200,.23)],
 [L('glass',.001,.13,1.12,.71,330,8200,0,.002,.018),L('fruit',.014,.1,1.0,.35,105,3800,.009)],
 [L('Mirror and chips',.0,.59,.79,.78,170,7000,0,.004,.09),L('wolf',18.02,.58,.86,.54,90,4200,.05,.012,.12),L('cotton',18.28,.35,.87,.29,180,5600,.48)])
attack('OtherMe',0,
 [L('wolf',14.00,.40,1.12,.77,115,4800,0,.035,.075),L('Cotton sleeve',.53,.28,1.09,.39,170,6000,.075,.016,.06)],
 [L('bulldog',59.75,.39,1.05,.72,105,5000,0,.01,.065),L('glass',.002,.19,.96,.48,350,7700,.025)])
attack('OtherMe',1,
 [L('scratch',1.59,.36,1.01,.73,260,6500,0,.015,.062),L('Album leaf',.095,.27,.87,.48,220,6500,.06)],
 [L('Mirror and chips',.018,.33,1.04,.82,260,8200,0,.004,.057),L('plate',.025,.17,.89,.34,220,6600,.054)])
attack('OtherMe',2,
 [L('cotton',.55,.39,.94,.67,220,6200,0,.035,.06),L('scratch',2.45,.29,1.14,.42,400,7000,.09)],
 [L('glass',.01,.20,1.08,.82,200,7400,0,.004,.03),L('wolf',29.51,.30,1.15,.42,220,5800,.026),L('Mirror and chips',.31,.18,.96,.2,410,8200,.145)])
attack('OtherMe',3,
 [L('Cotton sleeve',.44,.37,.87,.68,150,5800,0,.025,.06),L('wolf',17.91,.37,.91,.56,120,4200,.025,.02,.065)],
 [L('towel',.01,.27,1.03,.86,75,4900,0),L('smash',.06,.27,1.06,.62,95,4600,.04),L('cotton',7.3,.20,1.1,.28,190,5700,.075)])
attack('OtherMe',4,
 [L('scratch',.44,.37,.95,.6,350,7200,0,.025,.065),L('wolf',23.84,.32,1.02,.48,130,4600,0,.01,.08),L('Album leaf',.11,.22,1.04,.31,280,6900,.16)],
 [L('glass',.005,.20,.88,.74,230,7900,0),L('Mirror and chips',.29,.27,1.15,.58,210,7200,.07),L('bulldog',54.35,.20,1.14,.31,180,4700,.13)])
attack('OtherMe',5,
 [L('wolf',5.51,.34,1.02,.74,130,4500,0,.015,.06),L('scratch',3.33,.27,.92,.35,320,6500,.08,.008,.05)],
 [L('Mirror and chips',.4,.15,.93,.8,250,8100,0,.003,.035),L('glass',.004,.21,.9,.42,230,6400,.074),L('Cotton sleeve',.64,.18,1.09,.27,190,5900,.11)])
cue('OtherMe','Breakup',1.0,[L('Mirror and chips',.008,.55,.91,.9,180,7600,0,.003,.07),L('glass',.02,.21,.88,.48,270,7300,.43),L('plate',.055,.33,.79,.28,230,6400,.54),L('ceramic',4.86,.24,1.05,.24,300,7200,.66)],-20)
# Uninvited: weight, joints, dragged cloth, grouped steps, physical chain/keys.
lifecycle('Uninvited',
 [L('Chair on floor',.065,.66,.80,.62,55,4100,0,.03,.09),L('towel',.01,.30,.80,.72,55,3500,.08),L('Knock on wood',0,.15,.79,.45,65,4200,.32),L('towel',.04,.31,.86,.40,55,3700,.48)],
 [L('wetcloth',20.60,.53,.85,.58,85,4800,0),L('smash',.09,.48,.81,.74,55,4500,.09),L('Key seats',.12,.24,.89,.34,160,6200,.36)],
 [L('towel',.008,.13,.98,.88,55,4100,0,.002,.025),L('fruit',.02,.115,1.06,.40,70,3900,.008)],
 [L('smash',.09,.67,.76,.80,55,4200,0),L('towel',.01,.38,.80,.50,55,3500,.16),L('wetcloth',22.16,.50,.87,.40,75,4300,.27,.025,.08),L('Chair on floor',.35,.37,.92,.25,65,4000,.45)])
attack('Uninvited',0,
 [L('Chair on floor',.14,.33,.88,.76,55,4300,0,.016,.05),L('wetcloth',29.1,.34,.91,.44,110,4800,.055)],
 [L('towel',.009,.28,.78,1,55,3600,0),L('smash',.04,.28,.91,.68,60,4200,.025)])
attack('Uninvited',1,
 [L('Cotton sleeve',.38,.39,.89,.92,90,5500,0,.025,.07),L('wetcloth',4.4,.31,1.06,.54,95,4900,.05)],
 [L('wetcloth',20.62,.31,1.09,.77,105,4800,0),L('fruit',.008,.20,.87,.72,55,3800,.018),L('Cotton sleeve',.66,.25,.98,.34,150,5700,.065)])
attack('Uninvited',2,
 [L('Chair on floor',.38,.30,.91,.81,70,4700,0,.015,.06),L('Knock on wood',.002,.15,.84,.48,55,3700,.16)],
 [L('Phone muted touch',.002,.13,.88,.89,70,4800,0),L('Knock on wood',0,.15,1.0,.72,100,5300,.09),L('towel',.03,.19,.95,.42,55,4000,.14)])
attack('Uninvited',3,
 [L('wetcloth',22.35,.35,.94,.91,85,4500,0,.018,.065),L('cotton',7.37,.28,.89,.38,120,4900,.035)],
 [L('creature',.01,.26,.88,.83,90,4300,0),L('wetcloth',4.38,.27,1.10,.54,100,4700,.045),L('towel',.055,.19,1.07,.42,70,4200,.09)])
attack('Uninvited',4,
 [L('Cotton sleeve',.54,.37,1.03,.82,115,6000,0,.025,.06),L('Chair on floor',.085,.30,1.07,.48,85,4800,.025)],
 [L('fruit',.00,.21,.85,.82,55,4500,0,.002,.04),L('towel',.012,.27,.91,.77,70,4300,.003),L('wood',.18,.24,.96,.35,140,5400,.03)])
# Every knock is synced to original .73+n*.67; release is per knock, no pre-rendered 3-beat loop.
attack('Uninvited',5,
 [L('wood',.12,.38,.80,.83,70,4400,0,.015,.065),L('Key seats',.15,.23,1.0,.29,210,6500,.09)],
 [L('Knock on wood',.0,.16,.72,1.0,45,4300,0,.002,.04),L('smash',.02,.24,.90,.57,50,3900,.009),L('towel',.02,.22,.77,.32,45,3400,.027)])
attack('Uninvited',6,
 [L('Key turns in lock',.0,.245,.83,.72,130,6700,0,.006,.035),L('ratchet',2.53,.32,.94,.54,145,6300,.053),L('Key seats',.12,.26,.91,.44,180,7100,.14)],
 [L('Key seats',.01,.36,1.05,.82,145,7200,0),L('ratchet',4.35,.29,1.16,.48,170,6600,.035),L('Chair on floor',.13,.26,1.02,.28,90,4500,.07)])
cue('Uninvited','Breakup',1.2,[L('wetcloth',20.64,.38,.9,.45,85,4650,0),L('towel',.008,.26,.86,.75,55,3900,.08),L('Key seats',.12,.24,.82,.24,170,6400,.35),L('Phone muted touch',.0,.14,.77,.92,75,4700,.69,.002,.035),L('Knock on wood',.006,.115,.85,.39,90,4200,1.0,.002,.025)],-20.2)
assert len(C)==41,(len(C),C.keys())
# Reuse tested DSP functions from main foe preview, never generate oscillator waves.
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
def render_boss(d,layers,db_target):
 a=np.zeros(round(d*RATE),dtype=np.float64)
 for lay in layers:
  b,j=layer(lay,d);a[j:j+len(b)]+=b
 a=band(a,42,9700)
 a[:96]*=np.linspace(0,1,96);a[-768:]*=np.linspace(1,0,768)
 a*=10**(db_target/20)/(rms(a)+1e-12)
 if np.max(abs(a))>.79:
  a=np.tanh(a*1.12)/1.12
  a*=min(10**(db_target/20)/(rms(a)+1e-12),.82/max(abs(a)))
 return a
rep={};samples={}
for name,(duration,layers,target) in C.items():
 f=P/'wav'/f'{name}.wav'
 a=write(f,render_boss(duration,layers,target))
 assert len(a)==round(duration*RATE) and np.max(abs(a))<.86
 onset=int(np.flatnonzero(abs(a)>np.max(abs(a))*.025)[0])/RATE
 rep[f.name]={'duration':duration,'frames':len(a),'rms_dbfs':round(db(rms(a)),2),'peak_dbfs':round(db(np.max(abs(a))),2),'onset_sec':round(onset,4),'sha256':hashlib.sha256(f.read_bytes()).hexdigest(),'layers':layers}
 samples[name]=a
 print(name,rep[f.name]['rms_dbfs'],rep[f.name]['peak_dbfs'],rep[f.name]['onset_sec'])
# Full playback of every proposed attack pair, separated by air. No music, no voice, no extra sounds.
def preview(boss,attacks):
 seq=[]
 def add(name,gap=.20):
  seq.extend((samples[boss+'-'+name],np.zeros(round(gap*RATE))))
 add('Entrance',.38)
 for k in attacks:add(f'Tell-{k}',.12);add(f'Release-{k}',.38)
 for s in ('Phase','Hurt','Defeat','Breakup'):add(s,.33)
 write(P/f'{boss}_Foley_Preview.wav',np.concatenate(seq))
preview('PuppetMaster',[])
preview('OtherMe',range(6))
preview('Uninvited',range(7))
(P/'edits.json').write_text(json.dumps(rep,indent=2),encoding='utf-8')
(P/'README.txt').write_text('New original non-musical Foley cues designed from authorized local CC0 source recordings. No oscillator/sine chirps, no music, no new downloads. Existing 16 original approved PuppetFoley attack sounds remain untouched. Puppet Master preview entrance, phase, hurt, defeat, physical breakup. Other Me and Uninvited preview entrance; every tell/release pair in attack index order; phase/hurt/defeat/final physical breakup. Physical breakup timing Puppet impact .73, Uninvited prop .69 and rebound 1.0, Mirror chips spread .4-.9. Existing runtime timing untouched. Credits: FP_ChildhoodI_Enemy_SFX_48.zip SourceAssets/FPEnemySFX/sources.json (already approved), SourceAssets/Enemies/ChildhoodI/Foley/README.md (ChemiCatz, derjuli), SourceAssets/Audio/README.md (Recorded Foley of Vrymaa, LazyLids, KieranKeegan, UberBosser, Beussa, DustyWind, khenshom). PCM16 mono 32kHz exactly original durations. No actual Unity run. Preview pending user approval.',encoding='utf-8')