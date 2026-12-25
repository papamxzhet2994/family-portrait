"""Author profiled mitered walnut wall frame using the actual original V4 Family Print."""
from pathlib import Path
import bpy,bmesh,math,sys
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/MountedFamilyPhoto'
bpy.ops.wm.read_factory_settings(use_empty=True)
wood=bpy.data.materials.new('FPR_MountedFamilyPhoto_Wood');wood.use_nodes=True;wood.diffuse_color=(.25,.13,.06,1)
pr=bpy.data.materials.new('FPR_MountedFamilyPhoto_Print');pr.use_nodes=True;pr.diffuse_color=(.96,.92,.84,1)
parts=[]
def atlas(t,u,v):return ((t%4+.035+.93*u)/4,(t//4+.035+.93*v)/2)
def mesh(name,verts,faces,tiles,style='frame',printface=None):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(wood);d.materials.append(pr)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Walnut and portrait UV')
 lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 for p in d.polygons:
  t=tiles[p.index] if isinstance(tiles,list) else tiles
  # Wood molding is smooth in profile but the actual broad rails stay planar.
  p.use_smooth=len(p.vertices)==4 and style not in ('paper','photo')
  if printface is not None and p.index==printface:p.material_index=1
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  # Long grain follows top/bottom rails, and rotates on the stiles at miters.
  c=p.center
  if style=='frame' and dom==1 and abs(c.x)/.265>abs(c.z-.15)/.15:a,b=2,0
  for li in p.loop_indices:
   co=d.vertices[d.loops[li].vertex_index].co
   if p.material_index==1:
    # Preserve exact original visible +Y orientation: +X is photo left.
    u=(hi[0]-co.x)/(hi[0]-lo[0]);v=(co.z-lo[2])/(hi[2]-lo[2]);uv.data[li].uv=(u,v)
   else:
    u=(co[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(co[b]-lo[b])/max(1e-8,hi[b]-lo[b]);uv.data[li].uv=atlas(t,u,v)
 return o
def rounded(rx,rz,r,steps=6):
 v=[]
 for sx,sz,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(steps+1):
   a=math.radians(offset+j*90/steps)
   v.append((sx*(rx-r)+r*cos(a),sz*(rz-r)+r*sin(a)+.15))
 return v
def frame(name,prof,closed=False,steps=6,style='frame'):
 N=4*(steps+1);v=[];f=[];ts=[]
 for y,rx,rz,r,t in prof:v.extend([(x,y,z)for x,z in rounded(rx,rz,r,steps)])
 for i in range(len(prof)if closed else len(prof)-1):
  k=(i+1)%len(prof)
  for j in range(N):f.append((i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j));ts.append(prof[i][4])
 if not closed:f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);ts.extend([prof[0][4],prof[-1][4]])
 return mesh(name,v,f,ts,style)
# Exact wall mounting plane remains y=.002; backing plate inset behind visible rails.
frame('Inset hardboard backing',[(.002,.252,.137,.005,4),(.004,.255,.140,.006,4),(.009,.255,.140,.006,4),(.010,.251,.136,.005,4)])
# Real hollow molding with profiled channels and hand-worn rounded arris.
frame('Carved walnut miter frame',[
 (.006,.257,.142,.006,1),(.010,.263,.148,.008,0),(.016,.265,.150,.009,1),(.029,.265,.150,.009,0),
 (.036,.264,.149,.009,1),(.040,.261,.146,.008,0),(.048,.262,.147,.008,0),
 (.054,.261,.146,.008,2),(.059,.258,.143,.007,0),(.064,.255,.140,.006,2),(.068,.251,.136,.005,0),
 (.070,.248,.133,.004,0),(.070,.243,.128,.004,2),(.068,.240,.125,.003,1),(.064,.239,.124,.003,0),
 (.060,.236,.121,.002,1),(.060,.232,.119,.0018,2),(.063,.230,.1175,.0014,0),
 (.065,.2285,.1168,.0012,1),(.060,.2285,.1168,.0012,1),(.054,.2285,.1168,.0012,1),
 (.011,.248,.135,.005,1)],True)
# Cardboard print support and thin warmly aged matte surround. No reflection overlay.
frame('Archival paper mount',[(.058,.233,.120,.001,4),(.061,.233,.120,.001,3),(.063,.233,.120,.001,3)],style='paper')
# Actual source is 640x300. Keep all four people and exact aspect ratio: .4558 × .21365625.
# Photo has a thin closed paper backing and only front polygon uses original print material.
x=.2279;h=x*300/640;z0=.15-h;z1=.15+h;y0=.0631;y1=.0643
v=[(-x,y0,z0),(-x,y0,z1),(x,y0,z1),(x,y0,z0),(-x,y1,z0),(-x,y1,z1),(x,y1,z1),(x,y1,z0)]
f=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
mesh('Original V4 family photograph',v,f,[3]*6,'photo',printface=1)
# Small recessed hanger detail within old back plane; a stamped brass eyelet with actual hole.
def rear_ring(name,cx,cz,ry,rz,y0,y1,tile):
 N=24;v=[];f=[]
 for y,sc in [(y0,1),(y1,1),(y1,.54),(y0,.54)]:
  v.extend([(cx+ry*sc*cos(j*2*pi/N),y,cz+rz*sc*sin(j*2*pi/N))for j in range(N)])
 for i in range(4):
  k=(i+1)%4;f.extend([(i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j)for j in range(N)])
 mesh(name,v,f,tile,'paper')
rear_ring('Recessed brass hanger',0,.244,.012,.007,.0022,.008,5)
# Integrate the model, no collider or attached runtime script.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='MountedFamilyPhoto';o.data.name='FPR_MountedFamilyPhoto';o.data.update()
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
