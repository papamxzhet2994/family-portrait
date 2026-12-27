"""Blender before/after cutaway previews of real room-instance matrices and native mesh vertices.
Shell is illustrative 16x12 cutaway, using the same actual room floor/wall materials;
fixed light and camera isolate composition from rendering settings. Not Unity gameplay.
blender -b --python SourceAssets/ChildhoodII/render_memory_compositions.py -- /tmp/output 28e4575
"""
import bpy,pathlib,re,struct,sys,subprocess
from mathutils import Vector,Matrix,Quaternion
P=pathlib.Path(__file__).resolve().parents[2];R=P/'Assets/_Game/Floors/ChildhoodII';K=R/'InteriorKitRooms'
OUT=pathlib.Path(sys.argv[sys.argv.index('--')+1]);OUT.mkdir(exist_ok=True,parents=True);BASE=sys.argv[sys.argv.index('--')+2]
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def guid(p):return re.search(r'^guid: (\w+)',p.with_suffix(p.suffix+'.meta').read_text(),re.M)[1]
def objs(t):return {int(i):(int(c),b) for c,i,b in re.findall(r'--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=\n--- !u!|\Z)',t,re.S)}
def id_(b,key):return int(re.search(key+r': \{fileID: (-?\d+)',b)[1])
def vf(b,k):return [float(x) for x in re.findall(r'\w: ([^,}]+)',re.search(k+r': \{([^}]+)\}',b)[1])]
swap=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
def trs(p,s,q):
 m=Quaternion((q[3],q[0],q[1],q[2])).to_matrix().to_4x4()@Matrix.Diagonal((*s,1));m.translation=Vector(p);return m
paths={guid(p):p for p in list(R.rglob('*.mat'))+list(R.rglob('*.png'))+list(R.rglob('*.asset'))+list(R.rglob('*.prefab')) if p.with_suffix(p.suffix+'.meta').exists()};mc={};meshcache={}
def material(g):
 if g in mc:return mc[g]
 f=paths.get(g);m=bpy.data.materials.new(f.stem if f else 'Unavailable legacy material');m.use_nodes=True;nt=m.node_tree;pbs=nt.nodes.get('Principled BSDF');pbs.inputs['Roughness'].default_value=.82
 if f and f.suffix=='.mat':
  t=f.read_text();q=re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)',t);tint=tuple(map(float,q.groups())) if q else (1,1,1,1);pbs.inputs['Base Color'].default_value=tint
  tx=re.search(r'- _BaseMap:\n\s+m_Texture: \{fileID: \d+, guid: (\w+)',t)
  if tx and tx[1] in paths:
   nd=nt.nodes.new('ShaderNodeTexImage');nd.image=bpy.data.images.load(str(paths[tx[1]]),check_existing=True);mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=tint;nt.links.new(nd.outputs['Color'],mix.inputs[1]);nt.links.new(mix.outputs[0],pbs.inputs['Base Color'])
 else:pbs.inputs['Base Color'].default_value=(.24,.19,.16,1)
 mc[g]=m;return m

