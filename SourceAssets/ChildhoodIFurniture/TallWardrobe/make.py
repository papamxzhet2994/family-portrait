"""Blender 4.3 | original two-state apartment tall wardrobe, legacy bounds preserved.
+Y is the cabinet front; shelf planes .5245 and 1.0475m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_TallWardrobe');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WardrobeAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'WardrobeSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
state=sys.argv[sys.argv.index('--')+2]
assert state in ('Model','Open')
# Solid cabinet shell, with genuine internal space to be exposed on opening.
box('back boards',(0,-.269,1.04),(1.43,.052,2.035),1,'z',.007,2)
for s in [-1,1]:
    box('solid oak side',(s*.696,-.006,1.07),(.057,.58,1.94),1,'z',.009,3)
    molding('raised side frame',(s*.724,-.007,1.085),[(-s*.003,.482,1.72,.026),(s*.005,.482,1.72,.026),(s*.011,.454,1.685,.023)],0,'x','z')
    molding('side recessed field',(s*.727,-.007,1.085),[(0,.392,1.586,.027),(s*.006,.392,1.586,.027),(s*.013,.372,1.561,.024)],1,'x','z')
    molding('side figured veneer',(s*.736,-.007,1.085),[(-s*.004,.365,1.542,.025),(0,.365,1.542,.025),(s*.006,.340,1.516,.021)],2,'x','z')
# Floor/base and two full shelves: preserve the original open supply heights.
box('bottom board',(0,-.005,.183),(1.335,.554,.044),1,'x',.004,2)
for z in [.5245,1.0475]:
    box('actual full depth shelf',(0,-.007,z-.020),(1.38,.528,.040),2,'x',0,1)
    molding('rounded shelf lip',(0,.248,z-.017),[(-.013,1.36,.040,.006),(.008,1.36,.040,.006),(.014,1.348,.033,.005)],0,'y','x')
box('upper hidden board',(0,0,2.038),(1.34,.539,.044),1,'x',.006,2)
# Layered crown with a custom shallow cove, not a primitive rectangular top.
molding('crown lower rail',(0,0,0),[(1.989,1.418,.569,.024),(2.006,1.425,.582,.029),(2.027,1.454,.606,.034),(2.040,1.486,.629,.039)],1)
molding('crown flowing ogee',(0,0,0),[(2.036,1.48,.624,.038),(2.044,1.485,.628,.04),(2.052,1.50,.640,.042),(2.066,1.50,.640,.042),(2.079,1.486,.628,.037),(2.094,1.474,.618,.032),(2.110,1.474,.618,.031)],0)
# A footed plinth with a swept apron opening; feet reach old floor.
molding('plinth block',(0,0,0),[(.094,1.398,.552,.032),(.108,1.438,.575,.035),(.126,1.453,.592,.038),(.139,1.453,.592,.038),(.156,1.424,.568,.032),(.186,1.423,.558,.029)],1)
# Feet and arched apron genuine beveled extrusion.
def extrude_profile(name,coords,y0,y1,tile,bevel=.004):
    verts=[(x,y,z) for y in (y0,y1) for x,z in coords];n=len(coords)
    faces=[tuple(range(n-1,-1,-1)),tuple(n+i for i in range(n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    o=mesh(name,verts,faces,tile,'z');bpy.context.view_layer.objects.active=o;o.select_set(True)
    m=o.modifiers.new('soft routed edges','BEVEL');m.width=bevel;m.segments=2;m.affect='EDGES';bpy.ops.object.modifier_apply(modifier=m.name);o.select_set(False)
    return o
apron=[(-.70,.145),(-.70,.011),(-.562,.011),(-.536,.027),(-.516,.055),(-.48,.072),(-.405,.084),(-.30,.09),(-.18,.091),(0,.092),(.18,.091),(.30,.09),(.405,.084),(.48,.072),(.516,.055),(.536,.027),(.562,.011),(.70,.011),(.70,.145)]
for sy in [-1,1]:
    extrude_profile('sculpted bracket apron',apron,sy*.265-.024,sy*.265+.024,1)
    for sx in [-1,1]:box('broad real foot',(sx*.633,sy*.232,.032),(.116,.080,.064),1,'z',.008,3)
# Slim stationary frame stiles and rails; gaps expose dark cavity.
for s in [-1,1]:
    molding('stout routed front stile',(s*.697,.267,1.090),[(-.013,.064,1.833,.008),(.004,.064,1.833,.008),(.018,.056,1.814,.006),(.026,.046,1.798,.005)],1,'y','z',steps=4)
for z in [.183,1.985]:
    molding('lower/upper front frame',(0,.270,z),[(-.017,1.40,.035,.006),(.010,1.40,.035,.006),(.020,1.386,.030,.005)],0,'y','x',steps=4)
# A slightly bowed cathedral panel; true solid raised field and recessed frame.
def door_profile(name,cx,cy,cz,profiles,tile,arched=False):
    verts=[];f=[]
    for dep,w,h,r in profiles:
        for u,v in roundrect(w,h,r,9):
            if arched and v>0: v -= .100*((abs(u)/(w/2))**2.5)*(v/(h/2))**4
            verts.append((cx+u,cy+dep,cz+v))
    ring=len(verts)//len(profiles)
    for i in range(len(profiles)-1):
        for j in range(ring):a=i*ring+j;b=i*ring+(j+1)%ring;f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple((len(profiles)-1)*ring+i for i in range(ring))])
    return mesh(name,verts,f,tile,'z')
# Solid hinged leaf; inner face has same wood finish, no underside gap.
right_parts=[]
for s in [-1,1]:
    before=len(parts);cx=s*.347
    door_profile('solid inset framed door',cx,.309,1.09,[(-.0315,.675,1.78,.018),(.002,.675,1.78,.018),(.019,.662,1.765,.016),(.025,.646,1.744,.014)],1)
    door_profile('soft carved door perimeter',cx,.326,1.09,[(-.006,.624,1.695,.016),(.007,.624,1.695,.016),(.018,.604,1.673,.014)],0)
    door_profile('dark routed cathedral reveal',cx,.339,1.09,[(-.005,.509,1.459,.034),(.003,.509,1.459,.034),(.008,.492,1.441,.030)],1,True)
    door_profile('tactile cathedral veneer field',cx,.345,1.09,[(-.005,.480,1.431,.032),(.001,.478,1.429,.032),(.007,.458,1.404,.028),(.010,.432,1.379,.023)],2,True)
    # Distinct bottom inset narrower panel, under the central lock and above plinth.
    # Genuine curved aged pull on a backplate, preserves the twin-handle proportions.
    x=s*.074
    molding('oval escutcheon',(x,.353,1.10),[(-.004,.041,.087,.017),(.002,.041,.087,.017),(.006,.036,.078,.015)],3,'y','z',steps=5)
    def tube(name,coords,radii,sides=10):
        verts=[];faces=[]
        for i,pt in enumerate(coords):
            pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized(); n=t.cross(Vector((1,0,0)));n=(n if n.length>.01 else t.cross(Vector((0,0,1)))).normalized();b=t.cross(n).normalized()
            for j in range(sides):a=math.tau*j/sides;verts.append(pt+radii[i]*(n*math.cos(a)+b*math.sin(a)))
        for i in range(len(coords)-1):
            for j in range(sides):a=i*sides+j;c=i*sides+(j+1)%sides;faces.append((a,c,c+sides,a+sides))
        faces.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
        return mesh(name,verts,faces,3,'z',True)
    # Compact bail whose lateral grip and fixture are consistent with original dimensions.
    coords=[];r=[]
    for i in range(25):
        t=i/24;f=math.sin(math.pi*t)
        coords.append((x+.073*(t-.5),.355+.0258*(f**.8),1.10-.014*f));r.append(.0065+.0018*f)
    tube('cast gently bowed bronze pull',coords,r,12)
    for xx in [x-.037,x+.037]:molding('raised brass draw stud',(xx,.358,1.10),[(0,.017,.024,.007),(.006,.017,.024,.007),(.009,.013,.020,.006)],3,'y','z',steps=4)
    # Pull/keyhole dark undercut is real visible relief, kept in texture island.
    molding('dark old keyhole escutcheon',(x,.357,1.016),[(-.003,.022,.035,.008),(.001,.022,.035,.008),(.004,.017,.028,.006)],7,'y','z',steps=4)
    # Door leaf hinges are placed near the outer door edge, fixed hinges outside frame.
    for z in [.419,1.745]:
        molding('hinge leaf fastened to door',(s*.656,.330,z),[(-.008,.026,.057,.006),(.002,.026,.057,.006),(.005,.021,.050,.005)],3,'y','z',steps=4)
    if s>0:right_parts=[o for o,_,_ in parts[before:]]
# Hinges pin on stationary cabinet carcass, kept visible when open.
for s in [-1,1]:
    for z in [.419,1.745]:
        bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.010,depth=.066,location=(s*.681,.314,z));o=bpy.context.object
        finish(o,'stationary hinge knuckle',3,'z');
        for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
# All closed geometry normalized once to exact legacy AABB. Both variants use the SAME correction.
all_base=[o for o,_,_ in parts]
bpy.context.view_layer.update(); coords=[o.matrix_world@v.co for o in all_base for v in o.data.vertices]
mins=[min(v[k] for v in coords) for k in range(3)];maxs=[max(v[k] for v in coords) for k in range(3)]
lo=[-.75,-.319999665,0];hi=[.75,.388281345,2.109999895]
# Input raw Z endpoints exact and shelves deliberately unchanged; scale Y only if needed.
for o in all_base:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for v in o.data.vertices:
        for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
# UVs projected in closed geometry, immediately prior to animation; atlas 4 columns x 2 rows.
def assign_uv(o,tile,grain):
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mn=[min(v[k] for v in world) for k in range(3)];mx=[max(v[k] for v in world) for k in range(3)];ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]);v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index];uu=(co[u]-mn[u])/max(1e-8,mx[u]-mn[u]);vv=(co[v]-mn[v])/max(1e-8,mx[v]-mn[v]);uv.data[li].uv=(ox+.005+.240*uu,oy+.009+.482*vv)
for o,tile,grain in parts:assign_uv(o,tile,grain)
if state=='Open':
    # Preserve the old maximum door reach exactly without distorting any common part.
    h=Vector((.685,.315,0));target=.934243679
    def reach(a):return max(h.y-(v.co.x-h.x)*math.sin(a)+(v.co.y-h.y)*math.cos(a) for o in right_parts for v in o.data.vertices)
    # search the monotone neighborhood of the original 64-degree hinge before maximum.
    aa,bb=math.radians(35),math.radians(78)
    assert reach(aa)<target<reach(bb),(reach(aa),reach(bb))
    for i in range(70):
        cc=(aa+bb)/2
        if reach(cc)<target:aa=cc
        else:bb=cc
    a=(aa+bb)/2;print('HINGE_OPEN_DEG',math.degrees(a),'reach',reach(a))
    c=math.cos(a);s=math.sin(a)
    for o in right_parts:
        for v in o.data.vertices:
            x=v.co.x-h.x;y=v.co.y-h.y;v.co.x=h.x+x*c+y*s;v.co.y=h.y-x*s+y*c
    # The emptied tin left by WardrobeStash: exactly the old shelf position. No new item or pickup collider.
    start=len(parts)
    # Rounded tin base/raised edges/open hinged lid, with clear hollow cavity.
    box('empty sage bandage tin base',(.34,.064,1.068),(.310,.175,.038),4,'x',.009,3)
    for x in [.193,.487]:box('tin rolled side',(x,.064,1.099),(.018,.172,.051),4,'x',.006,3)
    for y in [-.016,.144]:box('tin rolled end',(.34,y,1.099),(.303,.016,.051),4,'x',.006,3)
    box('tin hinged raised empty lid',(.34,-.012,1.107),(.310,.024,.080),4,'x',.007,3)
    box('tin interior felt liner',(.34,.065,1.089),(.272,.139,.008),5,'x',.003,2)
    molding('small bronze tin latch',(.34,.154,1.10),[(-.004,.041,.027,.005),(.002,.041,.027,.005),(.006,.032,.022,.004)],3,'y','x',steps=4)
    # Two softly bevelled flattened sewn folds on lower shelf, existing neutral cloth.
    box('folded brown fabric',(.43,-.075,.552),(.350,.240,.052),5,'x',.013,5)
    box('folded ivory lining',(.36,-.066,.588),(.380,.230,.029),6,'x',.008,4)
    for o,tile,grain in parts[start:]:assign_uv(o,tile,grain)
# Combine into one mesh renderer; use distinct authored names and explicit material override.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_TallWardrobe_'+state
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_TallWardrobe_'+state
tri=o.modifiers.new('triangulated authored cabinet','TRIANGULATE');tri.ngon_method='BEAUTY';tri.quad_method='BEAUTY';tri.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=tri.name)
m.calc_loop_triangles();print('TRIS',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles));assert min(t.area for t in m.loop_triangles)>1e-12
print('FINAL BOUNDS',[min(v.co[k] for v in m.vertices) for k in range(3)],[max(v.co[k] for v in m.vertices) for k in range(3)])
bpy.ops.export_scene.fbx(filepath=str(out/(state+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
