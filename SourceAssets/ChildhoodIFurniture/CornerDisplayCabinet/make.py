"""Blender 4.3 | original asymmetric corner display cabinet, legacy bounds preserved.
+Y is the cabinet front; top is level at z=1.930m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_CornerDisplayCabinet_Wood');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WalnutAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'WalnutSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Cabinet is a trapezoid, NOT a rectangular bookcase: left side recedes from
# front-left -.230/.160 to back-left -.450/-.210. Upper case glazed only;
# lower solid panel door, raised shelf rims and traditional hardware.
# Cornice and plinth profiles follow the asymmetric original footprint.
def outline(scale):
    # softened corners, mix short interpolated points with a true bevelled silhouette;
    # all profiles share this eight-point clipped trapezoid.
    poly=[(-.45,-.21),(.4505,-.21),(.4505,.160),(-.230,.160)]
    cx=.0;cy=-.025
    pp=[(cx+(x-cx)*scale,cy+(y-cy)*scale) for x,y in poly]
    o=[]
    for i,p in enumerate(pp):
        prev=Vector(pp[(i-1)%4]);cur=Vector(p);nxt=Vector(pp[(i+1)%4])
        for q in [cur.lerp(prev,.024),cur,cur.lerp(nxt,.024)]:o.append(tuple(q))
    return o
def trapezoid(name,prof,tile,grain='x'):
    verts=[];f=[];N=12
    for z,scale in prof:verts.extend((x,y,z) for x,y in outline(scale))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,verts,f,tile,grain,False)
# Dark case back and the full-height right side; raised border and field relief
# define visible side grain and real timber joins.
box('vertical backing board',(0,-.191,1.003),(.863,.035,1.815),1,'z',.005,3)
box('right solid return',(.425,-.023,1.003),(.039,.344,1.814),1,'z',.006,3)
for sy in [-1,1]:
    box('right side edge stile',(.439,sy*.131,1.008),(.023,.043,1.78),0,'z',.006,3)
molding('raised right lower inset',(.443,-.020,.402),[(-.010,.267,.563,.021),(.003,.267,.563,.021),(.010,.245,.538,.018)],0,'x','z')
molding('raised right upper inset',(.443,-.020,1.337),[(-.010,.267,.977,.030),(.003,.267,.977,.030),(.010,.243,.947,.027)],0,'x','z')
# Left sloped wall has a solid base, then a glass upper return held in the same timber frame.
# Profile is explicitly aimed along the slanted edge.
def slanted(name,center,dims,tile,grain='z',bevel=.004):
    # tangent along original left diagonal from back to front; local X follows diagonal.
    o=box(name,center,dims,tile,grain,bevel,3)
    o.rotation_euler.z=math.atan2(.370,.220)
    return o
slanted('angled lower solid return',(-.331,-.026,.410),(.425,.039,.614),1,'x')
# Rear and front-left posts of angled bay.
for x,y in [(-.430,-.178),(-.226,.141)]:
    molding('turned edge upright',(x,y,0),[(.045,.042,.043,.008),(.062,.051,.052,.010),(.110,.049,.052,.009),(.755,.042,.043,.009),(.795,.051,.052,.011),(.837,.040,.043,.009),(1.835,.042,.043,.009),(1.889,.052,.052,.010),(1.915,.047,.048,.009)],1,'z','z',steps=5)
# Plinth and substantial top crown; physical eased curves, not decorative trim decals.
trapezoid('raised toe kick',[(.030,.914),(.044,.938),(.055,.949),(.069,.949),(.080,.969)],1)
trapezoid('profiled lower base',[(.070,.951),(.081,.980),(.090,1),(.101,1),(.111,.980),(.120,.963)],0)
# Original shelf tops remain .8 / 1.2 / 1.56, with thin eased visible nosings.
for i,zz in enumerate([.8,1.2,1.56]):
    trapezoid('solid worn shelf '+str(i),[(zz-.046,.932),(zz-.035,.971),(zz-.026,.989),(zz-.011,.989),(zz-.003,.974),(zz,.963)],0)
trapezoid('top crown and fitted cover',[(1.857,.955),(1.868,.965),(1.881,.984),(1.891,1),(1.906,1),(1.919,.988),(1.930,.969)],0)
# Cabinet lower front door: traditional routed panel in a recessed frame,
# slightly arched upper shoulder and old varnish variation; matching front plane.
for x in [-.212,.408]:
    molding('front lower stile',(x,.147,.445),[(-.012,.055,.673,.008),(.005,.055,.673,.008),(.014,.046,.663,.008)],1,'y','z')
for zz in [.140,.756]:
    box('front lower cross rail',(.097,.149,zz),(.579,.035,.043),1,'x',.006)
molding('lower solid door',(.098,.161,.448),[(-.009,.566,.574,.017),(.007,.566,.574,.017),(.016,.551,.557,.015),(.021,.538,.544,.014)],0,'y','z')
molding('raised tiered walnut lower door frame',(.098,.174,.448),[(-.006,.513,.519,.019),(.008,.513,.519,.019),(.014,.489,.496,.018),(.017,.472,.479,.017)],1,'y','z')
molding('arched figured lower door field',(.098,.185,.448),[(-.004,.430,.426,.037),(.002,.430,.426,.037),(.007,.410,.404,.034),(.010,.394,.387,.030)],2,'y','z',arch=True)
# Three-dimensional upper glazed doors, each a fitted rail frame.
for cx in [-.057,.254]:
    for x in [cx-.133,cx+.133]:
        molding('upper glazed door stile',(x,.160,1.335),[(-.014,.042,.982,.010),(.001,.043,.982,.010),(.013,.036,.970,.008)],0,'y','z')
    for zz in [.866,1.804]:
        molding('upper glazed door rail',(cx,.160,zz),[(-.016,.303,.055,.012),(.007,.303,.057,.012),(.014,.290,.046,.010)],0,'y','x')
    # A thin mid rail reinforces the real glazed joinery but keeps shelves legible.
    molding('thin horizontal glazing bead',(cx,.164,1.337),[(-.007,.275,.023,.007),(.006,.275,.024,.007),(.011,.269,.019,.005)],1,'y','x')
# Angled side frame posts and rails. Case remains a corner cabinet rather than a square block.
for z in [.843,1.330,1.828]:
    slanted('angled upper glazed cross rail',(-.331,-.022,z),(.419,.039,.037),1,'x')
# Tactile curved brass pulls, original lower pull centred near x=-.07,z=.42.
def pull(x,z,span):
    for sx in [-1,1]:
        xx=x+sx*span/2
        molding('small oval brass fixing',(xx,.184,z),[(-.002,.021,.033,.009),(.003,.021,.033,.009),(.006,.017,.028,.007)],3,'y','z',steps=4)
    coords=[];r=[];sides=12
    for i in range(23):
        t=i/22;f=math.sin(math.pi*t)
        coords.append((x+span*(t-.5),.187+.021*f**.8,z-.007*f))
        r.append(.0043+.0019*f)
    vv=[];ff=[]
    for i,pt in enumerate(coords):
        t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((0,0,1))).normalized();b=t.cross(n).normalized()
        for j in range(sides):
            a=math.tau*j/sides;vv.append(Vector(pt)+r[i]*(n*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(sides):
            a=i*sides+j;c=i*sides+(j+1)%sides;ff.append((a,c,c+sides,a+sides))
    ff.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
    mesh('curved dark brass pull',vv,ff,3,'x',True)
pull(-.072,.42,.092)
# Smaller paired vertical metal catches. Oval profile, one subtle warm highlight.
for x in [.054,.139]:
    molding('small brass catch',(x,.177,1.184),[(-.003,.022,.053,.010),(.007,.022,.053,.010),(.013,.017,.047,.007)],3,'y','z',steps=4)
# Visible hinges, tucked into actual joins.
for x in [-.192,.386]:
    for z in [1.01,1.659]:
        molding('patinated hinge plate',(x,.162,z),[(-.002,.022,.044,.006),(.004,.022,.044,.006),(.007,.018,.037,.005)],3,'y','z',steps=4)
# Glazing gets separate renderer/material. Closed thin volumes, unobstructed view
# to shelf surfaces and back; no opaque filler or projected highlight.
wood_parts=list(parts)
glassmat=bpy.data.materials.new('FPR_CornerDisplayCabinet_Glass');glassmat.use_nodes=True
bs=glassmat.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.24,.39,.33,1);bs.inputs['Roughness'].default_value=.31;bs.inputs['IOR'].default_value=1.46;bs.inputs['Transmission Weight'].default_value=.88
glassmat.diffuse_color=(.24,.39,.33,.10)
for cx in [-.057,.254]:
    box('fitted front glass leaf',(cx,.156,1.335),(.237,.008,.914),0,'z',.003,2)
slanted('fitted angled glass return',(-.331,-.022,1.335),(.410,.008,.980),0,'z',.002)
glass_parts=parts[len(wood_parts):]
for o,_,_ in glass_parts:o.data.materials.clear();o.data.materials.append(glassmat)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=({'x':0,'y':1,'z':2}[grain] if {'x':0,'y':1,'z':2}[grain] in axes else axes[0]);v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Join each material independently, leaving the transparent volume separate.
def join_group(group,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o,_,_ in group:o.select_set(True)
    bpy.context.view_layer.objects.active=group[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.name=name
    return o
wood=join_group(wood_parts,'FP_CornerDisplayCabinet_Wood')
glass=join_group(glass_parts,'FP_CornerDisplayCabinet_Glass')
obs=[wood,glass]
mins=[min(v.co[k] for o in obs for v in o.data.vertices) for k in range(3)];maxs=[max(v.co[k] for o in obs for v in o.data.vertices) for k in range(3)]
lo=[-.449999988079,-.209999993443,.029999975115];hi=[.450500011444,.214281231165,1.929999947548]
for o in obs:
    for v in o.data.vertices:
        for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
    bpy.context.view_layer.objects.active=o
    mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
    bpy.ops.object.modifier_apply(modifier=mod.name);m=o.data;m.calc_loop_triangles()
    assert min(t.area for t in m.loop_triangles)>1e-12
    print(o.name,'triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.object.select_all(action='DESELECT')
for o in obs:o.select_set(True)
bpy.context.view_layer.objects.active=wood
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
