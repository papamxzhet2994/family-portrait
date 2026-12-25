"""Blender 4.3 | original vintage sewn plush fox, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.015m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_PlushFox');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'FoxAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'FoxSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Soft stitched textile volumes are genuine shaped cross sections, not stock primitives.
# z profiles radii have gentle nonperiodic stuffed asymmetry, pinched panel edges, flattened seat.
def loft(name,profiles,tile,n=32,warp=.015):
    verts=[];f=[]
    for j,(z,cx,cy,rx,ry) in enumerate(profiles):
        for i in range(n):
            a=math.tau*i/n
            bump=1+warp*math.cos(3*a+.4*j)+warp*.45*math.sin(5*a+.6)
            verts.append((cx+rx*math.cos(a)*bump,cy+ry*math.sin(a)*bump,z))
    for j in range(len(profiles)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple((len(profiles)-1)*n+i for i in range(n))])
    return mesh(name,verts,f,tile,'z',True)
def spheroid(name,c,r,tile,warp=.018,n=32,steps=16):
    p=[]
    for j in range(steps+1):
        a=.018+(math.pi-.036)*j/steps
        p.append((c[2]-r[2]*math.cos(a),c[0]+r[0]*.025*math.sin(a*2),c[1]+r[1]*.015*math.cos(a*2),r[0]*math.sin(a),r[1]*math.sin(a)))
    return loft(name,p,tile,n,warp)
# Tail is swept and tapering around a reclining fox, not a series of spheres.
# One cloth rust section and a cream tip section, seam at panel join.
def swept(name,sections,tile,n=24):
    verts=[];f=[]
    for i,(p,rx,ry) in enumerate(sections):
        point=Vector(p);t=(Vector(sections[min(len(sections)-1,i+1)][0])-Vector(sections[max(0,i-1)][0])).normalized()
        nrm=t.cross(Vector((0,0,1))); nrm=nrm.normalized() if nrm.length>.01 else Vector((1,0,0));b=t.cross(nrm).normalized()
        for j in range(n):
            a=math.tau*j/n
            verts.append(point+rx*math.cos(a)*nrm+ry*math.sin(a)*b)
    for i in range(len(sections)-1):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple((len(sections)-1)*n+i for i in range(n))])
    return mesh(name,verts,f,tile,'z',True)
tail=[((.024,-.042,.058),.029,.025),((.006,-.078,.063),.038,.036),((-.026,-.114,.073),.047,.045),((-.065,-.151,.083),.055,.052),((-.108,-.163,.086),.056,.053),((-.142,-.158,.085),.045,.043),((-.166,-.147,.080),.039,.038)]
swept('soft stuffed sweeping tail',tail,0)
tip=[((-.158,-.149,.081),.042,.040),((-.176,-.137,.078),.034,.036),((-.190,-.127,.075),.024,.029),((-.205,-.116,.073),.006,.010),((-.208,-.111,.073),.002,.003)]
swept('cream sewn tail tip',tip,1)
# Main pear-shaped torso with compressed stuffed seat and rounded shoulder line.
body=[(.015,0,.01,.018,.021),(.018,0,.01,.041,.046),(.025,-.002,.011,.058,.062),(.040,-.002,.010,.068,.071),(.064,-.002,.010,.075,.075),(.091,-.001,.008,.072,.077),(.122,.003,.008,.067,.067),(.150,.002,.006,.060,.057),(.175,.001,.004,.055,.049),(.203,0,.003,.049,.043),(.215,0,.003,.030,.025)]
body_obj=loft('stuffed rear torso',body,0,40,.014)
# Sewn appliques are patterned front-facing shell patches projected to the real cloth surface.
# No intersecting solids: every edge sits slightly above the stuffed base and has a closed hem.
def front_surface(obs,x,z):
    bpy.context.view_layer.update();hits=[]
    for o in obs:
        bvh=BVHTree.FromObject(o,bpy.context.evaluated_depsgraph_get())
        pt,normal,index,distance=bvh.ray_cast(Vector((x,.25,z)),Vector((0,-1,0)),.5)
        if pt is not None:hits.append(pt.y)
    assert hits,(x,z)
    return max(hits)
def applique(name,obs,outline,tile,n=40):
    # outline(t,a) returns x,z on pattern, t=1 at border. Flat hidden backing hem.
    bpy.context.view_layer.update()
    bvhs=[BVHTree.FromObject(o,bpy.context.evaluated_depsgraph_get()) for o in obs]
    def y_at(x,z):
        hits=[]
        for tree in bvhs:
            pt,normal,index,distance=tree.ray_cast(Vector((x,.25,z)),Vector((0,-1,0)),.5)
            if pt is not None:hits.append(pt.y)
        assert hits,(name,x,z)
        return max(hits)
    verts=[];f=[];radii=[1,1,.92,.78,.62,.46,.30,.15,.005]
    for j,r in enumerate(radii):
        for i in range(n):
            a=math.tau*i/n;x,z=outline(r,a)
            y=y_at(x,z)+(.0003 if j==0 else .0012 if j==1 else .002)
            verts.append((x,y,z))
    for j in range(len(radii)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple((len(radii)-1)*n+i for i in range(n))])
    return mesh(name,verts,f,tile,'z',True)
def belly_outline(t,a):
    # Carefully rounded oval that is broad below the shoulders but narrow at chest.
    x=.038*t*math.cos(a)*(1-.13*math.sin(a))
    z=.106+.066*t*math.sin(a)
    return x,z
applique('cream oval stitched belly panel',[body_obj],belly_outline,1,44)
# Small curved stuffed legs/paws folded into the seated body silhouette.
for sign in [-1,1]:
    sx=sign
    loft('bent seated hind paw',[(.017,sx*.044,.045,.012,.014),(.020,sx*.045,.046,.026,.032),(.032,sx*.046,.044,.032,.039),(.047,sx*.044,.037,.030,.032),(.059,sx*.042,.026,.017,.022),(.067,sx*.041,.023,.005,.006)],0,28)
    spheroid('faded dark paw pad',(sx*.045,.064,.034),(.019,.011,.010),2,.018,24,10)
    loft('hanging front arm',[(.045,sx*.038,.058,.008,.007),(.052,sx*.047,.063,.018,.018),(.076,sx*.053,.052,.020,.023),(.106,sx*.058,.039,.022,.023),(.137,sx*.052,.024,.021,.022),(.159,sx*.045,.016,.013,.012),(.165,sx*.042,.015,.006,.007)],0,28)
# Rounded fox head, width held to old forehead and cheeks. Hand-sewn chin and separate muzzle.
head=[(.170,0,.007,.039,.034),(.180,0,.009,.061,.050),(.194,0,.012,.079,.062),(.213,0,.017,.088,.071),(.235,.001,.018,.092,.071),(.254,.001,.014,.086,.068),(.274,.002,.003,.073,.060),(.287,.001,.000,.057,.044),(.298,0,0,.027,.023)]
loft('pear-shaped plush fox head',head,0,40,.012)
# Cream soft cheek panels, opposing rounded bulges converge under small velvet nose.
cheeks=[]
for s in [-1,1]:
    cheeks.append(spheroid('cream fabric muzzle cheek',(s*.027,.060,.205),(.056,.055,.040),1,.018,32,14))
spheroid('small soft velvet nose',(0,.112,.193),(.0195,.0187,.0135),2,.017,28,12)
# Ears have triangular silhouette, softly rounded lips and a projected inner applique.
for sign in [-1,1]:
    top=.360 if sign<0 else .3699
    ear=loft('padded triangular ear '+str(sign),[
        (.245,sign*.056,-.004,.038,.025),(.270,sign*.068,-.006,.040,.030),
        (.294,sign*.075,-.009,.034,.027),(.323,sign*.081,-.010,.023,.020),
        (.346,sign*.086,-.013,.014,.014),(top-.004,sign*.090,-.017,.005,.006),(top,sign*.091,-.017,.001,.0014)],0,32,.018)
    # Triangle-like inset with rounded lower shoulders and narrow upper point.
    def ear_outline(t,a):
        z=.302+.040*t*math.sin(a)
        x=sign*(.073+.165*(z-.302))+.019*t*math.cos(a)*(1-.40*math.sin(a))
        return x,z
    applique('cream shaped inner ear panel '+str(sign),[ear],ear_outline,1,36)
# Hand-sewn button eyes: dish rim, inset hole center, crossed thread, no oversized pupil.
def button(name,x,z):
    n=28;verts=[];f=[]
    for r,y in [( .010,.075),(.0106,.080),(.0095,.084),(.0070,.085),(.0045,.084),(.002,.083)]:
        for i in range(n):
            a=math.tau*i/n;verts.append((x+r*math.cos(a),y,z+r*math.sin(a)))
    for k in range(5):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple(5*n+i for i in range(n))])
    return mesh(name,verts,f,3,'x',True)
for s in [-1,1]:button('aged matte button eye',s*.043,.245 if s<0 else .246)
# Sewn seam cords and stitch details, sparse and tactile rather than extra decoration.
def tube(name,coords,r,tile,n=8):
    verts=[];faces=[]
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        v=t.cross(Vector((0,1,0)));v=v if v.length>.01 else t.cross(Vector((1,0,0)));v.normalize();b=t.cross(v).normalized()
        for j in range(n):
            a=math.tau*j/n;verts.append(pt+r*(v*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(n):
            a=i*n+j;c=i*n+(j+1)%n;faces.append((a,c,c+n,a+n))
    faces.extend([tuple(reversed(range(n))),tuple((len(coords)-1)*n+i for i in range(n))])
    return mesh(name,verts,faces,tile,'z',True)
# Embroidery follows the physical cheek surface rather than suspended thread.
for sign in [-1,1]:
    coords=[]
    for x,z in [(0,.179),(sign*.003,.174),(sign*.010,.174),(sign*.017,.177)]:
        coords.append((x,front_surface(cheeks,x,z)+.0009,z))
    tube('subtle embroidered fox mouth',coords,.001,2)
for s in [-1,1]:
    x=s*.043;z=.245 if s<0 else .246
    tube('button thread one',[(x-.0035,.085,z-.002),(x+.0035,.085,z+.002)],.001,1,6)
    tube('button thread two',[(x-.0035,.085,z+.002),(x+.0035,.085,z-.002)],.001,1,6)
# Tail panel join on outside edge, visible slight stitching across side of cream seam.
for i in range(7):
    a=math.tau*i/7
    p=Vector((-.155,-.149,.081))+Vector((0,.037*math.cos(a),.038*math.sin(a)))
    q=p+Vector((-.006,.002,0))
    tube('tail tip hand stitch',[p,q],.0012,2,6)
# Shoulder joint stitching, a few contrasting visible running stitches below chin/root.
for s in [-1,1]:
    for j in range(5):
        z=.115+.010*j;x=s*(.058-.003*j);y=.041-.003*j
        tube('small running stitch',[(x,y,z),(x-s*.004,y+.001,z+.004)],.001,2,6)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_PlushFox'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_PlushFox'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.20829652,-.20837611,.015];hi=[.10895096,.13069247,.36993247]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
