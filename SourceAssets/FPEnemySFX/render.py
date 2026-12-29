"""Original game sound designs made from newly sourced recorded CC0 audio. No synth or music.
Run download.py once then python render.py. Source cuts retained in edit log.
"""
from pathlib import Path
import json, hashlib, wave, collections, math, zipfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter,sosfilt,resample_poly
from scipy.ndimage import uniform_filter1d
R=32000; ROOT=Path(__file__).parent
sources=json.loads((ROOT/'sources.json').read_text()); edits={}; used=collections.defaultdict(list); cache={}
# source, relative onset time, fraction of cue, gain, speed, highpass, lowpass.
def l(src, at=0, frac=1, gain=1, speed=1, hp=80, lp=7800):return src,at,frac,gain,speed,hp,lp
# All slots match the committed original duration. Strike prototypes supplied separately.
scores={
'Whisper':{
'Spawn':(.37,-24,[l('bulldog',0,.95,1,.95,190,4300),l('wetcloth',.11,.85,.25,1.15,190,3300)]),
'Movement':(.20,-29,[l('cotton',0,.88,1,1.04,180,5200),l('scratch',.11,.85,.20,.85,270,4000)]),
'MovementAlternate':(.23,-29,[l('wetcloth',0,.98,1,1.03,170,3800)]),
'Tell':(.61,-17,[l('wolf',0,.92,1,1.07,130,5700),l('cotton',.02,.86,.16,.9,260,4000)]),
'Hurt':(.24,-19,[l('snarl',0,.98,1,1.20,180,6200)]),
'HurtAlternate':(.26,-19,[l('bulldog',0,.96,1,1.26,170,5300),l('wetcloth',.06,.90,.2,1.15,150,4700)]),
'Death':(.48,-19,[l('wolf',0,.75,.70,.85,110,4300),l('towel',.35,.65,1,.94,90,4800)])},
'Watcher':{
'Spawn':(.34,-24,[l('ratchet',0,.70,.85,1.19,270,7400),l('creature',.18,.78,.70,1.08,170,4900)]),
'Movement':(.18,-29,[l('plate',0,.85,.47,1.2,420,7200),l('fruit',.02,.94,.77,1.22,160,5100)]),
'Tell':(.73,-19,[l('ratchet',0,.78,.8,.93,240,6100),l('creature',.10,.88,1,.9,150,5600)]),
'Hurt':(.23,-19,[l('fruit',0,.96,.85,1.02,120,6800),l('glass',0,.65,.46,.88,340,7000)]),
'Death':(.48,-18,[l('ceramic',0,.48,.9,.93,130,6900),l('creature',.22,.78,1,.88,95,5400)])},
'Toy':{
'Spawn':(.39,-24,[l('wood',0,.95,1,1.12,75,5900),l('ratchet',.30,.65,.5,.95,200,6000)]),
'Movement':(.25,-28,[l('wood',0,.76,1,1.22,90,5300),l('ratchet',.20,.76,.35,1.22,210,6300)]),
'MovementAlternate':(.25,-28,[l('smash',0,.65,.87,1.3,100,4600),l('wood',.36,.62,.65,1.34,105,5700)]),
'Tell':(.84,-18,[l('ratchet',0,.83,1,.88,140,6700),l('wood',.20,.78,.58,.86,75,5000)]),
'Hurt':(.29,-19,[l('smash',0,.94,1,1.18,100,6800)]),
'Death':(.54,-16,[l('smash',0,.90,1,.86,65,7100),l('ratchet',.29,.70,.48,1.05,190,6300)])},
'Crawler':{
'Spawn':(.34,-24,[l('claws',0,.97,1,.75,130,6300)]),
'Movement':(.20,-28,[l('scratch',0,.98,1,1.2,200,7400)]),
'MovementAlternate':(.21,-28,[l('claws',0,.96,1,1.1,150,7200)]),
'Tell':(.46,-17,[l('claws',0,.47,1,.88,170,6600),l('scratch',.48,.49,.95,.91,230,7300)]),
'Hurt':(.22,-20,[l('scratch',0,.92,1,.88,180,6100),l('snarl',.05,.95,.3,1.35,170,5200)]),
'Death':(.48,-18,[l('claws',0,.91,.7,.76,115,6300),l('towel',.37,.60,1,1.14,100,5400)])},
'Mockery':{
'Spawn':(.38,-23,[l('ceramic',0,.82,1,1.21,280,7600),l('wolf',.03,.87,.27,1.24,170,5200)]),
'Movement':(.19,-30,[l('plate',0,.95,1,1.28,400,7000),l('cotton',.1,.8,.25,1.12,200,4300)]),
'Tell':(.81,-18,[l('roar',0,.92,1,.87,150,6200),l('plate',.08,.40,.48,.87,220,6400)]),
'Hurt':(.22,-19,[l('ceramic',0,.97,1,1.18,190,7500)]),
'Death':(.51,-17,[l('glass',0,.55,.72,.92,150,7400),l('ceramic',.10,.85,1,.80,120,6900),l('snarl',.32,.66,.30,.8,150,4700)])},
'Tantrum':{
'Spawn':(.40,-23,[l('towel',0,.9,1,.82,60,4900),l('bulldog',.12,.84,.35,.87,100,3500)]),
'Movement':(.25,-28,[l('towel',0,.96,1,1.02,55,3700)]),
'Tell':(.60,-18,[l('snarl',0,.90,1,.82,115,5200),l('towel',.13,.37,.45,.96,55,3800),l('towel',.62,.35,.7,1.05,65,4200)]),
'Hurt':(.24,-19,[l('fruit',0,.82,.8,.83,80,5400),l('bulldog',.05,.94,.62,1.14,110,5500)]),
'Death':(.51,-18,[l('towel',0,.92,1,.78,50,4300),l('wetcloth',.22,.74,.56,.83,100,4200)]),
'Frenzy':(.72,-17,[l('roar',0,.9,.75,.94,100,5700),l('towel',0,.29,1,1.06,50,4200),l('wood',.27,.28,.8,.95,65,4200),l('towel',.59,.40,1.2,.9,50,4700)])},
'NoSignal':{
'ChannelTurn':(1.125,-21,[l('ratchet',0,.81,.76,.80,160,7200),l('crton',.65,.32,1,1.04,80,6900)]),
'StaticCharge':(.655,-23,[l('static',0,.98,.85,.93,160,7200),l('crton',.32,.65,.65,.90,80,6900)]),
'CableStrike':(.390,-18,[l('wetcloth',0,.70,.95,1.36,180,7000),l('wood',.23,.75,1,1.20,80,5400)]),
'PowerDown':(1.300,-22,[l('crtoff',0,.98,1,1,70,7100),l('brokentv',.12,.81,.5,.94,130,6100)]),
'FP_NoSignalRaster':(.890,-22,[l('hiss',0,.96,1,1.11,210,8000),l('static',.13,.81,.48,.87,400,6900)])},
'BigMouth':{'Knell':(1.360,-16,[l('roar',0,.88,.85,.70,70,4200),l('smash',.14,.76,1,.73,55,5200),l('fruit',.08,.65,.62,.81,70,4200),l('towel',.59,.40,.4,.82,50,3800)])}}

