"""Blender 4.3: domestic 1980s glazed coffee table. Closed wood rails with true
open rebate, separate polished inset pane; original legacy coordinates +Y front.
The upper contact plane remains z=.4515 m. No collision or gameplay components."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
wood=bpy.data.materials.new('FPR_GlassCoffeeTable_Wood');wood.use_nodes=True
n=wood.node_tree.nodes;im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'CoffeeWalnut.png'));wood.node_tree.links.new(im.outputs['Color'],n.get('Principled BSDF').inputs['Base Color']);n.get('Principled BSDF').inputs['Roughness'].default_value=.55
pane=bpy.data.materials.new('FPR_GlassCoffeeTable_Glass');pane.use_nodes=True;pane.diffuse_color=(.24,.39,.33,.10);bs=pane.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.24,.39,.33,1);bs.inputs['Roughness'].default_value=.31;bs.inputs['IOR'].default_value=1.46;bs.inputs['Transmission Weight'].default_value=.88
objs=[]
def mk(name,v,f,tiles,grain='x',material=wood,smooth=False):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(material)
 # The construction uses consistently ordered rings, but recalc ensures outward normals on all closed shells.
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free();m.update()
 uv=m.uv_layers.new(name='SurfaceUV');mn=[min(q[i] for q in v) for i in range(3)];mx=[max(q[i] for q in v) for i in range(3)]
 for poly in m.polygons:
  tile=tiles[poly.index] if isinstance(tiles,list) else tiles
  ax=max(range(3),key=lambda k:abs(poly.normal[k]));axes=[k for k in range(3) if k!=ax]
  u=2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]);w=next(k for k in axes if k!=u)
  for li in poly.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;a=(co[u]-mn[u])/max(mx[u]-mn[u],1e-8);b=(co[w]-mn[w])/max(mx[w]-mn[w],1e-8)
   if material==wood:uv.data[li].uv=((tile%2)*.5+.009+.482*a,(1-tile//2)*.5+.009+.482*b)
   else:uv.data[li].uv=(.015+.970*a,.015+.970*b)
  if smooth and len(poly.vertices)==4:poly.use_smooth=True
 if material==wood:objs.append(o)
 return o
def rr(hx,hy,r,n=9):
 pts=[]
 for k,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
  for j in range(n):
   a=k*math.pi/2+(math.pi/2)*j/(n-1);pts.append((sx*(hx-r)+r*math.cos(a),sy*(hy-r)+r*math.sin(a)))
 return pts
def rings(name,prof,closed=False,mat=wood,grain='x'):
 v=[];f=[];ts=[];N=36
 for z,hx,hy,r,tile in prof:v.extend([(x,y,z) for x,y in rr(hx,hy,r)])
 for j in range(len(prof) if closed else len(prof)-1):
  k=(j+1)%len(prof)
  for i in range(N):
   ni=(i+1)%N;f.append((j*N+i,j*N+ni,k*N+ni,k*N+i));ts.append(prof[j][4])
 if not closed:
  f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))]);ts.extend([prof[0][4],prof[-1][4]])
 return mk(name,v,f,ts,grain,mat,True)
# Solid frame is a single continuous ring. This is a true aperture, not an opaque
# slab behind the pane. Profile includes a glass seat and a narrow retaining bead.
rings('FP_Hand shaped upper surround',[
 (.366,.556,.256,.039,1),(.372,.568,.268,.044,1),(.379,.577,.277,.047,0),(.384,.577,.277,.047,2),(.390,.582,.282,.050,2),
 (.401,.590,.290,.055,0),(.426,.590,.290,.055,0),(.437,.584,.284,.054,2),(.444,.574,.274,.050,2),(.445,.529,.239,.038,0),
 (.440,.518,.230,.035,0),(.438,.506,.218,.032,1),(.424,.506,.218,.032,1),(.424,.482,.194,.028,1),(.407,.482,.194,.027,1),(.366,.493,.205,.030,1)],True)
# Thick, optically clear rounded glass. Top is an uninterrupted planar face for
# both original props (mug and one of album/diary/camera).
glass=rings('FP_GlassCoffeeTable_Pane',[
 (.424,.500,.212,.031,0),(.426,.505,.217,.033,0),(.447,.505,.217,.033,0),(.4515,.500,.212,.031,0)],False,pane)
# Shelf keeps legacy depth and elevation with a layered polished edge.
rings('FP_Walnut magazine shelf',[(.1325,.471,.173,.038,1),(.138,.487,.184,.042,1),(.146,.496,.192,.044,2),(.167,.496,.192,.044,0),(.173,.491,.188,.043,1),(.180,.492,.188,.044,2),(.1875,.484,.183,.041,0)],False)
# Solid shaped turned legs. Elongated shoulders let the top rail sit naturally;
# a gentle outward cant emphasizes weight instead of generic straight cylinders.
def leg(sx,sy):
 prof=[(0,.026,1),(.006,.028,1),(.011,.028,1),(.019,.024,0),(.031,.024,0),(.040,.027,2),(.056,.026,0),(.095,.028,0),(.123,.033,0),(.138,.039,2),(.150,.041,1),(.158,.039,2),(.168,.033,0),(.186,.034,0),(.218,.035,0),(.256,.039,0),(.290,.043,0),(.322,.048,0),(.348,.051,2),(.364,.049,1),(.383,.047,1),(.398,.045,0),(.405,.041,0)]
 N=24;v=[];f=[];ts=[]
 for z,r,t in prof:
  # broad front shoulders hug existing geometrical footprint
  cx=sx*(.478-.022*z/.405);cy=sy*(.209-.009*z/.405)
  for i in range(N):
   a=math.tau*i/N;v.append((cx+r*math.cos(a),cy+.94*r*math.sin(a),z))
 for j in range(len(prof)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N));ts.append(prof[j][2])
 f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))]);ts.extend([1,1]);mk('FP_Lathed solid leg',v,f,ts,'z',smooth=True)
for sx in [-1,1]:
 for sy in [-1,1]:leg(sx,sy)
# Deep carved/scalloped apron below the upper ring, structural not decorative clutter.
def apron(s):
 outline=[]
 for k in range(37):
  x=-.444+.888*k/36;t=abs(x/.444)
  outline.append((x,.327+.035*(1-t*t)))
 outline.extend([(.444,.390),(-.444,.390)])
 v=[(x,s*.239+dy,z) for dy in (-.014,.014) for x,z in outline];N=len(outline)
 f=[tuple(reversed(range(N))),tuple(N+i for i in range(N))]+[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)]
 o=mk('FP_Scalloped apron',v,f,1)
 bpy.context.view_layer.objects.active=o;b=o.modifiers.new('Rounded end grain','BEVEL');b.width=.005;b.segments=3;b.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=b.name)
 for p in o.data.polygons:p.use_smooth=False
apron(1);apron(-1)
# Narrow recessed dark fastening pins with softly convex bronze heads.
def pin(y,x,z):
 sign=1 if y>0 else -1;N=16;pr=[(.272,.006),(.275,.008),(.278,.0074),(.280,.0045)];v=[(x+r*math.cos(math.tau*j/N),sign*yy,z+r*math.sin(math.tau*j/N)) for yy,r in pr for j in range(N)];f=[]
 for k in range(len(pr)-1):
  for j in range(N):a=k*N+j;b=k*N+(j+1)%N;f.append((a,b,b+N,a+N))
 f.extend([tuple(reversed(range(N))),tuple((len(pr)-1)*N+i for i in range(N))]);mk('FP_Recessed brass pin',v,f,3,smooth=True)
for s in (-1,1):
 for x in (-.48,.48):pin(s*.28,x,.413)
# Merge opaque geometry only; glass is independent one renderer, one blended
# material, no sorting dependence on wooden submeshes in Unity.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_GlassCoffeeTable_WoodFrame';o.data.name='FP_GlassCoffeeTable_WoodFrame'
for q in [o,glass]:
 bpy.ops.object.select_all(action='DESELECT');q.select_set(True);bpy.context.view_layer.objects.active=q;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 m=q.modifiers.new('Triangulate for runtime','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=m.name)
 for poly in q.data.polygons:assert poly.area>1e-12,(q.name,poly.index,poly.area)
# Export only authored meshes, preserve usual Unity Y-up axis convention.
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILD',[(q.name,len(q.data.polygons)) for q in [o,glass]])
