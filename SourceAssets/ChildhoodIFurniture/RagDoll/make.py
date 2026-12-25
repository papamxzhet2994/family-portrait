"""Blender 4.3 | original old handmade rag doll, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.0005m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_RagDoll');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'DollAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'DollSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Real gathered textile dress with seven irregular pleats and a rounded sewn hem.
def dress_shape(name,profiles,tile,n=56):
    verts=[];f=[]
    for j,(z,cx,cy,rx,ry,fold,hem) in enumerate(profiles):
        for i in range(n):
            a=math.tau*i/n
            wave=fold*(.60*math.cos(7*a+.23)+.27*math.cos(4*a-.7)+.13*math.sin(11*a+.2))
            rr=1+wave
            dz=hem*(.65*math.cos(5*a+.6)+.35*math.sin(3*a-.7))
            verts.append((cx+rx*math.cos(a)*rr,cy+ry*math.sin(a)*rr,z+dz))
    for j in range(len(profiles)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple((len(profiles)-1)*n+i for i in range(n))])
    return mesh(name,verts,f,tile,'z',True)
# Little padded legs, tiny red cloth shoes and cream socks, sole contact retained.
for sign in [-1,1]:
    x=sign*.0576; y=.035
    loft('bent cloth stocking',[(.025,x,y,.016,.018),(.041,x,.023,.020,.023),(.061,x,.015,.020,.023),(.079,x*.94,.008,.018,.018),(.090,x*.92,.003,.012,.013)],1,28,.016)
    loft('soft red cloth shoe',[(.0005,x,y,.013,.018),(.005,x,y,.023,.029),(.015,x,y,.026,.034),(.028,x,y-.003,.026,.033),(.038,x,y-.010,.022,.026),(.046,x,y-.016,.014,.017)],3,32,.012)
    swept('soft mary jane shoe strap',[((x-.017,y-.005,.033),.004,.003),((x-.010,y-.003,.040),.004,.003),((x,y-.003,.044),.004,.003),((x+.010,y-.004,.040),.004,.003),((x+.017,y-.005,.032),.004,.003)],3,12)
dress=dress_shape('soft gathered rag-doll dress',[
  (.065,-.001,0,.070,.069,.075,.004),(.071,-.001,0,.080,.080,.075,.004),(.078,-.001,0,.084,.085,.075,.004),(.084,-.001,0,.083,.083,.075,.004),(.110,-.001,.001,.079,.077,.075,.003),
  (.142,.000,.002,.066,.059,.055,.001),(.171,.003,.002,.050,.042,.035,0),
  (.183,.003,.001,.046,.039,.025,0),(.203,.002,0,.049,.043,.030,0),
  (.223,.001,0,.054,.044,.020,0),(.244,0,-.001,.050,.040,.018,0),(.258,0,-.001,.031,.026,.012,0),(.264,0,-.002,.021,.020,.01,0)],0,56)
loft('padded sewn neck',[(.248,0,0,.018,.019),(.260,0,0,.020,.018),(.277,0,0,.019,.018),(.280,0,0,.012,.012)],1,24)
for sign in [-1,1]:
    rise=.004 if sign>0 else -.002
    arm=[((sign*.036,-.002,.242),.017,.020),((sign*.054,.001,.232),.023,.022),
        ((sign*.073,.004,.215),.020,.021),((sign*.090,.006,.193+rise),.017,.018),
        ((sign*.108,.008,.181+rise),.019,.019),((sign*.122,.011,.175+rise),.012,.013),
        ((sign*.126,.013,.173+rise),.0035,.004)]
    swept('soft rag arm',arm,1)
    sleeve=[((sign*.036,-.002,.242),.022,.023),((sign*.051,0,.238),.027,.023),
        ((sign*.066,.002,.226),.026,.025),((sign*.079,.005,.213),.019,.019)]
    swept('gathered puff sleeve',sleeve,0)
    swept('turned light sleeve cuff',[((sign*.074,.005,.218),.019,.019),((sign*.080,.006,.211),.020,.020),((sign*.083,.006,.208),.018,.018)],1,20)
head=loft('linen stuffed head',[
  (.249,0,0,.019,.017),(.255,-.001,.004,.036,.030),(.272,-.002,.007,.052,.044),
  (.295,-.001,.006,.061,.049),(.315,.000,.002,.064,.050),(.337,.001,-.003,.061,.046),
  (.359,.003,-.008,.052,.040),(.373,.004,-.009,.035,.025),(.383,.004,-.010,.007,.007)],1,44,.010)
# Molded dark yarn cap with real soft strand relief, asymmetrical hairline and short shape.
def hair_cap():
    n=56;steps=18;verts=[];f=[]
    for j in range(steps+1):
        t=j/steps
        for i in range(n):
            a=math.tau*i/n;front=max(0,math.sin(a))
            limit=1.86-.75*front+.07*math.sin(a*3+.4)
            u=.018+(limit-.018)*t
            ridge=(1+.024*math.cos(18*a+u*.48)*math.sin(u))
            x=.002+.067*math.sin(u)*math.cos(a)*ridge
            y=-.012+.055*math.sin(u)*math.sin(a)*ridge
            z=.332+.061*math.cos(u)
            verts.append((x,y,z))
    for j in range(steps):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple(steps*n+i for i in range(n))])
    return mesh('shaped sewn brown yarn wig',verts,f,2,'z',True)
hair=hair_cap()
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
# Short swooped yarn fringe follows physical hair/head contours; no floating rod-like ends.
for sign in [-1,1]:
    for j in range(3):
        points=[(sign*(.012+j*.006),.370-j*.002),(sign*(.025+j*.006),.362-j*.002),(sign*(.037+j*.004),.352-j*.002),(sign*(.045+j*.002),.342-j*.002)]
        coords=[(x,front_surface([head,hair],x,z)+.001,z) for x,z in points]
        tube('short attached yarn fringe',coords,.0025,2,10)
# Fabric collar and seams projected to the actual underlying garment surface.
for sign in [-1,1]:
    def collar_outline(t,a):
        x=sign*(.021+.019*t*math.cos(a))
        z=.240+.014*t*math.sin(a)-.003*t*math.cos(a)
        return x,z
    applique('little Peter Pan cloth collar '+str(sign),[dress],collar_outline,1,36)
dress_shape('sewn waist band',[(.165,.003,.002,.051,.041,.035,0),(.170,.003,.002,.053,.043,.030,0),(.177,.003,.002,.051,.043,.030,0),(.181,.003,.002,.047,.040,.025,0)],0,52)
def face_stroke(name,coords,r=.0012,tile=2):
    out=[]
    for x,z in coords:out.append((x,front_surface([head],x,z)+.0012,z))
    return tube(name,out,r,tile,8)
# Small hand-embroidered sleepy eyes and gentle smile, no realistic anatomy.
for sign in [-1,1]:
    xc=sign*.023;zc=.321+(.001 if sign>0 else -.001)
    face_stroke('embroidered sleepy eye',[(xc-.008,zc),(xc-.004,zc-.002),(xc,zc-.002),(xc+.004,zc-.001),(xc+.007,zc+.002)],.0018)
    face_stroke('small embroidered eyelash',[(xc+sign*.006,zc+.001),(xc+sign*.009,zc+.004)],.0010)
face_stroke('little stitched smile',[(-.012,.292),(-.007,.289),(0,.288),(.007,.289),(.012,.292)],.00135)
spheroid('small sewn linen nose',(0,.048,.307),(.007,.007,.007),1,.018,24,10)
for z in [.205,.216]:
    yy=front_surface([dress],0,z)
    spheroid('cloth-covered dress button',(0,yy+.0018,z),(.0045,.0028,.0045),1,.012,20,10)
for j in range(6):
    z=.119+.007*j;x=.002
    p0=(x,front_surface([dress],x,z)+.0008,z)
    p1=(x+.0015,front_surface([dress],x+.0015,z+.004)+.0008,z+.004)
    tube('barely visible running garment stitch',[p0,p1],.00065,1,6)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_RagDoll'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_RagDoll'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.12957522,-.088632695,.0005];hi=[.12957522,.088632710,.393]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
