"""Blender 4.3 | original vintage domestic vanity, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.785m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_VanityTable');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'VanityAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'VanitySurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Tapered carved cabriole legs: each lower ankle bends inward before a flared shoe.
for sx in [-1,1]:
    for sy in [-1,1]:
        profiles=[
         (0,.442,.167,.049,.045),(.013,.451,.180,.054,.047),(.035,.452,.183,.053,.044),
         (.072,.438,.172,.040,.035),(.138,.410,.150,.028,.029),(.257,.414,.150,.030,.030),
         (.395,.435,.169,.039,.037),(.497,.452,.185,.049,.043),
         (.558,.447,.177,.054,.046),(.616,.433,.168,.049,.044),(.664,.427,.167,.043,.039),(.720,.425,.168,.040,.039)]
        verts=[];f=[];n=20
        for z,x,y,rx,ry in profiles:
            for i in range(n):
                a=math.tau*i/n
                verts.append((sx*x+rx*math.cos(a), sy*y+ry*math.sin(a),z))
        for j in range(len(profiles)-1):
            for i in range(n):
                a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
        f.extend([tuple(reversed(range(n))),tuple((len(profiles)-1)*n+i for i in range(n))])
        mesh('carved cabriole leg',verts,f,1,'z',True)
# apron rails, deep center drawer with inset perimeter and front shoulder moldings.
for x in [-.405,.405]:
    box('side apron joinery',(x,0,.697),(.115,.403,.100),1,'x',.006,3)
box('rear apron',(0,-.191,.698),(.80,.065,.102),1,'x')
box('drawer box',(0,.015,.705),(.685,.328,.088),1,'x',.004)
for x in [-.355,.355]:
    molding('carved drawer end stile',(x,.199,.700),[(-.010,.061,.099,.009),(.012,.061,.099,.009),(.019,.051,.089,.009)],1,'y','z')
molding('full-width drawer front',(0,.211,.707),[(-.008,.638,.104,.013),(.008,.638,.104,.014),(.015,.624,.09,.013)],0,'y')
molding('dark shallow drawer reveal',(0,.226,.707),[(-.004,.590,.081,.013),(.004,.590,.081,.013),(.008,.573,.067,.012)],1,'y')
molding('raised figured drawer face',(0,.230,.707),[(-.004,.570,.065,.010),(.001,.570,.065,.010),(.006,.551,.050,.009)],0,'y')
# Sculpt a curved drawer pull with closed brass foundations and open space behind grip.
for x in [-.083,.083]:
    molding('cast oval pull mount',(x,.240,.707),[(-.004,.038,.037,.014),(.005,.038,.037,.014),(.009,.031,.030,.013)],3,'y')
def tube(name,coords,radii,sides=12):
    verts=[];faces=[]
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((0,0,1))); n=(n if n.length>.01 else t.cross(Vector((1,0,0)))).normalized();b=t.cross(n).normalized()
        for j in range(sides):
            a=math.tau*j/sides;verts.append(pt+radii[i]*(n*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(sides):
            a=i*sides+j;c=i*sides+(j+1)%sides;faces.append((a,c,c+sides,a+sides))
    faces.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
    return mesh(name,verts,faces,3,'x',True)
coords=[];r=[]
for i in range(27):
    t=i/26;v=math.sin(math.pi*t)
    coords.append((.166*(t-.5),.246+.025*v,.707-.009*v));r.append(.006+.002*v)
tube("curved tarnished brass handle",coords,r)
# Real profiled top. Full flat central plane at exactly .785m preserves three prop footprints.
molding('tabletop skirting',(0,0,0),[(.735,.86,.410,.03),(.743,.91,.435,.035),(.752,.954,.452,.030)],1)
molding('soft beveled tabletop',(0,0,0),[(.748,.950,.448,.025),(.759,.978,.469,.036),(.770,.980,.470,.034),(.780,.972,.462,.030),(.785,.960,.450,.025)],0)
# Upright framed silvered glass, matching the original upright's outer edges and y location.
# Keep top outline arched at its crown, not an oversized round mirror.
for x in [-.211,.211]:
    molding('carved mirror base post',(x,-.187,0),[(.785,.060,.072,.013),(.800,.073,.080,.016),(.821,.054,.064,.013),(.850,.044,.061,.010)],1)
# Build arch rings rather than placing stacked rectangles over the glass.
def arch_outline(w,h,shoulder):
    # arch: horizontal bottom, softly rounded lower corners, shoulders lead to curved crown.
    pts=[]
    pts=[(-w/2+.022,-h/2),(w/2-.022,-h/2)]
    for i in range(1,7):
        a=-math.pi/2+i*math.pi/12;pts.append((w/2-.022+.022*math.cos(a),-h/2+.022+.022*math.sin(a)))
    pts.append((w/2,h/2-shoulder))
    for j in range(1,25):
        a=math.pi*j/24
        pts.append((w/2*math.cos(a),h/2-shoulder+shoulder*math.sin(a)))
    pts.append((-w/2,-h/2+.022))
    for i in range(1,6):
        a=math.pi+i*math.pi/12;pts.append((-w/2+.022+.022*math.cos(a),-h/2+.022+.022*math.sin(a)))
    return pts
def mirror_frame(name,rings,tile):
    verts=[];f=[]
    for y,w,h,sh in rings:
        verts.extend([(x,y,1.12+z) for x,z in arch_outline(w,h,sh)])
    n=len(verts)//len(rings)
    for k in range(len(rings)):
        a=k*n;b=((k+1)%len(rings))*n
        for i in range(n):
            j=(i+1)%n;f.append((a+i,a+j,b+j,b+i))
    return mesh(name,verts,f,tile,'z')
mirror_frame('swept carved walnut mirror surround',[(-.231,.485,.613,.10),(-.216,.490,.620,.10),(-.176,.488,.618,.10),(-.154,.478,.607,.10),(-.149,.447,.581,.095),(-.158,.427,.561,.087),(-.209,.427,.561,.087),(-.231,.455,.592,.097)],1)
mirror_frame('narrow polished inner mirror bead',[(-.164,.448,.581,.095),(-.149,.447,.581,.095),(-.141,.435,.568,.091),(-.145,.416,.548,.086),(-.169,.416,.548,.086)],0)
# Solid backs and actual mirror plane with reflective metallic atlas zone, no baked fake reflection.
pts=arch_outline(.424,.557,.088);nv=len(pts)
verts=[(x,y,1.12+z) for y in [-.219,-.153] for x,z in pts]
f=[(i,(i+1)%nv,(i+1)%nv+nv,i+nv) for i in range(nv)]
f.extend([tuple(reversed(range(nv))),tuple(nv+i for i in range(nv))])
mesh('wooden mirror backing',verts,f,1,'z')
pts=arch_outline(.421,.554,.087);nv=len(pts)
verts=[(x,y,1.12+z) for y in [-.153,-.144] for x,z in pts]
f=[(i,(i+1)%nv,(i+1)%nv+nv,i+nv) for i in range(nv)]
f.extend([tuple(reversed(range(nv))),tuple(nv+i for i in range(nv))])
mesh('aged silvered mirror glass',verts,f,2,'z')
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_VanityTable'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_VanityTable'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.505,-.235,0.0];hi=[.505,.2792812884,1.43]
for v in m.vertices:
    for k in range(2):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
