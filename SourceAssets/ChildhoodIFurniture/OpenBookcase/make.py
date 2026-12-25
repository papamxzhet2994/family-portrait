"""Open four-bay walnut bookcase. Z-up, +Y front; authentic profiled solid joints."""
import bpy, math, sys, random
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
M='FPR_OpenBookcase'
mat=bpy.data.materials.new(M);mat.use_nodes=True
nodes=mat.node_tree.nodes; bs=nodes.get('Principled BSDF')
tex=nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'BookcaseAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value=.63
parts=[]
def finish(o,n,tile,grain):
 o.name=n; o.data.materials.append(mat);parts.append((o,tile,grain)); return o
def mesh(name,verts,faces,tile,grain='x',bevel=0,seg=3,weighted=True):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('eased joinery','BEVEL');mod.width=bevel;mod.segments=seg;mod.limit_method='ANGLE';mod.affect='EDGES'
  bpy.ops.object.modifier_apply(modifier=mod.name)
 if weighted:
  mod=o.modifiers.new('broad flat board normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.select_set(False)
 return finish(o,name,tile,grain)
def box(n,lo,hi,tile=1,g='z',b=.003,s=3):
 x,y,z=lo;X,Y,Z=hi
 v=[(x,y,z),(X,y,z),(X,Y,z),(x,Y,z),(x,y,Z),(X,y,Z),(X,Y,Z),(x,Y,Z)]
 f=[(3,2,1,0),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)]
 return mesh(n,v,f,tile,g,b,s)
def rounded_loop(xmin,xmax,ymin,ymax,z,r=.012,N=5):
 pts=[]
 for cx,cy,a0 in ((xmax-r,ymin+r,-90),(xmax-r,ymax-r,0),(xmin+r,ymax-r,90),(xmin+r,ymin+r,180)):
  for k in range(N+1):
   a=math.radians(a0+90*k/N);pts.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
 return pts
def molding(name,rings,tile,grain='x'):
 # Genuine perimeter profiles terminate in a closed level surface;
 # rounded corners follow the shaped edge at all altitudes.
 verts=[]
 for xlo,xhi,ylo,yhi,z,r in rings:verts.extend(rounded_loop(xlo,xhi,ylo,yhi,z,r))
 K=len(verts)//len(rings);faces=[]
 for j in range(len(rings)-1):
  for k in range(K):
   a=j*K+k;b=j*K+(k+1)%K
   faces.append((a,b,b+K,a+K))
 faces.extend([tuple(reversed(range(K))),tuple((len(rings)-1)*K+k for k in range(K))])
 return mesh(name,verts,faces,tile,grain,weighted=True)
def extrude_xz(name,path,y0,y1,tile,g='z',b=.0025):
 # profile goes counter-clockwise in x/z (normal points -Y).
 v=[(x,y0,z) for x,z in path]+[(x,y1,z) for x,z in path];N=len(path)
 f=[tuple(range(N)),tuple(reversed(range(N,2*N)))]
 f.extend((i,i+N,(i+1)%N+N,(i+1)%N) for i in range(N))
 return mesh(name,v,f,tile,g,b,2)
def side_stile(sign):
 # A gently inset, hand-planed leading edge; slight step near crown.
 # Old envelope is ±0.5035 wide, front-most positive Y +.160.
 pts=[]
 levels=((.035,.030),(.063,.036),(.12,.032),(.22,.025),(.43,.025),(.79,.026),(1.15,.027),(1.57,.026),(1.70,.031),(1.76,.036))
 for z,w in levels: pts.append((.478+w*.58,z))
 pts=[(.447,.035)]+pts+[(.447,1.76)]
 # mirror, keep consistent winding
 pts=[(x*sign,z) for x,z in pts]
 if sign<0:pts.reverse()
 extrude_xz('shaped front stile',pts,.104,.149,1,'z',.003)
# Genuine side boards. Their insets, outer lip and joints all have geometry.
for s in [-1,1]:
 x0,x1=sorted((s*.4465,s*.487))
 box('side walnut plank',(x0,-.153,.055),(x1,.126,1.760),1,'z',.007,3)
 # The visible outside panel is recessed relative to its slim surrounding frame.
 innerlo,innerhi=sorted((s*.487,s*.4935))
 box('side veneered field',(innerlo,-.121,.163),(innerhi,.086,1.671),2,'z',.0025,2)
 for ylo,yhi in [(-.153,-.120),(.087,.132)]:
  lo,hi=sorted((s*.482,s*.5035))
  box('standing side edge molding',(lo,ylo,.065),(hi,yhi,1.760),1,'z',.005,3)
 for zlo,zhi in [(.092,.15),(1.681,1.741)]:
  lo,hi=sorted((s*.484,s*.5035))
  box('cross-grained frame rail',(lo,-.119,zlo),(hi,.087,zhi),3,'x',.004,2)
 side_stile(s)
 # floor-support pieces end at old floor contact
 lo,hi=sorted((s*.440,s*.493))
 box('recessed rear timber foot',(lo,-.150,0),(hi,-.100,.083),1,'z',.006,3)
 # Broad framed, curved bracket feet rather than exposed straight board ends.
 # Front projection remains within the legacy +.160 envelope.
 foot=[(.365,0),(.476,0),(.493,.008),(.499,.022),(.495,.067),
       (.486,.099),(.443,.109),(.435,.081),(.416,.052),(.389,.028)]
 foot=[(x*s,z) for x,z in foot]
 if s<0:foot.reverse()
 extrude_xz('shaped timber bracket foot',foot,.080,.151,1,'z',.004)
