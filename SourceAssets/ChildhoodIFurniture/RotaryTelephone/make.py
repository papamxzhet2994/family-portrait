"""Blender 4.3 | original vintage domestic red Bakelite rotary telephone, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.2055m handset top. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_RotaryTelephone');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'PhoneAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'PhoneSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
    return mesh(name,verts,f,tile,grain,name in {'sculpted lower Bakelite body','thin lower case seam','raised receiver cradle','rounded receiver cup cap'})
# Red Bakelite telephone and warm ivory rotary dial. Main shell retains original
# broad rectangular footprint but shoulders roll smoothly into the raised top.
molding('dark rubber underside',(0,0,0),[(-.001,.239,.205,.020),(.004,.252,.216,.022),(.010,.255,.219,.023),(.016,.253,.217,.022)],1,'z','x',steps=6)
molding('sculpted lower Bakelite body',(0,0,0),[(.012,.253,.217,.023),(.020,.255,.219,.024),(.032,.254,.217,.025),(.078,.249,.209,.027),(.096,.243,.199,.028),(.109,.231,.188,.027),(.120,.213,.173,.026),(.129,.197,.159,.024)],0,'z','x',steps=6)
molding('thin lower case seam',(0,0,0),[(.017,.252,.215,.024),(.019,.255,.219,.024),(.022,.253,.217,.024)],1,'z','x',steps=6)
# Both rear cradles are physically shaped and hold handset cups rather than
# a visually floating receiver. Swept hollow shoulders and collar rings.
for x in [-.102,.102]:
    molding('raised receiver cradle',(x,-.063,0),[(.101,.065,.067,.017),(.119,.072,.076,.018),(.130,.066,.070,.019),(.140,.050,.057,.018)],0,'z','x',steps=6)
    molding('dark cradle seating insert',(x,-.063,0),[(.136,.055,.058,.018),(.141,.057,.061,.019),(.144,.049,.051,.016)],1,'z','x',steps=6)
# Real curved continuous handset, each cross section sculpted independently.
# Round broad ear/mouth cups, recessed waist, arched weighted handgrip.
def handset():
    prof=[(-.153,.016,.159,.023),(-.151,.025,.160,.030),(-.146,.033,.162,.038),(-.137,.037,.162,.042),(-.119,.037,.164,.040),(-.101,.034,.165,.037),(-.087,.029,.171,.029),(-.070,.025,.178,.024),(-.048,.024,.181,.023),(-.025,.024,.1835,.022),(0,.024,.1835,.022),(.025,.024,.1835,.022),(.048,.024,.181,.023),(.070,.025,.178,.024),(.087,.029,.171,.029),(.101,.034,.165,.037),(.119,.037,.164,.040),(.137,.037,.162,.042),(.146,.033,.162,.038),(.151,.025,.160,.030),(.153,.016,.159,.023)]
    v=[];f=[];N=20
    for x,ry,zc,rz in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((x,-.064+ry*math.cos(a),zc+rz*math.sin(a)))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh('sculpted arched continuous handset',v,f,0,'x',True)
handset()
# Moulded separate rounded receiver cups and subtle dark screw seams.
for x in [-.117,.117]:
    molding('receiver cup dark sealing ring',(x,-.064,0),[(.120,.059,.059,.023),(.124,.063,.063,.024),(.130,.064,.064,.024),(.133,.059,.059,.022)],1,'z','x',steps=6)
    molding('rounded receiver cup cap',(x,-.064,0),[(.119,.053,.054,.021),(.122,.061,.061,.023),(.127,.061,.061,.023),(.132,.056,.055,.021)],0,'z','x',steps=6)
    for yy in [-.075,-.064,-.053]:
        box('small recessed receiver vent',(x,yy,.1197),(.019,.003,.001),1,'x',.0004,2)
# Dial pedestal and underlay. Actual plate positions retain y=.031 center and
# original upper face within outer .075m radius. Number plate is revealed through holes.
def circular(name,cx,cy,prof,tile,N=52,smooth=True):
    v=[];f=[]
    for z,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'x',smooth)
def circular_ring(name,cx,cy,prof,tile,N=52):
    v=[];f=[]
    for z,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
    for j in range(len(prof)):
        k=(j+1)%len(prof)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    return mesh(name,v,f,tile,'x',True)
cy=.031
circular('raised red dial pedestal',0,cy,[(.108,.071),(.118,.0765),(.128,.0765),(.134,.0735)],0)
circular_ring('dark dial seating gasket',0,cy,[(.129,.071),(.131,.075),(.135,.075),(.137,.072),(.137,.067),(.130,.067)],1)
circular('cream printed stationary number plate',0,cy,[(.133,.069),(.144,.069),(.1465,.0688)],3)
# Actual annular finger wheel. Ten holes through ONE manifold perforated plate.
# Shared radial boundaries between sectors; true rounded hole walls, beveled
# entrance to each hole and open center for the directory label.
def fingerwheel():
    N=10;r1=.033;r2=.073;rc=.0515;h=.0104;v=[];f=[];ids={}
    def point(r,a,z):
        x=r*math.cos(a);y=cy+r*math.sin(a)
        return vert(x,y,z)
    def vert(x,y,z):
        key=tuple(round(q,9) for q in (x,y,z))
        if key not in ids:ids[key]=len(v);v.append((x,y,z))
        return ids[key]
    da=math.tau/N/2
    for i in range(N):
        a=math.tau*i/N
        polar=[(r2,a-da+2*da*k/4) for k in range(5)]+[((r1+r2)/2,a+da)]+[(r1,a+da-2*da*k/4) for k in range(5)]+[((r1+r2)/2,a-da)]
        M=len(polar);mx=rc*math.cos(a);my=cy+rc*math.sin(a)
        aa=[math.atan2(cy+r*math.sin(q)-my,r*math.cos(q)-mx) for r,q in polar]
        out=[[point(r,q,z) for r,q in polar] for z in (.149,.1545)]
        hol=[[vert(mx+hr*math.cos(q),my+hr*math.sin(q),z) for q in aa] for z,hr in [(.149,h+.001),(.150,h),(.1525,h),(.1545,h+.0015)]]
        for j in range(M):
            k=(j+1)%M
            f.append((out[0][j],out[0][k],hol[0][k],hol[0][j]))
            f.append((out[1][j],out[1][k],hol[3][k],hol[3][j]))
            for ii in range(3):f.append((hol[ii][j],hol[ii][k],hol[ii+1][k],hol[ii+1][j]))
            if polar[j][0]==polar[k][0] and polar[j][0] in [r1,r2]:f.append((out[0][j],out[0][k],out[1][k],out[1][j]))
    return mesh('open ten hole annular rotary finger wheel',v,f,2,'x',False)
fingerwheel()
# Smooth edge rounds sit just outside the perforated annulus edges.
circular_ring('rounded outer dial rim',0,cy,[(.148,.0718),(.148,.073),(.1495,.075),(.152,.075),(.1545,.073),(.155,.0718)],2)
circular_ring('inner rolled dial rim',0,cy,[(.148,.033),(.148,.0347),(.1495,.0355),(.152,.0355),(.1545,.034),(.155,.033)],2)
# Removable center paper directory label, beneath a soft polished retaining ring.
circular('directory center card',0,cy,[(.139,.032),(.147,.032),(.150,.031)],4)
circular_ring('center retaining ring',0,cy,[(.146,.029),(.146,.033),(.150,.033),(.152,.031),(.152,.029)],2)
# True small finger-stop tab at bottom-right. Not a printed stop mark.
def cable_tube(name,coords,radii,tile,N=10):
    v=[];f=[]
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((0,0,1)));n=(n if n.length>.01 else t.cross(Vector((1,0,0)))).normalized();b=t.cross(n).normalized()
        for j in range(N):
            a=math.tau*j/N;v.append(pt+radii[i]*(n*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(N):
            a=i*N+j;c=i*N+(j+1)%N;f.append((a,c,c+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(coords)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'x',True)
cable_tube('bent nickel finger stop',[(.070,.063,.140),(.075,.064,.146),(.074,.067,.156),(.069,.067,.160),(.061,.067,.160)],[.0042,.0042,.0041,.0039,.0036],5,12)
# Fully continuous black curly cord follows an arc beside the phone and rises
# into receiver. It stays above floor and within legacy x/y/z AABB.
# Swept helix along a smoothed centerline; one watertight cable, no disconnected rings.
ctrl=[Vector(p) for p in [(.121,.014,.017),(.150,.022,.017),(.169,.001,.017),(.169,-.040,.018),(.154,-.070,.023),(.143,-.083,.062),(.145,-.079,.132)]]
def spline(u):
    i=min(len(ctrl)-2,int(u*(len(ctrl)-1)));t=u*(len(ctrl)-1)-i
    p0=ctrl[max(0,i-1)];p1=ctrl[i];p2=ctrl[i+1];p3=ctrl[min(len(ctrl)-1,i+2)]
    return .5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t)
coords=[];r=[]
for i in range(193):
    u=i/192;p=spline(u);t=(spline(min(1,u+.001))-spline(max(0,u-.001))).normalized()
    n=t.cross(Vector((0,0,1)));n=(n if n.length>.02 else t.cross(Vector((0,1,0)))).normalized();b=t.cross(n).normalized()
    amp=.0086*min(1,u/.08,(1-u)/.055)
    a=math.tau*8.6*u;coords.append(p+amp*(n*math.cos(a)+b*math.sin(a)));r.append(.0027)
cable_tube('continuous moulded coiled cord',coords,r,1,8)
# Original body-side and handset strain reliefs.
cable_tube('body cord strain relief',[(.116,.014,.017),(.127,.014,.017),(.134,.017,.017)],[.006,.0054,.0035],1,12)
cable_tube('handset cord strain relief',[(.145,-.079,.128),(.145,-.079,.137),(.144,-.078,.144)],[.004,.005,.006],1,12)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%3)/3;oy=(1-tile//3)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            if tile in (3,4):
                if a==2:uu=1-uu;vv=1-vv
                else:uu=.008+.02*uu;vv=.008+.02*vv  # blank edge of paper, never duplicate printed digits on its side
            uv.data[li].uv=(ox+.006+(.333333-.012)*uu,oy+.009+.482*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_RotaryTelephone'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_RotaryTelephone'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.152999997139,-.109499990940,-.001000015298];hi=[.182609498501,.109500013292,.205500021577]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
