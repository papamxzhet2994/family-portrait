from pathlib import Path
import math,random,wave,struct
root=Path("Assets/_Game/Floors/ChildhoodII/LocalSound")
root.mkdir(parents=True,exist_ok=True)
sr=24000
for name,length,seed in (("Tiled room drop",.74,11),("Dry clock tooth",.30,22),("CRT low crackle",.80,33),("Paper against rail",1.01,44)):
 rng=random.Random(seed); out=[]; old=0; peak=0
 for i in range(round(length*sr)):
  t=i/sr; raw=rng.uniform(-1,1);old=old*.90+raw*.10
  if seed==11:
   v=math.exp(-t*9)*(.60*math.sin(math.tau*(710*t-290*t*t))+.17*math.sin(math.tau*1281*t)) + .15*math.exp(-t*20)*old
  elif seed==22:
   v=math.exp(-t*31)*(.4*math.sin(math.tau*264*t)+.18*math.sin(math.tau*650*t)+old*.6)
  elif seed==33:
   envelope=math.sin(math.pi*t/length)**2
   v=envelope*(math.sin(math.tau*107*t)*.22 + math.sin(math.tau*158*t)*.12 + (raw-old)*.13*(.31+.69*math.sin(t*35)**2))
  else:
   v=(raw-old)*.28*(.3+.7*math.sin(13*t)**2)*math.sin(math.pi*t/length)**3
  v*=min(1,t/.014,max(0,(length-t)/.048))
  out.append(v);peak=max(peak,abs(v))
 with wave.open(str(root/(name+".wav")),"wb") as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr)
  w.writeframes(b"".join(struct.pack("<h",round(v/peak*19000)) for v in out))
print("4 original local cue clips")