def grain(spec,dur):
 src,at,frac,gain,speed,hp,lp=spec
 if src not in cache:
  if 'error' in sources[src]:raise RuntimeError(f'{src}: {sources[src]}')
  rate,x=wavfile.read(ROOT/'wav'/f'{src}.wav');assert rate==R
  cache[src]=x.astype(np.float64)/32768
 x=cache[src]; n=round(dur*frac*R); start=round(dur*at*R); n=min(n,round(dur*R)-start)
 if n<=0:raise ValueError(spec)
 y=sosfilt(butter(2,[hp,lp],btype='bandpass',fs=R,output='sos'),x)
 # Find a strong natural onset/foreground window matching slot; reduce repeated source cuts.
 want=min(len(y),max(64,int(n*speed))); hop=max(64,min(640,want//12)); scores=[]
 p2=np.r_[0,np.cumsum(y*y)]
 for q in range(0,max(1,len(y)-want+1),hop):
  rms=np.sqrt((p2[min(len(y),q+want)]-p2[q])/want)
  onset=np.sqrt((p2[min(len(y),q+max(64,want//5))]-p2[q])/max(64,want//5))
  overlap=max([max(0,min(q+want,e)-max(q,b))/max(want,1) for b,e in used[src]]+[0])
  scores.append((rms*(.14+.86*min(2,onset/max(rms,1e-8)))*(1-.70*overlap),q))
 q=max(scores)[1]; seg=y[q:q+want].copy(); used[src].append((q,q+want))
 # Physical pitch variation by speed only; no oscillators.
 new=np.interp(np.arange(n)*speed,np.arange(len(seg)),seg,left=0,right=0)
 # onset transient can naturally arrive shortly after cut; fast fades protect clicks.
 a=min(96,n//8); b=min(round(.025*R),n//4); new[:a]*=np.linspace(0,1,a);new[-b:]*=np.linspace(1,0,b)
 rms=np.sqrt(np.mean(new*new)); new=new/max(rms,1e-7)*gain
 return start,new,dict(source=src,source_start=q/R,source_end=(q+want)/R,speed=speed,gain=gain,highpass=hp,lowpass=lp,at=start/R)

def render(name,slot,dur,target,specs):
 n=round(dur*R); mix=np.zeros(n); ops=[]
 for spec in specs:
  at,g,info=grain(spec,dur);mix[at:at+len(g)]+=g;ops.append(info)
 mix/=max(np.sqrt(np.mean(mix*mix)),1e-9);mix*=10**(target/20);mix=np.tanh(mix*1.07)/1.07;mix*=min(1,.87/max(abs(mix)))
 mix[:96]*=np.linspace(0,1,96);mix[-160:]*=np.linspace(1,0,160)
 pcm=np.rint(mix*32767).astype(np.int16); assert len(pcm)==n and pcm[0]==pcm[-1]==0
 filename=(slot if name=='NoSignal' else 'BigMouthKnell' if name=='BigMouth' else f'{name}-{slot}')+'.wav'
 out=ROOT/'out'/filename;wavfile.write(out,R,pcm)
 rms=20*math.log10(np.sqrt(np.mean(mix*mix))); peak=20*math.log10(max(abs(mix))); onset=np.flatnonzero(abs(mix)>.03*max(abs(mix)))[0]/R
 edits[filename]=dict(duration=dur,rms_dbfs=round(rms,2),peak_dbfs=round(peak,2),onset=onset,sha256=hashlib.sha256(out.read_bytes()).hexdigest(),layers=ops)
 print(filename,round(rms,1),round(peak,1),round(onset*1000),flush=True);return pcm

preview=[]
for enemy,score in scores.items():
 group=[]
 for slot,(dur,target,specs) in score.items():
  try:
   pcm=render(enemy,slot,dur,target,specs);group.extend([pcm,np.zeros(round(.34*R),np.int16)])
  except RuntimeError as err: print('SKIP',enemy,slot,err)
 if group:
  preview.extend(group);preview.append(np.zeros(round(.95*R),np.int16))
  wavfile.write(ROOT/f'{enemy}-preview.wav',R,np.concatenate(group))
if preview: wavfile.write(ROOT/'preview.wav',R,np.concatenate(preview))
(ROOT/'edits.json').write_text(json.dumps(edits,indent=2))
print('RENDERED',len(edits))
