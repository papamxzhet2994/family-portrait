"""Blender 4.3 | original vintage domestic cream enamel stove kettle, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.328251m handle top. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_EnamelKettle');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'KettleAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'KettleSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Cream enamel stove kettle, muted sage lid, black ebonite bail and lid knob.
# Actual spun metal shape with subtly dented shoulder, rolled edge, hollow
# curved tapered spout and broad stable flat bottom. No gameplay components.
def spun(name,profile,tile,center=(0,0),N=48,closed=False,dent=False):
    v=[];f=[]
    for z,r in profile:
        for i in range(N):
            a=math.tau*i/N
            # One quiet shallow physical dent on body shoulder, not a low-poly
            # wobble over the whole enamel surface; maximum foot/radius stays exact.
            rr=r
            if dent and .065<z<.173:
                da=math.atan2(math.sin(a-.43),math.cos(a-.43))
                rr-=.0017*math.exp(-((z-.119)/.027)**2-(da/.34)**2)
            if dent:
                # Preserve actual table clearance in the lower +X sector. Both
                # inner/outer skins move together to retain wall gauge. The old
                # 12-sided body was narrower here than a smooth circular lathe.
                angle=math.atan2(math.sin(a),math.cos(a))
                trim={.019:0,.027:.002,.032:.004,.046:.005,.070:.005,.090:.0018,.091:.0018,.103:0,.113:0}.get(z,0)
                rr-=trim*math.exp(-((angle-.07)/.42)**4)
                # Keep the exact positive-X maximum at the lower heel where
                # the neighboring pot tapers away (verified with the real pair).
                if abs(z-.019)<1e-8:
                    rr+=.006*math.exp(-(angle/.55)**4)
                    if i==0 and r>.140:rr=.148
            v.append((center[0]+rr*math.cos(a),center[1]+rr*math.sin(a),z))
    for j in range(len(profile) if closed else len(profile)-1):
        k=(j+1)%len(profile)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    if not closed:f.extend([tuple(reversed(range(N))),tuple((len(profile)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
# Closed hollow vessel. Outer wall plus rolled lip into inner enamel surface;
# bottom cap and raised inside floor are separate closed planar ends.
spun('cream spun enamel kettle body',[(0,.116),(.004,.126),(.010,.135),(.019,.142),(.032,.147),(.046,.148),(.070,.147),(.091,.143),(.113,.137),(.136,.127),(.154,.116),(.174,.107),(.187,.100),(.194,.0955),(.196,.0960),(.1975,.093),(.194,.090),(.187,.095),(.173,.102),(.153,.111),(.136,.122),(.113,.132),(.090,.138),(.070,.142),(.046,.143),(.027,.140),(.019,.133),(.014,.128),(.011,.115)],0,dent=True)
# Real rolled base and slight blackened enamel foot ring; no gap under kettle.
spun('darkened rolled base foot',[(0,.119),(0,.127),(.004,.132),(.009,.134),(.012,.132),( .0144,.1282),(.011,.124),(.005,.119)],7,closed=True)
# Top lip of the vessel, narrow old exposed nickel line rather than a giant decorative stripe.
spun('rolled neck enamel nickel lip',[(.190,.095),(.192,.098),(.1945,.099),(.1968,.098),(.1978,.095),(.1978,.092),(.195,.091),(.192,.092)],3,closed=True)
# Real convex sage lid with gentle crown, original .096m radius and .214 top.
spun('sage domed kettle lid',[(.195,.089),(.196,.095),(.199,.096),(.203,.095),(.206,.087),(.210,.072),(.213,.047),(.214,.020)],1)
spun('lid narrow rolled enamel rim',[(.197,.094),(.198,.0968),(.200,.0968),(.2017,.0955),(.202,.093),(.200,.0925),(.198,.0925)],3,closed=True)
# Turned ebonite lid knob, visibly mushroom profile and small base flange.
spun('ebonite knob base washer',[(.210,.014),(.213,.018),(.215,.018),(.217,.015)],3,N=32)
spun('sculpted black lid knob',[(.214,.014),(.218,.014),(.221,.013),(.228,.016),(.232,.022),(.236,.027),(.240,.028),(.243,.025),(.244,.019)],2,N=40)
# Hollow tapered bent spout. Cross-section normal follows actual centerline,
# outer elliptical radius closes into the body; inner wall and rolled mouth
# are real surfaces, not a detached cylinder or fake black painted plug.
def sweep_shell(name,centers,outerA,outerB,tile,th=.003,N=28):
    c=[Vector(p) for p in centers];frames=[]
    for i,pt in enumerate(c):
        t=(c[min(len(c)-1,i+1)]-c[max(0,i-1)]).normalized()
        n=t.cross(Vector((0,1,0))).normalized();b=t.cross(n).normalized()
        frames.append((pt,n,b,t))
    v=[];f=[]
    for inner in [False,True]:
        for i,(pt,n,b,t) in enumerate(frames):
            a=outerA[i]-(th if inner else 0);bb=outerB[i]-(th if inner else 0)
            for k in range(N):
                q=math.tau*k/N;v.append(pt+n*a*math.cos(q)+b*bb*math.sin(q))
    L=len(c);R=L*N
    for inner in [0,1]:
        off=inner*R
        for j in range(L-1):
            for i in range(N):
                a=off+j*N+i;b=off+j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    for j in [0,L-1]:
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,R+b,R+a))
    return mesh(name,v,f,tile,'z',True),frames
# Left-facing steaming spout bends from broad pressed root to open mouth.
centers=[(-.100,.007,.064),(-.113,.007,.073),(-.127,.007,.083),(-.142,.008,.095),(-.157,.009,.107),(-.173,.011,.126),(-.188,.013,.146),(-.201,.014,.163),(-.215,.016,.180),(-.226,.017,.191),(-.230,.018,.196)]
ra=[.045,.045,.042,.039,.036,.032,.028,.024,.021,.0198,.0190]
rb=[.043,.043,.041,.039,.035,.032,.028,.024,.021,.0200,.0192]
spout,fr=sweep_shell('continuous hollow curved enamel pouring spout',centers,ra,rb,6,.0032)
# Pressed seam root where spout joins the kettle. Collar traces actual root shape,
# sits over both vessel and tapered pipe, no floating detached fitting.
i=3;pt,n,b,t=fr[i]
root=[tuple(pt+t*d) for d in [-.008,-.004,.003,.006]]
sweep_shell('pressed enamel spout root seam',root,[.040,.041,.040,.0385],[.039,.040,.039,.0375],6,.002,N=28)
# Rolled lip at tip, small exposed warm nickel/copper edge. A genuinely
# hollow annular rim, with dark inner mouth visible from the elevated camera.
pt,n,b,t=fr[-1];mouth=[tuple(pt+t*d) for d in [-.003,-.0015,.0008,.0022,.0030]]
sweep_shell('worn rolled spout mouth nickel edge',mouth,[.0188,.0200,.0200,.0193,.0186],[.0190,.0202,.0202,.0195,.0188],4,.0036,N=32)
# Foldable bail mounts. Metal tabs physically reach shoulder, not floating
# from the top. Side pivots remain within .148 body envelope.
for sx in [-1,1]:
    def mirrored(pr):return [(sx*d,w,h,r) for d,w,h,r in pr]
    molding('pressed enamel riveted handle lug',(sx*.122,-.019,.160),mirrored([(-.010,.041,.055,.011),(.005,.041,.055,.011),(.010,.031,.048,.009)]),1,'x','z',steps=5)
    molding('dark folded bail pivot tab',(sx*.131,-.019,.184),mirrored([(-.008,.025,.025,.009),(.002,.026,.026,.010),(.006,.021,.021,.008)]),3,'x','z',steps=5)
    molding('aged nickel bail pivot rivet',(sx*.137,-.019,.184),mirrored([(-.003,.015,.015,.007),(.001,.015,.015,.007),(.003,.012,.012,.005)]),3,'x','z',steps=4)
# Arched actual handle: dark metal bail ear-to-ear and separate aged ebonite
# grip around the central curve, broad opening underneath for the hand.
def bow(name,a0,a1,core,tile,N=14,K=35):
    v=[];f=[]
    for i in range(K):
        u=i/(K-1);a=a0+(a1-a0)*u
        p=Vector((.131*math.cos(a),-.019,.184+.13125*math.sin(a)))
        t=Vector((-.131*math.sin(a),0,.13125*math.cos(a))).normalized()
        n=t.cross(Vector((0,1,0))).normalized();b=t.cross(n).normalized()
        if core:rr=.0054;rb=.0062
        else:
            profile=math.sin(math.pi*u)**.43
            rr=.008+.005*profile;rb=.0075+.0045*profile
        for j in range(N):
            q=math.tau*j/N;v.append(p+n*rr*math.cos(q)+b*rb*math.sin(q))
    for i in range(K-1):
        for j in range(N):
            a=i*N+j;b=i*N+(j+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((K-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'x',True)
bow('continuous dark metal bail core',0,math.pi,True,3,N=12,K=29)
bow('softly shaped black ebonite carry grip',.21*math.pi,.79*math.pi,False,2,N=16,K=29)
# Narrow turned grip collars at both ends. Shape is pressed metal, not extra
# knobs or ornamentation. Curved core remains visible down to pivot tabs.
for a in [.21*math.pi,.79*math.pi]:
    bow('small grip retaining collar',a-.025,a+.025,False,3,N=14,K=5)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            if tile==0:
                if abs(p.normal.z)<.87:
                    coords=[world[m.loops[k].vertex_index] for k in p.loop_indices]
                    angles=[((math.atan2(q.y,q.x)+math.pi/2)%math.tau)/math.tau for q in coords]
                    uu=angles[list(p.loop_indices).index(li)]
                    if max(angles)-min(angles)>.5 and uu<.5:uu=1.0
                    vv=co.z/.1978
                else:uu=.02+.06*uu;vv=.02+.06*vv
            uv.data[li].uv=(ox+.004+.242*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_EnamelKettle'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_EnamelKettle'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.244861483574,-.147999987006,-1.92246414e-8];hi=[.148000001907,.148000016809,.328251034021]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
