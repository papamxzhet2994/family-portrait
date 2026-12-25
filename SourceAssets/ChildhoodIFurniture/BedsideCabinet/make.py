"""Blender 4.3: bedside cupboard with single drawer. Z up/+Y front, original exact footprint."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_BedsideCabinet'); mat.use_nodes=True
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
  bevel=min(bevel,min(dimensions)*.38)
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
# Dark walnut cabinet carcass, separate boards and joinery.
for sign in [-1,1]:
 x=sign*.245
 box('side board',(x,.004,.397),(.044,.426,.541),1,'z',.008)
 box('side inset veneer',(sign*.267,-.006,.399),(.014,.330,.420),0,'z',.007)
 for yy in [-.185,.169]:
  box('side stile',(sign*.275,yy,.397),(.022,.035,.492),1,'z',.005)
 for zz in [.171,.625]:
  box('side rail',(sign*.275,-.009,zz),(.021,.321,.036),1,'x',.004)
box('back timber',(0,-.209,.394),(.472,.026,.538),1,'z',.004)
box('back of door recess',(0,.176,.392),(.451,.027,.529),1,'z',.004)
box('bottom board',(0,.004,.161),(.50,.422,.045),1,'x',.009)
box('plinth relief lip',(0,.003,.138),(.55,.45,.029),1,'x',.008)
for sign in [-1,1]:
 box('carved front stile',(sign*.249,.216,.405),(.044,.045,.516),1,'z',.007)
for zz in [.207,.498,.658]:
 box('recessed junction rail',(0,.219,zz),(.463,.035,.032),1,'x',.004)
# Drawer sits above square hinged cupboard, centered bail and offset thumb pull.
box('drawer closed',(0,.23,.581),(.455,.044,.136),1,'x',.007)
box('raised drawer veneer',(0,.252,.581),(.430,.020,.112),0,'x',.007)
for sign in [-1,1]:
 box('drawer long bead',(0,.262,.581+sign*.046),(.407,.010,.011),1,'x',.004)
 box('drawer corner bead',(sign*.201,.262,.581),(.012,.010,.085),1,'z',.004)
# Frame around recessed vertical door panel. All components shut, real gaps.
box('door substrate',(0,.23,.354),(.451,.044,.250),1,'z',.007)
box('door raised field',(0,.255,.354),(.338,.012,.175),0,'z',.008)
for sign in [-1,1]:
 box('door sculpted long stile',(sign*.194,.254,.354),(.048,.025,.225),0,'z',.008)
 box('door sculpted top and bottom rails',(0,.254,.354+sign*.100),(.367,.025,.041),0,'x',.008)
# Two visible hinge barrels on the opposite side to original offset pull.
for zz in [.272,.435]:
 box('small hinge plate',( .218,.269,zz),(.022,.006,.035),3,'z',.003)
 lathe('hinge pin',.222,.271,[(zz-.022,.0045),(zz+.022,.0045)],3,'z',12)
# Oval escutcheon and aged drop bail handles, drawer long, cupboard short.
for sx,zz,half in [(0,.581,.075),(-.143,.374,.031)]:
 for xx in [sx-half,sx+half]:
  lathe('burnished brass rose',xx,zz,[(.269,.010),(.273,.013),(.277,.010),(.279,.008)],3,'y',12)
  lathe('handle hinge stud',xx,zz,[(.278,.005),(.284,.005)],3,'y',10)
 coords=[]
 for j in range(13):
  t=j/12;coords.append((sx-half+2*half*t,.2835+.0018*math.sin(math.pi*t),zz-(.023 if zz>.5 else .017)*math.sin(math.pi*t)))
 tube('aged drop bail handle',coords,.0048,3,8)
# Four solid tapered block legs with beveled shoulder and small toe detail.
for x in [-.205,.205]:
 for y in [-.147,.147]:
  lathe('small turned furniture foot',x,y,[(0,.023),(.012,.026),(.026,.028),(.039,.023),(.077,.023),(.095,.031),(.123,.035),(.138,.032)],1,'z',10)
# Full original top plateau: layered edge profile with soft, restrained bevel.
box('under top bead',(0,0,.667),(.55,.46,.028),1,'x',.010)
box('top broad timber',(0,0,.692),(.58,.49,.038),2,'x',.011)
box('flat top veneer',(0,0,.711),(.568,.478,.014),2,'x',.005)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='AuthoredBedsideCabinet'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='AuthoredBedsideCabinet'
# preserve original exact collision/surface bounds, including handle extents.
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.29,-.245,0];hi=[.29,.2893,.718]
for v in m.vertices:
 for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
# Explicitly triangulate to prevent FBX auto-tessellation issues.
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
