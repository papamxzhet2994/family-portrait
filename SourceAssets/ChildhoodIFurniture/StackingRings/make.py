"""Author real bevelled blocks or lathed rings/peg from exact old component extents."""
import sys,bpy,bmesh,math
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
name=sys.argv[-1];OUT=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture'/name
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_'+name);m.use_nodes=True;m.diffuse_color=(.42,.27,.15,1);bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.60;tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(OUT/'ToyLacquer.png'));m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
parts=[]
def finish(o,tile,block=False,roof=False):
 o.data.materials.append(m);parts.append(o)
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Toy atlas')
 vs=[v.co for v in o.data.vertices];low=[min(v[i]for v in vs)for i in range(3)];high=[max(v[i]for v in vs)for i in range(3)]
 for p in o.data.polygons:
  no=p.normal;dominant=max(range(3),key=lambda j:abs(no[j]));a,b=((1,2),(0,2),(0,1))[dominant]
  t=tile
  if block and no.z>.94:t=8+tile
  elif block and abs(no.y)>.94:t=4+tile
  elif roof and no.z<-.94:t=12
  for li in p.loop_indices:
   co=vs[o.data.loops[li].vertex_index]
   u=(co[a]-low[a])/max(1e-8,high[a]-low[a]);v=(co[b]-low[b])/max(1e-8,high[b]-low[b])
   # both front/side letter faces have natural vertical axis.
   if block and no.y>.94:u=1-u
   if block and no.z>.94:u,v=1-u,1-v
   uv.data[li].uv=((t%4+.045+.91*u)/4,(t//4+.045+.91*v)/4)
 return o
def exact(o,lo,hi):
 for i in range(3):
  mi=min(v.co[i]for v in o.data.vertices);ma=max(v.co[i]for v in o.data.vertices)
  for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-mi)*(hi[i]-lo[i])/(ma-mi)
 o.data.update()
def bevel(o,width,segments=5):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 mod=o.modifiers.new('Hand sanded edges','BEVEL');mod.width=width;mod.segments=segments;mod.affect='EDGES';mod.profile=.61
 bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('Weighted carved normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=60;mod.thresh=.001
 bpy.ops.object.modifier_apply(modifier=mod.name)
def cube(label,lo,hi,tile,width):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,0));o=bpy.context.object;o.name=label
 for v in o.data.vertices:
  for i in range(3):v.co[i]=(v.co[i]+.5)*(hi[i]-lo[i])+lo[i]
 bevel(o,width);exact(o,lo,hi);finish(o,tile,block=True)
if name=='WoodBuildingBlocks':
 # Preserve four old blocks and the separate roof, including individual footprints.
 cube('Blue house base',(.073,-.105,0),(.171,-.017,.110),1,.009)
 cube('Ochre letter block',(-.174,.008,0),(-.076,.096,.098),3,.010)
 cube('Red letter block',(-.064,-.135,0),(.034,-.047,.096),0,.009)
 cube('Green letter block',(.026,.05,0),(.124,.138,.086),2,.0105)
 # rounded triangular prism roof, authentic toy house shape and original profile.
 v=[(.078,-.101,.110),(.166,-.101,.110),(.122,-.101,.163),(.078,-.021,.110),(.166,-.021,.110),(.122,-.021,.163)]
 f=[(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)]
 data=bpy.data.meshes.new('Roof');data.from_pydata(v,[],f);data.update();o=bpy.data.objects.new('Rounded wooden roof',data);bpy.context.collection.objects.link(o);bevel(o,.0048);exact(o,(.078,-.101,.1100002),(.166,-.021,.163));finish(o,14,roof=True)
else:
 # Each ring is a real closed annulus with rounded bore. Peg is separate solid wood.
 N=48
 def turned(label,prof,tile,closed=False,ellipse=1):
  v=[];f=[]
  for r,z in prof:
   v.extend([(r*cos(j*2*pi/N),ellipse*r*sin(j*2*pi/N),z)for j in range(N)])
  for i in range(len(prof)if closed else len(prof)-1):
   k=(i+1)%len(prof)
   f.extend([(i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j)for j in range(N)])
  if not closed:f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))])
  d=bpy.data.meshes.new(label);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(label,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(m)
  bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
  arc=[0.]
  for i in range(1,len(prof)):arc.append(arc[-1]+math.hypot(prof[i][0]-prof[i-1][0],prof[i][1]-prof[i-1][1]))
  total=arc[-1]+(math.hypot(prof[-1][0]-prof[0][0],prof[-1][1]-prof[0][1]) if closed else 0)
  uv=d.uv_layers.new(name='Turned lacquer atlas');zmin=min(z for r,z in prof);zmax=max(z for r,z in prof);radius=max(r for r,z in prof)
  for p in d.polygons:
   p.use_smooth=len(p.vertices)==4
   js=[d.loops[k].vertex_index%N for k in p.loop_indices];seam=max(js)-min(js)>N/2
   ks=[d.loops[k].vertex_index//N for k in p.loop_indices];seamv=closed and max(ks)-min(ks)>len(prof)/2
   for li,j in zip(p.loop_indices,js):
    c=d.vertices[d.loops[li].vertex_index].co
    if len(p.vertices)>4:u=(c.x/radius+1)/2;w=(c.y/radius/ellipse+1)/2
    else:
     u=(N if j==0 and seam else j)/N;k=d.loops[li].vertex_index//N;w=(total if k==0 and seamv else arc[k])/total
    uv.data[li].uv=((tile%4+.035+.93*u)/4,(tile//4+.035+.93*w)/4)
  return o
 turned('Turned beech pedestal',[(.130,0),(.134,.0025),(.138,.006),(.140,.012),(.140,.022),(.142,.028),(.142,.040),(.139,.052),(.135,.061),(.126,.066),(.122,.068)],12,ellipse=.13843976/.142)
 turned('Rounded beech peg',[(.029,.038),(.034,.042),(.033,.080),(.032,.128),(.031,.180),(.030,.222),(.028,.260),(.026,.271),(.022,.276),(.015,.278)],12)
 def ring(label,R,z0,z1,tile):
  h=z1-z0;inner=.0355
  P=[(inner+.004,z0), (R-.010,z0),(R-.005,z0+.0015),(R-.002,z0+.005),(R,z0+.012),(R,z0+h*.55),(R-.001,z1-.009),(R-.004,z1-.004),(R-.009,z1-.001),(R-.014,z1),(inner+.005,z1),(inner+.002,z1-.0015),(inner,z1-.005),(inner,z0+.005),(inner+.0015,z0+.0015)]
  turned(label,P,tile,closed=True)
 ring('Crimson lacquer bottom ring',.123,.0682,.1138,0)
 ring('Ochre lacquer middle ring',.103,.1140,.1598,3)
 ring('Blue lacquer upper ring',.083,.1600,.2058,1)
 ring('Green lacquer top ring',.063,.2060,.2500,2)
# Merge one mesh renderer per resource. Export axis convention from prior first-floor models.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name='FPR_'+name
bounds={'WoodBuildingBlocks':((-.174,-.135,-2.17e-8),(.171,.138,.163000017)), 'StackingRings':((-.142,-.13843976,-2.1284e-8),(.142,.13843976,.278))}
exact(o,*bounds[name]);bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',name,len(o.data.vertices),len(o.data.polygons))
