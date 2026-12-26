"""Author household glasses in the legacy tabletop envelope; intact separate clear lenses."""
from pathlib import Path
import bpy,bmesh,math,sys
from mathutils import Vector
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/Eyeglasses'
bpy.ops.wm.read_factory_settings(use_empty=True)
fr=bpy.data.materials.new('FPR_Eyeglasses_Frame');fr.diffuse_color=(.25,.12,.06,1)
le=bpy.data.materials.new('FPR_Eyeglasses_Lens');le.diffuse_color=(.24,.39,.33,.05)
frames=[];lenses=[]
def atlas(t,u,v):return ((t%2+.012+.976*u)/2,(t//2+.012+.976*v)/2)
def mesh(name,verts,faces,tiles,N=0,arc=None,style='frame'):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
 lens=style=='lens';(lenses if lens else frames).append(o);d.materials.append(le if lens else fr)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Surface UV');lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 for p in d.polygons:
  p.use_smooth=len(p.vertices)==4;t=tiles[p.index]if isinstance(tiles,list)else tiles
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  js=[d.loops[k].vertex_index%N for k in p.loop_indices]if N else [];seam=N and max(js)-min(js)>N/2
  for li in p.loop_indices:
   idx=d.loops[li].vertex_index;c=d.vertices[idx].co
   if arc and len(p.vertices)==4:
    j=idx%N;u=(N if j==0 and seam else j)/N;v=arc[idx//N]/arc[-1]
    # profile closure edge UV continuity for deliberately closed ring
    if style=='rim':
     ks=[d.loops[k].vertex_index//N for k in p.loop_indices];if_seam=max(ks)-min(ks)>len(arc)/2
     if if_seam and idx//N==0:v=1.0
   else:u=(c[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(c[b]-lo[b])/max(1e-8,hi[b]-lo[b])
   u=max(0,min(1,u));v=max(0,min(1,v));uv.data[li].uv=(u,v)if lens else atlas(t,u,v)
 return o
def spow(a,e):return math.copysign(abs(a)**e,a)
def outline(cx,rx,ry,z,j,N):
 a=2*pi*j/N
 # rounded-oval household reading frame, gently softened squarer brow.
 X=rx*spow(cos(a),.83);Y=ry*spow(sin(a),.90)
 return (cx+X,.030+Y,z+.0008*(Y/.0349)+.00065*(X/.0451)**2)
def rims(cx):
 N=64
 # Narrow but sturdy acetate; real curved bevelled inner lens seat and outer crown.
 prof=[(.0409,.0310,.0145),(.0440,.0338,.0147),(.0451,.0349,.0160),(.0451,.0349,.0196),(.0444,.0341,.0210),(.0428,.0328,.0217),(.0405,.0303,.0214),(.0398,.0296,.0202),(.0401,.0299,.0170),(.0406,.0305,.0153)]
 v=[];f=[];arc=[0.]
 for i,(rx,ry,z)in enumerate(prof):
  if i:arc.append(arc[-1]+math.sqrt(sum((a-b)**2 for a,b in zip(prof[i],prof[i-1]))))
  v.extend([outline(cx,rx,ry,z,j,N)for j in range(N)])
 # UV arc denominator includes closure segment, avoids a collapsed last face.
 total=arc[-1]+math.sqrt(sum((a-b)**2 for a,b in zip(prof[-1],prof[0])));arc=[x/total for x in arc]+[1.]
 for i in range(len(prof)):
  k=(i+1)%len(prof);f.extend([(i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j)for j in range(N)])
 mesh('Left acetate eyewire' if cx<0 else 'Right acetate eyewire',v,f,0,N,arc,'rim')
 # Genuine clear, mildly convex lens with thin visible edge, no opaque fill.
 # Lens joins the eyewire inside its profile. Both optical surfaces are closed.
 prof=[(.0404,.0302,.0170),(.0402,.0300,.0194),(.034,.0255,.02025),(.024,.018,.0210),(.012,.009,.0216),(.002,.0016,.0219)]
 # Outer bottom→outer top→convex front center; separately form shallow back concavity.
 v=[];f=[]
 back=[(.002,.0016,.0156),(.012,.009,.0158),(.024,.018,.0161),(.034,.0255,.0165),(.0404,.0302,.0170)]
 rings=back[:-1]+prof
 for rx,ry,z in rings:v.extend([outline(cx,rx,ry,z,j,N)for j in range(N)])
 for i in range(len(rings)-1):f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
 f.extend([tuple(reversed(range(N))),tuple((len(rings)-1)*N+j for j in range(N))])
 mesh('Left optical lens' if cx<0 else 'Right optical lens',v,f,0,style='lens')
for cx in (-.052,.052):rims(cx)
def cat(a,b,c,d,t):return .5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
def sweep(name,points,w0,w1,r0,r1,tile,axis=(0,0,1),N=16):
 P=[Vector(q)for q in points];path=[]
 for i in range(len(P)-1):
  for j in range(5):path.append(cat(P[max(0,i-1)],P[i],P[i+1],P[min(len(P)-1,i+2)],j/5))
 path.append(P[-1]);v=[];f=[];arc=[0.]
 for i,p in enumerate(path):
  if i:arc.append(arc[-1]+(p-path[i-1]).length)
  t=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized();b=t.cross(Vector(axis)).normalized();k=t.cross(b).normalized()
  u=i/(len(path)-1);w=w0+(w1-w0)*u;r=r0+(r1-r0)*u
  for j in range(N):
   a=2*pi*j/N;v.append(tuple(p+b*w*spow(cos(a),.72)+k*r*spow(sin(a),.78)))
 for i in range(len(path)-1):f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
 f.extend([tuple(reversed(range(N))),tuple((len(path)-1)*N+j for j in range(N))]);return mesh(name,v,f,tile,N,arc,'sweep')
# Thin, old brass bridge with curved arch, not chunky crossbar.
sweep('Curved brass nose bridge',[(-.010,.028,.0185),(-.006,.032,.0205),(0,.0345,.0225),(.006,.032,.0205),(.010,.028,.0185)],.0024,.0024,.0018,.0018,2)
# Curved, slightly folded acetate temples follow the existing backward tabletop footprint
# and turn inward only at the ear tips; hinge pads and screws are separate shaped details.
for sx in (-1,1):
 sweep('Temple with shaped ear tip',[(sx*.0915,.038,.020),(sx*.092,.025,.021),(sx*.091,-.025,.025),(sx*.0875,-.053,.0265),(sx*.080,-.065,.017),(sx*.0695,-.076,.0094)],.0030,.0027,.0034,.0025,1)
 # small connector bridging actual axle position, metal ochre.
 sweep('Small hinge barrel',[(sx*.089,.033,.019),(sx*.092,.034,.0205),(sx*.093,.038,.021)],.0029,.0027,.0020,.0020,2)
 # sculpted small integrated nose contact pad, under each inner eyewire.
 sweep('Nose support',[(sx*.0125,.023,.016),(sx*.0135,.022,.013),(sx*.0145,.0195,.012)],.0027,.0024,.0018,.0014,3,N=12)
# Normalize all geometry together to exact old evaluated AABB, preserving authored pivot.
allparts=frames+lenses;lo=(-.09710760414600372,-.07949083298444748,.006813902873545885);hi=(.09710760414600372,.06540869176387787,.030292849987745285)
for i in range(3):
 mn=min(q.co[i]for o in allparts for q in o.data.vertices);mx=max(q.co[i]for o in allparts for q in o.data.vertices)
 for o in allparts:
  for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-mn)*(hi[i]-lo[i])/(mx-mn)
for group,name in [(frames,'FPR_Eyeglasses_Frame'),(lenses,'FPR_Eyeglasses_Lens')]:
 bpy.ops.object.select_all(action='DESELECT')
 for o in group:o.select_set(True)
 bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',[(o.name,len(o.data.vertices),len(o.data.polygons))for o in bpy.context.scene.objects if o.type=='MESH'])
