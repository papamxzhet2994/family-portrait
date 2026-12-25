"""Blender 4.3 | original vintage wall coat rack, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.2365m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_WallCoatRack');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'RackAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'RackSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,name,tile,grain='x'):
    o.name=name;o.data.materials.clear();o.data.materials.append(mat);parts.append((o,tile,grain));return o
def mesh(name,verts,faces,tile,grain='x',smooth=False):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
    for p in m.polygons:p.use_smooth=smooth and len(p.vertices)==4
    return finish(o,name,tile,grain)
def box(name,loc,dimensions,tile,grain='x',bevel=.004,segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('cut and softened edges','BEVEL');mod.width=bevel;mod.segments=segments;mod.limit_method='ANGLE';mod.affect='EDGES'
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('weighted varnished panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,name,tile,grain)
def roundrect(w,h,r,steps=6):
    pts=[];r=min(r,w/2-.0001,h/2-.0001)
    for sx,sy,a0 in [(1,1,0),(-1,1,math.pi/2),(-1,-1,math.pi),(1,-1,3*math.pi/2)]:
        cx=sx*(w/2-r);cy=sy*(h/2-r)
        for i in range(steps+1):
            a=a0+(math.pi/2)*i/steps;pts.append((cx+r*math.cos(a),cy+r*math.sin(a)))
    return pts
def molding(name,center,profiles,tile,axis='z',grain='x',steps=5,arch=False):
    # profiles are (depth along axis, width, second extent, corner radius)
    # axis=z for tabletop and feet collars, axis=y for door & drawers, axis=x for side panels.
    verts=[];f=[]
    for dep,w,h,r in profiles:
        for u,v in roundrect(w,h,r,steps):
            # mild arch in the upper shoulder of the tall door panel; still entirely inside door.
            if arch and v>0: v -= .023*((u/(w/2))**2)*(v/(h/2))**3
            if axis=='z':pos=(u,v,dep)
            elif axis=='y':pos=(u,dep,v)
            else:pos=(dep,u,v)
            verts.append(tuple(center[i]+pos[i] for i in range(3)))
    ring=len(verts)//len(profiles)
    for j in range(len(profiles)-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring; f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple((len(profiles)-1)*ring+i for i in range(ring))])
    return mesh(name,verts,f,tile,grain,False)
# Profiled backboard, old wall-plane depth, all five hook centers unchanged.
molding('oak backboard',(0,0,.10),[(-.033,.980,.180,.016),(-.012,.980,.180,.016),(.011,.970,.172,.016),(.024,.952,.161,.014),(.033,.940,.148,.014)],1,'y','x')
molding('raised oak facing',(0,.028,.10),[(-.004,.923,.142,.014),(.001,.923,.142,.014),(.006,.905,.128,.012)],0,'y')
# Hat shelf, genuine chamfered rolled edge. Full level top, same original footprint.
molding('shelf bottom profile',(0,.082,0),[(.1935,.960,.217,.022),(.202,.990,.225,.022),(.210,1.018,.231,.028)],1)
molding('shelf eased front edge',(0,.082,0),[(.209,1.015,.229,.026),(.216,1.030,.235,.026),(.228,1.030,.235,.026),(.234,1.022,.231,.024),(.2365,1.016,.226,.023)],0)
# Supporting corbels: softly shaped solid wood bracket under each shelf end.
for x in [-.452,.452]:
    yz=[(.027,.085),(.040,.085),(.058,.096),(.071,.121),(.091,.146),(.113,.167),(.142,.190),(.168,.198),(.173,.202),(.033,.202)]
    verts=[(x+dx,y,z) for dx in [-.018,.018] for y,z in yz];n=len(yz)
    f=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    f.extend([tuple(reversed(range(n))),tuple(n+i for i in range(n))])
    o=mesh('shaped shelf corbel',verts,f,1,'z')
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    mod=o.modifiers.new('soft carved edges','BEVEL');mod.width=.003;mod.segments=3;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
# Open, solid forged hooks with a rising toe and cast oval escutcheons.
def tube(name,coords,radii,sides=12):
    verts=[];faces=[]
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((1,0,0))); n=(n if n.length>.01 else t.cross(Vector((0,0,1)))).normalized();b=t.cross(n).normalized()
        for j in range(sides):
            a=math.tau*j/sides;verts.append(pt+radii[i]*(n*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(sides):
            a=i*sides+j;c=i*sides+(j+1)%sides;faces.append((a,c,c+sides,a+sides))
    faces.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
    return mesh(name,verts,faces,3,'x',True)
def bez(a,b,c,d,t):
    return (1-t)**3*Vector(a)+3*(1-t)**2*t*Vector(b)+3*(1-t)*t*t*Vector(c)+t**3*Vector(d)
for i,x in enumerate([-.38733,-.19433,-.00133,.19167,.38467]):
    molding('pressed metal oval backplate',(x,.032,.109),[(0,.046,.086,.022),(.006,.046,.086,.022),(.008,.042,.080,.020),(.010,.036,.076,.018)],2,'y','z',steps=4)
    for z in [.142,.077]:
        molding('aged domed screw',(x,.042,z),[(0,.012,.012,.005),(.002,.012,.012,.005),(.0035,.009,.009,.004)],3,'y','x',steps=3)
    tilt=[-.001,.002,0,-.002,.001][i]
    segs=[((x,.039,.127),(x,.055,.117),(x,.043,.065),(x,.080,.050)),
          ((x,.080,.050),(x,.097,.038),(x+tilt,.137,.051),(x+tilt,.135,.087)),
          ((x+tilt,.135,.087),(x+tilt,.135,.098),(x+tilt,.128,.104),(x+tilt,.122,.106))]
    coords=[]
    for j,(a,b,c,d) in enumerate(segs):
        for k in range(10 if j<2 else 11):
            coords.append(bez(a,b,c,d,k/10))
    radii=[]
    for j in range(len(coords)):
        t=j/(len(coords)-1)
        radii.append(.0105-.004*t+.0032*math.exp(-((t-.97)/.11)**2))
    tube('curled cast coat hook '+str(i),coords,radii,10)
    # The smooth rounded finial is integral with the old small hook silhouette.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=1,location=coords[-1])
    o=bpy.context.object;o.scale=(.0105,.0105,.0105);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for p in o.data.polygons:p.use_smooth=True
    finish(o,'rounded coat hook finial',3,'x')
# Two wood plugs where the rack bolts onto the wall.
for x in [-.475,.475]:
    molding('wood mounting plug',(x,.025,.115),[(0,.022,.022,.010),(.009,.022,.022,.010),(.011,.018,.018,.008)],0,'y')
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_WallCoatRack'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_WallCoatRack'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.515,-.0355,.01];hi=[.515,.1995,.2365]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