def geom(g,mats):
 key=(g,tuple(mats))
 if key in meshcache:return meshcache[key]
 text=paths[g].read_text();n=int(re.search(r'^    m_VertexCount: (\d+)',text,re.M)[1]);raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',text)[1]);stride=len(raw)//n;v=[struct.unpack_from('<8f',raw,i*stride) for i in range(n)]
 idx=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',text)[1]);q=list(struct.iter_unpack('<3H',idx));m=bpy.data.meshes.new(paths[g].stem);m.from_pydata([(x,z,y) for x,y,z,*_ in v],[],[(a,c,b) for a,b,c in q]);m.update();uv=m.uv_layers.new(name='Native exported UV')
 for li in m.loops:uv.data[li.index].uv=v[li.vertex_index][6:8]
 for p in m.polygons:p.use_smooth=True
 m.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v]);
 for mat in mats:m.materials.append(material(mat))
 # Native assets mostly have one material. Assign exact serialized submesh index ranges where present.
 for i,sub in enumerate(re.findall(r'firstByte: (\d+)\n\s+indexCount: (\d+)',text)):
  start,count=map(int,sub)
  for face in m.polygons[start//6:(start+count*2)//6]:face.material_index=min(i,len(mats)-1)
 meshcache[key]=m;return m

def assemble(room,old):
 c=bpy.data.collections.new(room+(' before' if old else ' after'));bpy.context.scene.collection.children.link(c)
 rp=R/'Rooms'/('ch2-'+room+'.prefab');text=subprocess.check_output(['git','show',BASE+':'+str(rp.relative_to(P))],cwd=P,text=True) if old else rp.read_text();total=0
 for _,(typ,b) in objs(text).items():
  if typ!=1001:continue
  ref=re.search(r'm_SourcePrefab: \{fileID: 100100000, guid: (\w+)',b)
  if not ref or ref[1] not in paths:continue
  path=paths[ref[1]]
  if path.parent.name not in ('InteriorKitRooms','Tableaux'):continue
  docs=objs(path.read_text());overrides={}
  for target,key,value,obj in re.findall(r'target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s*propertyPath: ([^\n]+)\n\s*value: ([^\n]*)\n\s*objectReference: (\{[^}]+\})',b):overrides[(int(target),key.strip("'"))]=(value,obj)
  tr={k:v for k,(typ,v) in docs.items() if typ==4 and 'm_LocalPosition' in v}
  def transformed(trid):
   t=tr[trid];p=vf(t,'m_LocalPosition');s=vf(t,'m_LocalScale');q=vf(t,'m_LocalRotation')
   for prop,arr,fields in [('m_LocalPosition',p,'xyz'),('m_LocalScale',s,'xyz'),('m_LocalRotation',q,'xyzw')]:
    for i,f in enumerate(fields):
     if (trid,prop+'.'+f) in overrides:arr[i]=float(overrides[(trid,prop+'.'+f)][0])
   m=trs(p,s,q);parent=id_(t,'m_Father');return transformed(parent)@m if parent in tr else m
  trbygo={id_(v,'m_GameObject'):k for k,v in tr.items()};filters={id_(v,'m_GameObject'):v for _,(typ,v) in docs.items() if typ==33}
  for rid,(typ,v) in docs.items():
   if typ!=23 or 'm_Enabled: 1' not in v:continue
   go=id_(v,'m_GameObject')
   if go not in filters or go not in trbygo:continue
   g=re.search(r'm_Mesh: .*guid: (\w+)',filters[go]);mg=re.search(r'm_Materials:\n((?:  - \{[^\n]+\}\n)+)',v)
   if not g or g[1] not in paths or not mg or paths[g[1]].suffix!='.asset':continue
   mats=re.findall(r'guid: (\w+)',mg[1]);
   for i in range(len(mats)):
    ov=overrides.get((rid,'m_Materials.Array.data['+str(i)+']'))
    if ov:mats[i]=re.search(r'guid: (\w+)',ov[1])[1]
   if not mats:continue
   o=bpy.data.objects.new(path.stem,geom(g[1],mats));c.objects.link(o);o.matrix_world=swap@transformed(trbygo[go])@swap;total+=1
 c.hide_render=True;print(room,'before' if old else 'after','native rendered meshes',total,flush=True);return c

# Actual texture/material values and a neutral room shell. No lighting differences between shots.
def plane(name,verts,uvs):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],[(0,1,2,3)]);m.update();uv=m.uv_layers.new(name='Scaled room finish')
 for li in m.loops:uv.data[li.index].uv=uvs[li.vertex_index]
 o=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(o);return o
floor=plane('Authored-scale floor cutaway',[(-8,-6,0),(8,-6,0),(8,6,0),(-8,6,0)],[(0,0),(8,0),(8,6),(0,6)])
wall=plane('Rear cutaway wall',[(-8,6,0),(8,6,0),(8,6,2.95),(-8,6,2.95)],[(0,0),(8,0),(8,1.5),(0,1.5)])
left=plane('Left cutaway wall',[(-8,-6,0),(-8,6,0),(-8,6,2.95),(-8,-6,2.95)],[(0,0),(6,0),(6,1.5),(0,1.5)])
sc=bpy.context.scene;sc.render.engine='BLENDER_EEVEE_NEXT';sc.eevee.taa_render_samples=16;sc.render.resolution_x=1000;sc.render.resolution_y=720;sc.render.resolution_percentage=100;sc.world.color=(.10,.10,.10);sc.view_settings.view_transform='AgX';sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93

def light(name,pos,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,1,0))-o.location).to_track_quat('-Z','Y').to_euler()
light('Broad cold ambient',(5,2,8),1800,(.72,.84,1),8);light('Local domestic lamp',(-6,-3,6),2000,(1,.82,.62),6);light('Soft overhead',(0,0,10),1400,(.91,.94,1),10)
cd=bpy.data.cameras.new('Fixed elevated room comparison');cam=bpy.data.objects.new('Camera',cd);sc.collection.objects.link(cam);sc.camera=cam;cd.type='ORTHO';cd.ortho_scale=18.4;cam.location=(3,-13,15);cam.rotation_euler=(Vector((0,.55,.3))-cam.location).to_track_quat('-Z','Y').to_euler()
PAIRS={
 'double-bedroom':(('Materials/Watermarked parquet','Materials/Torn silver wallpaper'),('RoomSurfaces/Amber memory parquet','RoomSurfaces/Faded blue nursery paper')),
 'drawing-wall':(('RoomSurfaces/Cracked linoleum','Materials/Torn silver wallpaper'),('RoomSurfaces/Drawing desk linoleum','RoomSurfaces/Olive living paper')),
 'unwound-toyroom':(('Materials/Watermarked parquet','Materials/Torn silver wallpaper'),('RoomSurfaces/Amber memory parquet','RoomSurfaces/Dusty rose toy paper')),
}
for rid,palette in PAIRS.items():
 for old in (True,False):
  col=assemble(rid,old);col.hide_render=False;f,w=palette[0 if old else 1]
  for o,path in [(floor,f),(wall,w),(left,w)]:o.data.materials.clear();o.data.materials.append(material(guid(R/(path+'.mat'))))
  sc.render.filepath=str(OUT/(rid+('-before.jpg' if old else '-after.jpg')));bpy.ops.render.render(write_still=True);col.hide_render=True
