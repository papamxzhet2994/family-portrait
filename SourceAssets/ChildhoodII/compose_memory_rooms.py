"""Deterministic room-local memory composition pass. No mesh/lighting/gameplay edits.
This initial migration copies existing nested renderer override IDs (never guessed IDs),
keeps prefab instances intact, and creates contrasting PBR material variants.
The Unity author recipes are synchronized in the committed Editor files.
"""
from pathlib import Path
import re, math, hashlib
ROOT=Path(__file__).resolve().parents[2]/'Assets/_Game/Floors/ChildhoodII'
SHELL='b56616193e5bca019d9223f05419a1d5'
# Each pair keeps the complete original PBR maps. Tints are linear shader colors,
# not changes to shared textures: warm domestic material against cool memory shadows.
PALETTES={
 'double-bedroom':(('Amber memory parquet','Materials/Watermarked parquet',(.98,.73,.49)),('Faded blue nursery paper','Materials/Torn silver wallpaper',(.66,.83,.97))),
 'television-tide':(('Nicotine radio linoleum','RoomSurfaces/Cracked linoleum',(.90,.72,.48)),('Petrol radio paper','Materials/Torn silver wallpaper',(.61,.79,.86))),
 'missing-water':(('Deep petrol mosaic','RoomSurfaces/Soap stained mosaic',(.65,.89,.92)),('Ivory bath enamel tile','RoomSurfaces/Discoloured bath tile',(.97,.91,.77))),
 'overgrown-frames':(('Walnut gallery parquet','Materials/Watermarked parquet',(.78,.59,.44)),('Tobacco gallery plaster','RoomSurfaces/Wet hallway plaster',(.88,.71,.55))),
 'unwound-toyroom':(('Amber memory parquet','Materials/Watermarked parquet',(.98,.73,.49)),('Dusty rose toy paper','Materials/Torn silver wallpaper',(.93,.73,.79))),
 'turning-table':(('Warm living parquet','Materials/Watermarked parquet',(.95,.70,.49)),('Olive living paper','Materials/Torn silver wallpaper',(.75,.91,.68))),
 'drawing-wall':(('Drawing desk linoleum','RoomSurfaces/Cracked linoleum',(.99,.83,.59)),('Olive living paper','Materials/Torn silver wallpaper',(.75,.91,.68))),
}
# name, previous x, x,y,z,yaw, optional isotropic scale. Only non-solid decoration.
PLACEMENTS={
 'double-bedroom':[('Heavy rug with turned edge',2.01,-4.5,0,1.38,4,1.85),('Soft toy loop',-3.15,-4.8,1.028,2.25,-15,1.05),('Ribbon crate',-3.82,-5.6,0,-1.9,-10,None),('Letter remnants',3.38,4.2,0,-2.1,43,None)],
 'television-tide':[('Signal bundle',4.35,4.35,0,2.01,75,None),('Torn insulation',3.9,4.65,0,-.55,-24,None),('Water path',-3.04,-4.45,0,-2.08,70,None)],
 'missing-water':[('Water path',-3.24,-4.45,0,1.45,90,None),('Drain plate',-.8,-4.45,.015,.85,17,None),('Folded floorcloth',3.08,4.9,0,2.25,4,None)],
 'overgrown-frames':[('Splintered triple frame',-3.31,-2.7,0,4.68,-6,1.10),('Swollen photograph frame',4.85,4.85,0,5.05,0,1.08),('Letter remnants',-2.8,-3.45,0,-1.6,-53,None)],
 'unwound-toyroom':[('Railway ramp segments',-3.2,-2.95,0,3.75,18,None),('Soft toy loop',2.99,3.05,0,1.20,-25,1.15),('Ribbon crate',-3.83,-4.9,0,-4.35,-16,None)],
 'turning-table':[('Heavy rug with turned edge',2.48,4.15,0,2.60,-12,1.70),('Folded floorcloth',-3.14,-4.3,0,1,-29,None),('Loose cabinet fronts',-3.65,-4.45,0,4.65,0,None)],
 'drawing-wall':[('Pinboard of erasures',-3.75,-5.3,.95,5.05,0,1.48),('Pinboard of erasures',3.35,-2.78,1.10,5.05,0,1.30),('Stack of school notebooks',2.79,4.45,.015,-1.95,15,None),('Folded floorcloth',3.23,4.75,0,-2.65,16,None)],
}
def guid(p):return re.search(r'^guid: (\w+)',p.with_suffix(p.suffix+'.meta').read_text(),re.M)[1]
def variant(name,original,tint):
 p=ROOT/(original+'.mat');target=ROOT/'RoomSurfaces'/(name+'.mat');t=p.read_text();t=re.sub(r'^  m_Name: .+', '  m_Name: '+name,t,flags=re.M,count=1)
 value='{r: %.4g, g: %.4g, b: %.4g, a: 1}'%tint
 t,n=re.subn(r'(- _(BaseColor|Color): )\{[^}]+\}',lambda m:m[1]+value,t);assert n>=1
 target.write_text('\n'.join(line.rstrip() for line in t.splitlines())+'\n');g=hashlib.sha256(('FamilyPortrait.ChildhoodII.MemoryPalette:'+name).encode()).hexdigest()[:32]
 target.with_suffix('.mat.meta').write_text(re.sub(r'^guid: \w+', 'guid: '+g,p.with_suffix('.mat.meta').read_text(),flags=re.M))
 return g

