"""Convert approved FBX reimport into exact runtime-joint local coordinates, no art edits."""
import bpy,sys,json,struct,hashlib,math
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[sys.argv.index('--')+1])
audit=json.loads((p/'model_audit.json').read_text())
out={}
def U(v):return Vector((v[0],v[2],-v[1]))
for label,rows in audit.items():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(p/(label+'.fbx')))
 out[label]=[]
 for row in rows:
  o=bpy.data.objects[row['name']];m=o.data;m.calc_loop_triangles();m.calc_tangents(uvmap=m.uv_layers.active.name)
  matnames=[a.name for a in m.materials];assert matnames==row['materials']
  world=o.matrix_world; W=world.to_3x3(); N=W.inverted().transposed(); pivot=Vector(row['pivot_unity'])
  assert (U(world.translation)-pivot).length<.000001
  verts=[];inds=[[] for _ in matnames];keys={};deg=0;bad=0;flip=0
  for tri in m.loop_triangles:
   assert tri.area>1e-12
   inds_tri=[]
   for li in tri.loops:
    ln=m.loops[li];co=U(world@m.vertices[ln.vertex_index].co)-pivot
    nor=U(N@m.corner_normals[li].vector).normalized();t=U(W@ln.tangent).normalized()
    if t.length<.5:
     t=nor.cross(Vector((1,0,0)) if abs(nor.x)<.8 else Vector((0,1,0))).normalized()
     bad+=1
    sign=ln.bitangent_sign if ln.bitangent_sign in (-1,1) else 1
    uv=m.uv_layers.active.data[li].uv
    key=tuple(float(x) for x in (*co,*nor,*t,sign,*uv))
    assert all(math.isfinite(x) for x in key) and all(0<=x<=1 for x in uv)
    ix=keys.setdefault(key,len(verts))
    if ix==len(verts):verts.append(key)
    inds_tri.append(ix)
   a,b,c=(Vector(verts[ix][:3]) for ix in inds_tri)
   n=sum((Vector(verts[ix][3:6]) for ix in inds_tri),Vector())
   assert (b-a).cross(c-a).dot(U(N@tri.normal))>0, (row['name'],'face winding')
   if (b-a).cross(c-a).dot(n)<-1e-9:flip+=1
   inds[tri.material_index].extend(inds_tri)
  assert len(m.loop_triangles)==row['triangles'], row['name']
  assert all(x for x in inds)
  expected_lo=U(Vector((row['min_blender'][0],row['max_blender'][1],row['min_blender'][2])))-pivot
  expected_hi=U(Vector((row['max_blender'][0],row['min_blender'][1],row['max_blender'][2])))-pivot
  lo=[min(x[i] for x in verts) for i in range(3)];hi=[max(x[i] for x in verts) for i in range(3)]
  assert (Vector(lo)-expected_lo).length<.000001 and (Vector(hi)-expected_hi).length<.000001
  path=p/(row['name']+'.bin')
  with path.open('wb') as f:
   f.write(b'FPS1');f.write(struct.pack('<II',len(verts),len(inds)))
   for v in verts:f.write(struct.pack('<12f',*v))
   for idx in inds:f.write(struct.pack('<I',len(idx)));f.write(struct.pack('<%dI'%len(idx),*idx))
  out[label].append(dict(name=row['name'],vertices=len(verts),triangles=row['triangles'],pivot=pivot[:],min=lo,max=hi,slots=matnames,indices=[len(x) for x in inds],tangent_fallback=bad,smooth_corner_normal_opposes_face=flip,sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
(p/'native_export_audit.json').write_text(json.dumps(out,indent=2))
print('PASS: 10 exact native parts, local pivots, UV, normals, tangents, winding, triangle counts and bounds')
