"""Blender 4.3: four-drawer walnut chest. Z up/+Y front, original exact footprint."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_DrawerChest'); mat.use_nodes=True
nodes=mat.node_tree.nodes;im=nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WalnutAlbedo.png'))
mat.node_tree.links.new(im.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
parts=[]
def finish(o,name,tile,grain='x'):
 o.name=name
 bpy.context.view_layer.objects.active=o
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.clear();o.data.materials.append(mat)
 parts.append((o,tile,grain))
 return o
def box(name,loc,dimensions,tile,grain='x', bevel=.006,seg=2):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  mod=o.modifiers.new('solid rounded profiles','BEVEL');mod.width=bevel;mod.segments=1 if bevel<.006 else seg;mod.limit_method='ANGLE';mod.affect='EDGES';bpy.ops.object.modifier_apply(modifier=mod.name)
  mod=o.modifiers.new('weighted varnished panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish(o,name,tile,grain)
def lathe(name,x,y,profile,tile,axis='z',sides=14):
 v=[];f=[]
 for h,r in profile:
  for i in range(sides):
   a=math.tau*i/sides
   if axis=='z': v.append((x+r*math.cos(a),y+r*math.sin(a),h))
   else: v.append((x+r*math.cos(a),h,y+r*math.sin(a)))
 for j in range(len(profile)-1):
  for i in range(sides):
   q=j*sides+i;r=j*sides+(i+1)%sides
   f.append((q,r,r+sides,q+sides) if axis=='z' else (q,q+sides,r+sides,r))
 f.extend([tuple(reversed(range(sides))),tuple((len(profile)-1)*sides+i for i in range(sides))] if axis=='z' else [tuple(range(sides)),tuple((len(profile)-1)*sides+i for i in reversed(range(sides)))])
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,name,tile,'z')
def tube(name,coords,radius,tile,sides=8):
 # Stable parallel frame: each centerline lies in x/y/z planes generally.
 verts=[];faces=[]
 for i,p in enumerate(coords):
  p=Vector(p);t=Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)]);t.normalize()
  ref=Vector((0,0,1)); n=t.cross(ref)
  if n.length<.05:n=t.cross(Vector((1,0,0)))
  n.normalize();b=t.cross(n).normalized()
  for j in range(sides):
   a=math.tau*j/sides; verts.append(p+radius*(math.cos(a)*n+math.sin(a)*b))
 for i in range(len(coords)-1):
  for j in range(sides):
   q=i*sides+j;w=i*sides+(j+1)%sides;faces.append((q,w,w+sides,q+sides))
 faces += [tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+j for j in range(sides))]
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,name,tile)
# true frame rather than solid chest: side boards, back board, face stiles and rails
box('left walnut slab',(-.57,-.013,.493),(.079,.504,.775),0,'z',.007)
box('right walnut slab',(.57,-.013,.493),(.079,.504,.775),0,'z',.007)
box('rear board',(0,-.254,.493),(1.074,.042,.774),1,'z',.004)
box('dark recess behind drawer gaps',(0,.178,.492),(1.07,.024,.774),1,'z',.003)
box('base shelf',(0,-.009,.12),(1.14,.495,.046),1,'x',.005)
box('base molding lower',(0,-.003,.128),(1.212,.528,.041),1,'x',.010)
box('base molding lip',(0,.002,.153),(1.2,.542,.021),0,'x',.005)
for side in [-1,1]:
 box('beveled face stile', (side*.561,.241,.518),(.077,.037,.708),1,'z',.008)
 # recessed side field framing strips with z grain
 for yy in [-.199,.178]:
  box('side stile accent',(side*.609,yy,.502),(.018,.049,.696),1,'z',.005)
 for zz in [.204,.81]:
  box('side rail accent',(side*.607,-.008,zz),(.014,.381,.043),0,'z',.004)
for zz in [.313,.503,.693,.879]:
 box('recessed separation rail',(0,.217,zz),(1.075,.035,.025),1,'x',.003)
# four closed drawers, shallow real panel gaps each side, profiles and varied veneer.
for i,zz in enumerate([.22,.41,.60,.79]):
 depth=.039
 y=.243+(i==2)*.0015
 box(f'drawer substrate {i}',(0,y,zz),(1.065,depth,.163),1,'x',.006)
 box(f'drawer raised veneered face {i}',(0,y+.016,zz),(1.035,.030,.144),0,'x',.008)
 # narrow inset frame rail just inside perimeter, bevel creates carved highlights
 for s in [-1,1]:
  box('drawer long raised border',(0,y+.032,zz+s*.061),(1.012,.013,.012),1,'x',.004)
  box('drawer side raised border',(s*.501,y+.031,zz),(.014,.014,.112),1,'z',.004)
 for sx in [-.32,.32]:
  # oval hammered backplates and cast bail with two posts
  for x in [sx-.047,sx+.047]:
   lathe('solid pull rosette',x,zz,[(.269,.014),(.273,.018),(.280,.017),(.284,.011)],3,'y',10)
   lathe('bail pin',x,zz,[(.281,.007),(.291,.0065)],3,'y',10)
  coords=[]
  for j in range(13):
   t=j/12;x=sx-.047+.094*t
   coords.append((x,.2916+.0017*math.sin(math.pi*t),zz-.034*math.sin(math.pi*t)))
  tube('cast hanging bail',coords,.0068,3,8)
# Feet: turned tapered profiles with bead and collars.
for x in [-.48,.48]:
 for y in [-.165,.165]:
  lathe('turned old timber foot',x,y,[(0,.033),(.008,.038),(.018,.038),(.028,.026),(.056,.026),(.078,.039),(.09,.042),(.108,.038)],1,sides=14)
# Real profiled top assembly. Full plateau supports existing decoration.
box('under top ogee mold',(0,0,.881),(1.192,.535,.035),1,'x',.013)
box('top rounded edge molding',(0,0,.912),(1.25,.55,.036),0,'x',.009)
box('flat veneer tabletop',(0,0,.93725),(1.25,.55,.0305),2,'x',.009)
# UV assign each part in its own local normalized frame using dominant face.
for o,tile,grain in parts:
 m=o.data
 while m.uv_layers: m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
 mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
 ox=(tile%2)*.5;oy=(1-tile//2)*.5
 for p in m.polygons:
  axis=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=axis]
  # Map material's grain along longer or specified axis; on front vertical stiles wood runs vertically.
  u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
  for li in p.loop_indices:
   co=world[m.loops[li].vertex_index]
   uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
   uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix all geometry axis bounds to old asset's full footprint.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='AuthoredDrawerChest'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='AuthoredDrawerChest'
# preserve original exact collision/surface bounds, including handle extents.
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.625,-.275,0];hi=[.625,.300281167,.9525]
for v in m.vertices:
 for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
# Explicitly triangulate to prevent FBX auto-tessellation issues.
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