def shell_mods(text):
 p=re.compile(r'^--- !u!1001 &\d+\n.*?m_SourcePrefab: \{fileID: 100100000, guid: '+SHELL+r', type: 3\}',re.M|re.S)
 # Avoid regex crossing another instance: split per prefab instance document first.
 for m in re.finditer(r'^--- !u!1001 &\d+\n.*?(?=^--- !u!|\Z)',text,re.M|re.S):
  if f'guid: {SHELL}, type: 3}}' in m[0] and f'm_SourcePrefab: {{fileID: 100100000, guid: {SHELL}, type: 3}}' in m[0]:return m
 raise ValueError('Missing shell')
def room(name):return ROOT/'Rooms'/('ch2-'+name+'.prefab')
# Existing TV floor and gallery wall overrides prove all variant-local renderer IDs.
# Use these same serialized override targets for any other instance of Cold apartment shell.
mod_pattern=r'    - target: \{fileID: (-?\d+), guid: '+SHELL+r', type: 3\}\n      propertyPath: (\S+)\n      value: ?\n      objectReference: \{fileID: 2100000, guid: (\w+), type: 2\}\n'
floor_src=guid(ROOT/'RoomSurfaces/Cracked linoleum.mat');wall_src=guid(ROOT/'RoomSurfaces/Wet hallway plaster.mat')
def targets(name,g):return [(id,path) for id,path,gg in re.findall(mod_pattern,shell_mods(room(name).read_text())[0]) if g==gg]
floors=targets('television-tide',floor_src);walls=targets('overgrown-frames',wall_src);assert len(floors)==48 and len(walls)==18,(len(floors),len(walls))
assert set(floors).isdisjoint(walls)
meta={guid(x):x.stem for x in ROOT.rglob('*.prefab')}
for rid,palette in PALETTES.items():
 p=room(rid);s=p.read_text();sm=shell_mods(s);block=sm[0];new={};pal=tuple(variant(*x) for x in palette)
 for keys,g in zip((floors,walls),pal):
  for id,path in keys:new[(id,path)]=g
 def replace(m):
  key=(m[1],m[2]);ng=new.pop(key,None)
  return m[0] if ng is None else m[0].replace('guid: '+m[3]+', type: 2','guid: '+ng+', type: 2')
 block=re.sub(mod_pattern,replace,block)
 additions=''.join(f'    - target: {{fileID: {id}, guid: {SHELL}, type: 3}}\n      propertyPath: {path}\n      value:\n      objectReference: {{fileID: 2100000, guid: {g}, type: 2}}\n' for (id,path),g in new.items())
 block=block.replace('    m_RemovedComponents: []',additions+'    m_RemovedComponents: []',1)
 s=s[:sm.start()]+block+s[sm.end():]
 parts=re.split(r'(?=^--- !u!1001 &)',s,flags=re.M);count=0
 for i,b in enumerate(parts[1:],1):
  sec=b.split('\n--- !u!')[0];d=dict(re.findall(r'propertyPath: (\S+)\n\s+value: (.*)',sec));g=re.search(r'm_SourcePrefab: .*guid: (\w+)',sec)[1];name=d.get('m_Name',meta.get(g));
  if 'm_LocalPosition.x' not in d:continue
  rows=[r for r in PLACEMENTS[rid] if r[0]==name and abs(float(d['m_LocalPosition.x'])-r[1])<.001]
  if not rows:continue
  assert len(rows)==1 and 'm_AddedComponents: []' in sec,(rid,name)
  _,_,x,y,z,yaw,scale=rows[0];updates=dict(zip(['m_LocalPosition.x','m_LocalPosition.y','m_LocalPosition.z'],[x,y,z]));updates.update({'m_LocalRotation.x':0,'m_LocalRotation.y':math.sin(math.radians(yaw)/2),'m_LocalRotation.z':0,'m_LocalRotation.w':math.cos(math.radians(yaw)/2)})
  if 'm_LocalEulerAnglesHint.y' in d:updates['m_LocalEulerAnglesHint.y']=yaw
  if scale is not None:updates.update({'m_LocalScale.'+axis:scale for axis in 'xyz'})
  for k,v in updates.items():
   sec,n=re.subn(r'(propertyPath: '+re.escape(k)+r'\n\s+value: )[^\n]*',lambda m:m[1]+format(v,'.9g'),sec,count=1);assert n==1,(rid,name,k)
  parts[i]=sec+b[len(b.split('\n--- !u!')[0]):];count+=1
 assert count==len(PLACEMENTS[rid]),(rid,count,len(PLACEMENTS[rid]))
 p.write_text(''.join(parts))
 print(rid,count,'decor placements; 66 shell material slots',pal)