# Backing with narrow visible fitted-board seams; backmost .1635 matches legacy.
for i in range(4):
 x0=-.477+i*.2385
 x1=x0+.2378
 box('recessed oak backboard',(x0,-.1635,.051),(x1,-.1385,1.778),2,'z',.002,2)
# Each shelf's entire original support top stays absolutely horizontal.
# Exposed edge rounds/triple profile form a worn real slab, not a primitive bar.
for j,h in enumerate([.099,.484,.894,1.334]):
 z=h-.048
 molding('old shelf slab',[
 (-.482,.482,-.158,.148,z,.012),
 (-.490,.490,-.160,.157,z+.006,.013),
 (-.490,.490,-.160,.160,z+.016,.014),
 (-.486,.486,-.159,.158,z+.022,.014),
 (-.481,.481,-.158,.152,z+.030,.012),
 (-.488,.488,-.160,.160,z+.039,.014),
 (-.482,.482,-.156,.155,h,.012)],0,'x')
 # Small genuine support ledges behind the stiles: no added clutter on shelves.
 for s in [-1,1]:
  lo,hi=sorted((s*.425,s*.448))
  box('joint support cleat',(lo,-.136,z-.012),(hi,.109,z+.002),1,'z',.004,2)
# Plinth follows a gently scalloped opening beneath the lowest shelf.
# This gives the base a shaped silhouette, while the shelf plane remains fixed.
# Concave lower arch recess with real standing edge profiles at the feet.
path=[(-.481,.019),(-.385,.019),(-.36,.037),(-.33,.052),(-.28,.063),
      (-.18,.069),(0,.072),(.18,.069),(.28,.063),(.33,.052),(.36,.037),
      (.385,.019),(.481,.019),(.481,.087),(-.481,.087)]
extrude_xz('arched recessed plinth fascia',path,.091,.133,1,'x',.004)
# Softly rounded continuous front band and darker recessed footing below.
molding('raised plinth front band',[
 (-.488,.488,-.158,.148,.073,.013),
 (-.494,.494,-.160,.155,.079,.014),
 (-.490,.490,-.158,.158,.084,.015),
 (-.484,.484,-.157,.151,.091,.014)],3,'x')
# The broad bowed front fascia is a real solid routed timber piece. Its
# arched lower edge is visible from the elevated camera; no roof clutter.
fascia=[(-.488,1.677),(-.440,1.681),(-.390,1.701),(-.332,1.717),
        (-.265,1.730),(-.185,1.739),(-.095,1.744),(0,1.746),
        (.095,1.744),(.185,1.739),(.265,1.730),(.332,1.717),
        (.390,1.701),(.440,1.681),(.488,1.677),
        (.488,1.777),(-.488,1.777)]
extrude_xz('bowed crown apron',fascia,.119,.157,1,'x',.004)
# Broad layered cornice with flat 1.804 plateau. Darker carved cove, narrow lip.
molding('crown lower cove',[
 (-.482,.482,-.153,.136,1.735,.015),
 (-.485,.485,-.154,.140,1.745,.015),
 (-.493,.493,-.156,.145,1.753,.016),
 (-.500,.500,-.160,.152,1.762,.018),
 (-.5035,.5035,-.160,.160,1.773,.018),
 (-.497,.497,-.158,.156,1.782,.016)],1,'x')
molding('rounded crown cap',[
 (-.498,.498,-.159,.155,1.778,.017),
 (-.5035,.5035,-.160,.160,1.784,.018),
 (-.5035,.5035,-.160,.160,1.792,.018),
 (-.497,.497,-.156,.155,1.804,.013)],0,'x')
# UV projection is part-specific, deterministic, and keeps directional wood grain.
rng=random.Random(6521)
for idx,(o,tile,grain) in enumerate(parts):
 m=o.data;uv=m.uv_layers.new(name='SurfaceUV');V=[v.co.copy() for v in m.vertices]
 lo=[min(v[k] for v in V) for k in range(3)];hi=[max(v[k] for v in V) for k in range(3)]
 ox=(tile%2)*.5;oy=(1-tile//2)*.5
 for p in m.polygons:
  axis=max(range(3),key=lambda k:abs(p.normal[k]));aa=[k for k in range(3) if k!=axis]
  ga={'x':0,'y':1,'z':2}[grain]
  u=ga if ga in aa else max(aa,key=lambda k:hi[k]-lo[k]);v=next(k for k in aa if k!=u)
  for j in p.loop_indices:
   co=V[m.loops[j].vertex_index]
   # Offset small boards within one tile to avoid duplicated visible grain.
   uu=(co[u]-lo[u])/max(1e-8,hi[u]-lo[u]); vv=(co[v]-lo[v])/max(1e-8,hi[v]-lo[v])
   us=max(.14,min(.95,(hi[u]-lo[u])/.88));vs=max(.16,min(.95,(hi[v]-lo[v])/.48))
   shift=(idx*.197)%1
   uv.data[j].uv=(ox+.007+.486*((1-us)*shift+us*uu),
                  oy+.007+.486*((1-vs)*(1-shift)+vs*vv))
# One mesh, one material, no collider or scripts. Legacy gameplay anchors untouched.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_OpenBookcase_Authored';o.data.name=o.name
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mod=o.modifiers.new('explicit triangles','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
lo=[min(v.co[k] for v in m.vertices) for k in range(3)]
hi=[max(v.co[k] for v in m.vertices) for k in range(3)]
print('Authored AABB',lo,hi,'triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
assert max(abs(a-b) for a,b in zip(lo,[-.5035,-.1635,0]))<1e-5
assert max(abs(a-b) for a,b in zip(hi,[.5035,.160,1.804]))<1e-5
assert min(t.area for t in m.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
