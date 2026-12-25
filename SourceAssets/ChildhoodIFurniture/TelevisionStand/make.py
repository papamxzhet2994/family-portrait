"""Blender 4.3 source: vintage open TV console with solid profiled tops,
sculpted ventilated side cheeks, shaped apron and tapered turned feet.
Coordinates: +Y front, Z up. Exact legacy fit and support heights."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
o_dir=Path(sys.argv[sys.argv.index('--')+1]);o_dir.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_TelevisionStand');m.use_nodes=True
nodes=m.node_tree.nodes;im=nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(o_dir/'ConsoleAlbedo.png'))
m.node_tree.links.new(im.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
nodes.get('Principled BSDF').inputs['Roughness'].default_value=.60
objects=[]
# Tile IDs 0 honey tabletop, 1 smoked walnut, 2 medium walnut, 3 aged brass.
def finish(o,name,tile,grain='x',ftiles=None):
 o.name=name;o.data.materials.clear();o.data.materials.append(m)
 objects.append((o,tile,grain,ftiles))
 return o
def mesh(name,v,f,tile,grain='x',ftiles=None,bevel=0,weighted=False):
 d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update()
 o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
 if bevel:
  bpy.context.view_layer.objects.active=o
  b=o.modifiers.new('Hand eased timber edge','BEVEL');b.width=bevel;b.segments=3;b.limit_method='ANGLE';b.angle_limit=.28;b.affect='EDGES'
  bpy.ops.object.modifier_apply(modifier=b.name)
 if weighted:
  bpy.context.view_layer.objects.active=o
  n=o.modifiers.new('panel weighted normals','WEIGHTED_NORMAL');n.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=n.name)
 return finish(o,name,tile,grain,ftiles)
def rr(cx,cy,hx,hy,r,n=5):
 pts=[]
 # each corner starts at side tangent; ordered CCW
 for a,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
  xx=cx+sx*(hx-r);yy=cy+sy*(hy-r)
  for i in range(n):
   th=a*math.pi/2+(math.pi/2)*i/(n-1)
   pts.append((xx+r*math.cos(th),yy+r*math.sin(th)))
 return pts
def rim_layer(name,rings,center_y=-.010):
 v=[];f=[];tile_by_face=[]
 n=20
 # ring (z, hx,hy,r,tile); cap full support plane preserved
 for z,hx,hy,r,t in rings:
  v.extend([(x,y,z) for x,y in rr(0,center_y,hx,hy,r,5)])
 for k in range(len(rings)-1):
  for i in range(n):
   a=k*n+i;b=k*n+(i+1)%n;f.append((a,b,b+n,a+n));tile_by_face.append(rings[k][4])
 f.append(tuple(reversed(range(n))));tile_by_face.append(1)
 f.append(tuple((len(rings)-1)*n+i for i in range(n)));tile_by_face.append(rings[-1][4])
 o=mesh(name,v,f,1,'x',tile_by_face)
 # side bevels stay smooth in the round molding; broad cap faces stay flat
 for p in o.data.polygons:p.use_smooth=len(p.vertices)==4 and (p.index%n) not in (4,9,14,19)
 return o
# Layered soft ogee profile: top's widest ring equals legacy exact width/depth,
# with a full flat plateau (no lip) at existing CRT's contact height.
rim_layer('FP_Upper solid walnut top',[
 (.432,.408,.244,.017,1),(.438,.414,.250,.018,1),
 (.446,.423,.259,.023,2),(.453,.426,.261,.024,1),
 (.460,.426,.261,.024,1),(.468,.423,.258,.026,2),
 (.478,.430,.265,.027,2),(.510,.430,.265,.027,0),
 (.521,.426,.261,.025,0),(.528,.418,.253,.022,0)])
# Continuous open lower shelf top: stereo speaker and pocket radio own transforms.
rim_layer('FP_Lower shelving profile',[
 (.208,.401,.236,.014,1),(.213,.408,.245,.018,1),
 (.221,.416,.249,.018,2),(.229,.420,.250,.020,2),
 (.246,.420,.250,.020,1),(.255,.416,.247,.020,1),
 (.263,.420,.250,.020,2),(.270,.420,.250,.020,0),
 (.276,.410,.240,.018,0)])
# Solid side cheeks with softly cut-out handle-style ventilation slots.
# Wall-thickness real through-hole; no hidden faces spanning the slots.
for s in (-1,1):
 ext=rr(-.011,.353,.229,.090,.030,7)
 inner=rr(-.014,.355,.141,.032,.030,7)
 # Slightly bowed end at front below lip, matching hand-machined older wood.
 n=len(ext)
 v=[(s*x,y,z) for x in (.366,.414) for arr in (ext,inner) for y,z in arr]
 f=[]
 for i in range(n):
  j=(i+1)%n
  fs=[(i,i+n,j+n,j),(i+2*n,j+2*n,j+3*n,i+3*n),
      (i,j,j+2*n,i+2*n),(i+n,i+3*n,j+3*n,j+n)]
  f.extend([tuple(reversed(p)) if s<0 else p for p in fs])
 o=mesh('FP_Ventilated side cheek L' if s<0 else 'FP_Ventilated side cheek R',v,f,1,'z',bevel=.004,weighted=True)
# Small crossrail recessed along rear, just below top; no obstruction on lower shelf.
def softbox(name,loc,dimensions,tile,grain='x',bevel=.006):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 b=o.modifiers.new('Eased edge','BEVEL');b.width=bevel;b.segments=3;b.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=b.name)
 return finish(o,name,tile,grain)
softbox('FP_Recessed rear stretcher',(0,-.224,.420),(.746,.034,.044),1,'x',.006)
# Scalloped timber front apron supports the low shelf, easing into legs.
def apron(front):
 # curved lower edge: deepest at the leg shoulders, rising gently toward centre.
 outline=[]
 for i in range(33):
  xx=-.376+.752*i/32
  zz=.173+.024*(1-abs(xx/.376)**2)
  outline.append((xx,zz))
 outline += [(.376,.231),(-.376,.231)]
 v=[(x,yy,z) for yy in (front-.012,front+.012) for x,z in outline];n=len(outline)
 f=[tuple(reversed(range(n))),tuple(n+i for i in range(n))]
 for i in range(n):
  j=(i+1)%n;f.append((i,j,n+j,n+i))
 return mesh('FP_Curved lower apron',v,f,1,'x',bevel=.004,weighted=True)
apron(.181);apron(-.193)
# 4 turned, subtly canted supporting feet with a heavy base shoulder and brass ferules.
def foot(sx,sy):
 rings=[(0,.026,3),(.008,.028,3),(.024,.028,3),(.028,.026,1),
        (.038,.026,2),(.052,.031,2),(.077,.032,2),(.108,.033,2),
        (.151,.037,2),(.175,.041,1),(.190,.042,1),(.198,.040,2),
        (.215,.036,2),(.231,.036,1)]
 N=16;v=[];f=[];tiles=[]
 for z,r,t in rings:
  # Old two pegs canted only 1.4 cm, all inside legacy footprint and same contact plane.
  x=sx*(.347-.013*z/.231);y=sy*(.185-.010*z/.231)
  for i in range(N):
   a=math.tau*i/N;v.append((x+r*math.cos(a),y+r*math.sin(a),z))
 for k in range(len(rings)-1):
  for i in range(N):
   a=k*N+i;b=k*N+(i+1)%N;f.append((a,b,b+N,a+N));tiles.append(rings[k][2])
 f += [tuple(reversed(range(N))),tuple((len(rings)-1)*N+i for i in range(N))];tiles +=[3,1]
 o=mesh('FP_Lathed timber leg',v,f,1,'z',tiles)
 for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
for sx in [-1,1]:
 for sy in [-1,1]:foot(sx,sy)
# Dark bronze pin-head covers on the exterior sides. Not ornamental clutter:
# these are the visible through-fasteners holding the two tier assembly.
def fastener(s,y,z):
 N=12
 prof=[(.414,.007),(.416,.009),(.419,.009),(.421,.0058)]
 v=[(s*xx,y+r*math.cos(math.tau*j/N),z+r*math.sin(math.tau*j/N)) for xx,r in prof for j in range(N)]
 f=[]
 for k in range(len(prof)-1):
  for j in range(N):
   a=k*N+j;b=k*N+(j+1)%N;f.append((a,b,b+N,a+N))
 f +=[tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]
 if s<0:f=[tuple(reversed(p)) for p in f]
 o=mesh('FP_Brass through fastener',v,f,3,'z')
 for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
for s in [-1,1]:
 for yy in [-.179,.162]:
  for zz in [.293,.413]:fastener(s,yy,zz)
# Atlas projection. Grain stays consistent per piece, in meters across broader
# panel faces, and lengthwise on vertical structural components.
for o,tile,grain,ft in objects:
 d=o.data;d.update()
 while d.uv_layers:d.uv_layers.remove(d.uv_layers[0])
 uv=d.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in d.vertices]
 mn=[min(v[k] for v in world) for k in range(3)];mx=[max(v[k] for v in world) for k in range(3)]
 for p in d.polygons:
  tex=ft[p.index] if ft else tile
  ax=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=ax]
  u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));vv=next(k for k in axes if k!=u)
  for li in p.loop_indices:
   co=world[d.loops[li].vertex_index]
   a=(co[u]-mn[u])/max(mx[u]-mn[u],1e-8);b=(co[vv]-mn[vv])/max(mx[vv]-mn[vv],1e-8)
   ox=(tex%2)*.5;oy=(1-tex//2)*.5
   uv.data[li].uv=(ox+.009+.482*a,oy+.009+.482*b)
# one renderer, one packed material atlas, preserve original dimensions exactly.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_,_ in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0][0];bpy.ops.object.join();o=bpy.context.object
o.name='FP_TelevisionStand';o.data.name='FP_TelevisionStand'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Ensure exterior normals consistent despite left/right mirrored components.
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
# Mesh bounds must exactly reproduce original FBX and tabletop and shelf heights.
d=o.data
lo=[min(v.co[k] for v in d.vertices) for k in range(3)];hi=[max(v.co[k] for v in d.vertices) for k in range(3)]
print('bounds',lo,hi)
for actual,expected in zip(lo+hi,[-.430,-.275,0,.430,.255,.528]):assert abs(actual-expected)<1e-6
t=o.modifiers.new('Unity triangulation','TRIANGULATE');t.ngon_method='BEAUTY';t.quad_method='BEAUTY';t.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=t.name);d=o.data;d.calc_loop_triangles()
assert min(t.area for t in d.loop_triangles)>1e-12
print('triangles',len(d.loop_triangles),'minArea',min(t.area for t in d.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(o_dir/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
