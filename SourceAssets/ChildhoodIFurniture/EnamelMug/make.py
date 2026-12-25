"""Original genuine hollow enamel-steel mug, rolled rim and curved pressed handle."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/EnamelMug'
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_EnamelMug');m.use_nodes=True;m.diffuse_color=(.75,.69,.54,1);bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.43;tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'EnamelColor.png'));m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
parts=[]
def uvmat(t,u,v):return ((t%2+.012+.976*u)/2,(t//2+.012+.976*v)/2)
def mesh(name,verts,faces,tiles,N,arc,section='body',progress=None):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(m)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Glaze atlas')
 for p in d.polygons:
  p.use_smooth=len(p.vertices)==4;t=tiles[p.index] if isinstance(tiles,list) else tiles
  js=[d.loops[k].vertex_index%N for k in p.loop_indices];seam=max(js)-min(js)>N/2
  for li,j in zip(p.loop_indices,js):
   idx=d.loops[li].vertex_index;c=d.vertices[idx].co;i=idx//N
   if len(p.vertices)>4:
    if section=='body':
     u=(c.x/.046+1)/2;v=(c.y/.046+1)/2
     if t==1:v=.84+.14*v  # cavity-floor samples lower, tea-aged enamel band
    else:u=.5+.4*cos(2*pi*j/N);v=.5+.4*sin(2*pi*j/N)
    u=max(0,min(1,u));v=max(0,min(1,v))
   else:
    u=(N if j==0 and seam else j)/N
    if progress:
     # Map each material band independently along true profile length.
     i0,i1=progress[t];v=(arc[i]-arc[i0])/max(1e-8,arc[i1]-arc[i0]);v=max(0,min(1,v))
    else:v=arc[i]/arc[-1]
   uv.data[li].uv=uvmat(t,u,v)
 return o
# Continuous closed material boundary from underside through exterior wall, rolled lip,
# inner wall, and cavity floor. No fake opaque disk across the mouth.
N=64
prof=[(.040,0),(.044,0),(.046,.0012),(.048,.003),(.0492,.0058),(.0498,.010),(.0504,.021),(.0511,.040),(.0516,.063),(.0520,.086),(.0520,.0948),(.0524,.0970),(.0530,.0985),(.0529,.1000),(.0520,.101335369),(.0505,.101335369),(.0492,.1006),(.0488,.0992),(.0490,.0975),(.0493,.0955),(.0496,.088),(.0494,.063),(.0487,.040),(.0479,.021),(.0471,.012),(.0457,.009),(.0435,.0074),(.040,.0068),(.035,.0065)]
v=[];f=[];ts=[];arc=[0.]
for i,(r,z)in enumerate(prof):
 if i:arc.append(arc[-1]+math.hypot(r-prof[i-1][0],z-prof[i-1][1]))
 v.extend([(r*cos(j*2*pi/N),r*sin(j*2*pi/N),z)for j in range(N)])
for i in range(len(prof)-1):
 for j in range(N):
  f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j));ts.append(0 if i<10 else 2 if i<19 else 1)
f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);ts.extend([0,1]);mesh('Genuine hollow enamel shell',v,f,ts,N,arc,progress={0:(0,10),2:(10,19),1:(19,28)})
# Hand-shaped, softly rectangular steel strap. Continuous arc and no crossing the cup opening.
P=[Vector(q) for q in [(-.0490,0,.085),(-.063,0,.087),(-.080,0,.082),(-.093,0,.071),(-.0975,0,.055),(-.092,0,.039),(-.080,0,.027),(-.062,0,.0245),(-.0475,0,.029)]]
def cat(a,b,c,d,t):return .5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
path=[]
for i in range(len(P)-1):
 for j in range(6):path.append(cat(P[max(0,i-1)],P[i],P[i+1],P[min(len(P)-1,i+2)],j/6))
path.append(P[-1]);N=16;v=[];f=[];arc=[0.]
for i,p in enumerate(path):
 if i:arc.append(arc[-1]+(p-path[i-1]).length)
 t=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized();b=t.cross(Vector((0,1,0))).normalized();k=Vector((0,1,0))
 # Swept flattened smooth-lip steel strip, broad near attachment pads.
 u=i/(len(path)-1);width=.0073+.0007*abs(2*u-1);thick=.0031+.0005*abs(2*u-1)
 for j in range(N):
  a=j*2*pi/N;X=math.copysign(abs(cos(a))**.70,cos(a));Y=math.copysign(abs(sin(a))**.70,sin(a));v.append(tuple(p+b*thick*X+k*width*Y))
# Fit the handle's exterior reach exactly to old min X while retaining two root attachment Xs.
lo=min(q[0]for q in v);anchor=-.048;target=-.1013623625
v=[(anchor+(x-anchor)*(target-anchor)/(lo-anchor) if x<anchor else x,y,z)for x,y,z in v]
for i in range(len(path)-1):
 f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
f.extend([tuple(reversed(range(N))),tuple((len(path)-1)*N+j for j in range(N))])
mesh('Pressed enamel handle',v,f,3,N,arc,'handle')
# One mesh/material, no colliders or gameplay behavior change.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='EnamelMug';o.data.name='FPR_EnamelMug';o.data.update()
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
