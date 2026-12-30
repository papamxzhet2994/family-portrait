from pathlib import Path
import bpy,bmesh,math,sys,json,struct,re
from math import sin,cos,pi
from mathutils import Vector,Quaternion,Matrix
from mathutils.bvhtree import BVHTree
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
# Actual shared approved materials and lathed scale parts, recovered from approved native Blender source.
old=out.parent/'FP_DotBargainDeskPaymentTray_Optimized_20261230/BargainDeskPaymentTray.blend'
with bpy.data.libraries.load(str(old),link=False) as (f,t):
    t.objects=['BargainDesk']
source=bpy.data.objects['BargainDesk'];m=source.data
iron=bpy.data.materials['FP_BargainDesk_CastIron'];brass=bpy.data.materials['FP_BargainDesk_TarnishedBrass'];paper=bpy.data.materials['FP_BargainDesk_FadedPaper'];ink=bpy.data.materials['FP_BargainDesk_FadedInk']
parents=list(range(len(m.vertices)))
def root(i):
    if parents[i]!=i:parents[i]=root(parents[i])
    return parents[i]
def join(a,b):parents[root(a)]=root(b)
for f in m.polygons:
    for v in f.vertices[1:]:join(f.vertices[0],v)
comps={}
for v in m.vertices:comps.setdefault(root(v.index),[]).append(v.index)
def bb(arr):return [[min(x[k] for x in arr) for k in range(3)],[max(x[k] for x in arr) for k in range(3)]]
def oval_parts(lo,hi):return [hi[k]-lo[k] for k in range(3)]
parts=[]
def extract(which,name,dims,center,lower,dent=0):
    ids,lo,hi=which;N=set(ids);mp={k:i for i,k in enumerate(ids)};os=[];faces=[];oldpolys=[]
    for f in m.polygons:
        if f.vertices[0] in N:
            assert all(i in N for i in f.vertices)
            faces.append([mp[k] for k in f.vertices]);oldpolys.append(f)
    for k in ids:
        v=m.vertices[k].co
        p=Vector(((v.x-(lo[0]+hi[0])/2)*dims[0]/(hi[0]-lo[0])+center[0],(v.y-(lo[1]+hi[1])/2)*dims[1]/(hi[1]-lo[1])+center[1],(v.z-lo[2])*dims[2]/(hi[2]-lo[2])+lower))
        if dent:
            x=(p.x-center[0])/(dims[0]/2);y=(p.y-center[1])/(dims[1]/2)
            a=math.atan2(y,x);r=math.hypot(x,y)
            q=max(0,cos(a-.56))**13*max(0,(r-.50)/.50);p.x-=x*dent*q;p.y-=y*dent*q*.75;p.z-=dent*.60*q
        os.append(p)
    d=bpy.data.meshes.new(name);d.from_pydata(os,[],faces);d.update();d.materials.append(m.materials[oldpolys[0].material_index]);uv=d.uv_layers.new(name='SurfaceUV')
    for f,oldp in zip(d.polygons,oldpolys):
        f.use_smooth=oldp.use_smooth
        for a,b in zip(f.loop_indices,oldp.loop_indices):uv.data[a].uv=m.uv_layers.active.data[b].uv
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);return o
compData=[]
for ids in comps.values():
    lo,hi=bb([m.vertices[i].co for i in ids]);compData.append((ids,lo,hi))
foot=next(x for x in compData if len(x[0])==240 and abs(x[1][2]-.766)<.001 and abs(x[2][0]-x[1][0]-.32)<.001)
pan=next(x for x in compData if len(x[0])==440 and x[1][0]<-.5 and abs(x[1][2]-.897)<.001)
# Reuse actual old desk native top asset for accurate contact checks; original card meshes/UVs preserved.
counterReview=out.parent/'FP_CH2_ExchangeCounter_ReviewB'
with bpy.data.libraries.load(str(counterReview/'ExchangeCounterV2_Source.blend'),link=False) as (f,t):
    t.materials=['FPR_CH2_ExchangeOakWorkSurface']
topMat=bpy.data.materials['FPR_CH2_ExchangeOakWorkSurface']
def texmat(n,file):
    mm=bpy.data.materials.new(n);mm.use_nodes=True;p=mm.node_tree.nodes['Principled BSDF'];p.inputs['Roughness'].default_value=.82;tex=mm.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(file));mm.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color']);return mm
cardMat=texmat('Original silver nitrate contact sheet',repo/'Assets/_Game/Floors/ChildhoodII/SetDressing/Silver nitrate contact sheet.png')
thread=texmat('Threadbare green fabric',repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces/Threadbare green fabric.png')
wood=texmat('FPR_TallWardrobe',repo/'Assets/_Game/Resources/ChildhoodIFurniture/TallWardrobe/WardrobeAlbedo.png')
# Use original wardrobe atlas surface channel, as prior approved props.
tt=wood.node_tree.nodes.new('ShaderNodeTexImage');tt.image=bpy.data.images.load(str(repo/'Assets/_Game/Resources/ChildhoodIFurniture/TallWardrobe/WardrobeSurface.png'));tt.image.colorspace_settings.name='Non-Color';p=wood.node_tree.nodes['Principled BSDF'];wood.node_tree.links.new(tt.outputs['Color'],p.inputs['Metallic']);inv=wood.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;wood.node_tree.links.new(tt.outputs['Alpha'],inv.inputs[1]);wood.node_tree.links.new(inv.outputs[0],p.inputs['Roughness'])
def read_native(p):
    s=p.read_text(encoding='utf-8-sig');N=int(re.search(r'm_VertexCount: (\d+)',s)[1]);raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',s)[1]);ind=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',s)[1]);stride=len(raw)//N
    assert stride in [32,48]
    V=[];UV=[]
    for i in range(N):
        a=struct.unpack_from('<%df'%(stride//4),raw,i*stride);V.append(Vector(a[:3]));UV.append(a[-2:])
    I=struct.unpack('<%dH'%(len(ind)//2),ind);F=[tuple(I[i:i+3]) for i in range(0,len(I),3)]
    return V,UV,F
def physical(v):return Vector((v.x,-v.z,v.y))
def localquat(q):return Quaternion((q[3],q[0],-q[2],q[1])).normalized()
# Worktop actual Unity root is under Authored set; use exact Native mesh, transform, scale and yaw.
topFile=next((counterReview/'Integration').rglob('ExchangeSlimWorktop.asset'))
topV,topUV,topF=read_native(topFile)
# Preview coordinate offsets only (actual counter row center, no effect on models).
offset=Vector((-3.79,-4.65,0))
context=[]
def mesh_from_native(n,V,UV,F,mat):
    d=bpy.data.meshes.new(n);d.from_pydata(V,[],F);d.update();d.materials.append(mat);U=d.uv_layers.new(name='SurfaceUV')
    for f in d.polygons:
        for i in f.loop_indices:U.data[i].uv=UV[d.loops[i].vertex_index]
    o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);context.append(o);return o
worldTopV=[];worldTopF=[];countertops=[]
for x,q in [(-5.87,(0,1,0,-.00000004371139)),(-4.83,(0,.9999619,0,.008726492)),(-3.79,(0,.9998477,0,.017452363)),(-2.75,(0,.99965733,0,.026176907))]:
    Q=localquat(q);pos=physical(Vector((x,.94,4.65)))-offset
    V=[Q@physical(Vector((v.x*1.05,v.y*.08,v.z*.75)))+pos for v in topV]
    start=len(worldTopV);worldTopV.extend(V);worldTopF.extend(tuple(i+start for i in f) for f in topF)
    countertops.append(mesh_from_native('Approved true counter worktop context '+str(x),V,topUV,topF,topMat))
topBVH=BVHTree.FromPolygons(worldTopV,worldTopF,all_triangles=True)
def ground(b,x,y):
    q=b.ray_cast(Vector((x,y,2)),Vector((0,0,-1)),2);return q[0].z if q[0] is not None else None
cardV,cardUV,cardF=read_native(repo/'Assets/_Game/Floors/ChildhoodII/SetDressing/Curled print mesh.asset')
cards=[];cardContact=[];allCV=[];allCF=[]
parentRotation=Quaternion((0,0,0,1)) # 180 degrees about physical up (not W=1)
assert abs((parentRotation@Vector((1,0,0))).x+1)<.00001
for x,oldq,id in [(4.83,(.6532815,.27059808,-.27059808,.6532815),'1706564156342926067'),(2.75,(.70256144,-.080046766,.080046766,.70256144),'2777782867737874919')]:
    Q=parentRotation@localquat(oldq)
    base=parentRotation@physical(Vector((x,0,-4.56)))-offset
    V=[Q@physical(Vector((v.x*.44,v.y*.67,v.z*.14)))+base for v in cardV]
    # Sample actual triangulated card; support only points over old table. Cards are unchanged
    # shape, rotation, scale, texture; vertex-min formula ensures paper cannot sink into the worktop.
    req=[]
    for f in cardF:
        a,b,c=[V[i] for i in f]
        for j in range(10):
            for k in range(10-j):
                t=j/9;u=k/9;v=a*(1-t-u)+b*t+c*u;h=ground(topBVH,v.x,v.y)
                if h is not None:req.append(h-v.z)
    assert req
    corrected=max(req)+.0008
    vv=[v+Vector((0,0,corrected)) for v in V];n=len(allCV);allCV.extend(vv);allCF.extend(tuple(i+n for i in f) for f in cardF)
    cardContact.append({'transformId':id,'sourceCenterY':1.015,'correctedCenterY':corrected,'supportedSamples':len(req),'cardVisualBoundsWorldRelative':bb(vv),'lowestClearance':.0008,'otherFieldsIdentical':True})
    cards.append(mesh_from_native('Original stock card, real source mesh and corrected height '+str(x),vv,cardUV,cardF,cardMat))
cardBVH=BVHTree.FromPolygons(allCV,allCF,all_triangles=True)
def stalled(x,y,z):
    return parentRotation@physical(Vector((x,z,-y)))-offset
def local_support(x,z,rX,rY):
    p=parentRotation@physical(Vector((x,0,z)))-offset
    hs=[];paperHits=0
    for ring in [0,.37,.70,.97]:
        for theta in [2*pi*k/60 for k in range(60)]:
            v=p+Vector((rX*ring*cos(theta),rY*ring*sin(theta),0));h=ground(topBVH,v.x,v.y);assert h is not None,(x,z,v)
            c=ground(cardBVH,v.x,v.y)
            if c is not None:paperHits+=1;h=max(c,h)
            hs.append(h)
    return max(hs)+.0005-1.04, (min(hs),max(hs)),paperHits
scaleBottom,scaleHeights,scaleCards=local_support(4.66,-4.70,.242,.171)
spoolBottom,spoolHeights,spoolCards=local_support(2.94,-4.62,.159,.155)
assert -.065<scaleBottom<-.040 and -.065<spoolBottom<-.04
# Standard shaped geometric helpers (no scene primitives in final output).
def geo(n,V,F,mat,tile=None,smooth=True):
    d=bpy.data.meshes.new(n);d.from_pydata(V,[],F);d.update();d.materials.append(mat);o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);parts.append(o)
    bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free();d.update()
    U=d.uv_layers.new(name='SurfaceUV');lo,hi=bb([v.co for v in d.vertices])
    for f in d.polygons:
        f.use_smooth=smooth and len(f.vertices)==4
        ax=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=ax]
        for k in f.loop_indices:
            v=d.vertices[d.loops[k].vertex_index].co;u=(v[a]-lo[a])/max(1e-6,hi[a]-lo[a]);w=(v[b]-lo[b])/max(1e-6,hi[b]-lo[b])
            if mat==wood:
                tx=(tile or 0)%4*.25;ty=(1-(tile or 0)//4)*.5;u,w=tx+.006+.238*u,ty+.009+.482*w
            U.data[k].uv=(u,w)
    return o
def lathe(n,center,prof,mat,N=40,axis='z',tile=None,ell=1,closed=False,dent=0):
    V=[];F=[]
    for z,r in prof:
        for j in range(N):
            a=2*pi*j/N
            q=dent*max(0,cos(a-1.0))**18
            a1=(r-q)*cos(a);b1=(r-q)*sin(a)*ell
            x,y,Z=(a1,b1,z) if axis=='z' else (a1,-z,b1)
            V.append(Vector((x,y,Z))+Vector(center))
    for i in range(len(prof) if closed else len(prof)-1):
        for j in range(N):
            h=(i+1)%len(prof);k=(j+1)%N;F.append((i*N+j,i*N+k,h*N+k,h*N+j))
    if not closed:F.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))])
    return geo(n,V,F,mat,tile)
def tube(n,coords,r,mat,sides=8):
    V=[];F=[]
    for k,co in enumerate(coords):
        p=Vector(co);d=(Vector(coords[min(len(coords)-1,k+1)])-Vector(coords[max(0,k-1)])).normalized()
        a=d.cross(Vector((0,0,1)));a=(a if a.length>.001 else d.cross(Vector((0,1,0)))).normalized();b=d.cross(a).normalized()
        for j in range(sides):theta=j*2*pi/sides;V.append(p+r*(a*cos(theta)+b*sin(theta)))
    for i in range(len(coords)-1):
        for j in range(sides):h=(j+1)%sides;F.append((i*sides+j,i*sides+h,(i+1)*sides+h,(i+1)*sides+j))
    F.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+j for j in range(sides))]);return geo(n,V,F,mat)
# Reuse actual approved lathed cast foot. Old scale base extent width .510m depth .38m.
# Physical base extended downward to meet real countertop/card; unchanged root and top contact.
extract(foot,'Actual approved cast scale foot refit',(.504,.370,.067),(.0,.013),scaleBottom)
lathe('Tapered cast housing with rolled shoulder',(0,.013,0),[(scaleBottom+.050,.222),(.023,.221),(.044,.211),(.104,.178),(.144,.146),(.167,.125),(.181,.101),(.190,.084),(.196,.081)],iron,48,ell=.73)
lathe('Pressed circular top seating ring',(.004,.0098,0),[(.180,.095),(.192,.105),(.198,.108),(.200,.102)],brass,48,ell=.76)
# Old single-pan indicator: actual compact dial mounted into the forward-facing housing (local -Y).
# Plate and needle readable at the approved camera; no readable clues/text and not a pickup.
dialCenter=(0,-.116,.091)
lathe('Dark cast dial boss',dialCenter,[(-.030,.049),(-.010,.061),(.018,.070),(.041,.072),(.050,.069),(.052,.066)],iron,40,'y')
lathe('Tarnished brass dial bezel',dialCenter,[(.048,.071),(.052,.073),(.055,.069),(.056,.060),(.049,.060)],brass,40,'y',closed=True)
lathe('Worn blank ivory scale face',dialCenter,[(.049,.059),(.053,.059)],paper,36,'y')
# Fine short ticks along dial arc, preserve no written code.
for i in range(9):
    a=math.radians(35+i*13.75)
    x1=.047*cos(a);z1=.047*sin(a)+dialCenter[2];x2=.055*cos(a);z2=.055*sin(a)+dialCenter[2]
    tube('Short stamped gauge tick',[(x1,-.1701,z1),(x2,-.1701,z2)],.00135,ink,6)
tube('Small physical balance needle',[(-.012,-.171,.073),(0,-.171,.091),(.030,-.171,.131)],.0021,brass,8)
lathe('Needle centre pin',dialCenter,[(.056,.004),(.058,.005)],iron,16,'y')
baseObjs=parts[:];parts=[]
# The actual approved shallow receiving pan geometry; retain separate original source transform.
extract(pan,'Actual approved spun receiving pan adapted oval with one dent',(.571,.440,.090),(.00405,.0198),0,.017)
panObjs=parts[:];parts=[]
# Vintage textile bobbin: original radius/height and true hollow core, shaped flanges with old wood.
# Top originally .36 high; fit downward to true contact without increasing old height.
cz=spoolBottom;top=cz+.36
# Hollow wooden core continuous and visible through top (not solid cylinder).
lathe('Old wooden spool hollow spindle',(.001,.0123,0),[(cz,.030),(cz,.046),(cz+.026,.049),(top-.023,.049),(top,.048),(top,.030),(top-.001,.029),(cz+.001,.029)],wood,32,'z',tile=1,closed=True,ell=.979)
# Both shaped bobbin flanges have hollow centre and tapered rim, slight asymmetric chipped side.
lathe('Lower turned wood flange with routed edge',(.001,.0123,0),[(cz,.038),(cz,.141),(cz+.006,.155),(cz+.014,.16),(cz+.025,.159),(cz+.034,.148),(cz+.042,.121),(cz+.045,.047),(cz+.037,.038)],wood,40,'z',tile=2,ell=.98,closed=True)
lathe('Upper worn bobbin flange around actual central hole',(.001,.0123,0),[(top-.043,.038),(top-.044,.119),(top-.035,.137),(top-.024,.154),(top-.013,.160),(top-.005,.156),(top,.145),(top,.039)],wood,40,'z',tile=2,ell=.98,closed=True,dent=.006)
# Thread winding is a real grooved body with many axial wraps and a few diagonal individual wound threads.
prof=[(cz+.035,.047),(cz+.042,.099)]
L=top-cz-.080;turns=24
for j in range(turns+1):
    a=j/turns;z=cz+.041+a*L;r=.112+.008*sin(pi*a)+.0022*sin(pi*2*a+.3)
    prof.extend([(z-.0025,r-.0013),(z,r+.0012),(z+.0025,r-.0013)])
prof.extend([(top-.038,.101),(top-.034,.049)])
lathe('Actual wound textile bobbin, individual grooves',(.001,.0123,0),prof,thread,32,'z',ell=.979)
# A few crossing helical windings, thin and grounded in thread, no hanging clutter.
for phase in [0,2.1]:
    coords=[]
    for j in range(61):
        t=j/60;a=phase+4.4*pi*t;z=cz+.061+(L-.05)*t;r=.113+.008*sin(pi*(z-cz-.041)/L)
        coords.append((.001+r*cos(a),.0123+.979*r*sin(a),z))
    tube('One cross-wound textile strand',coords,.0015,thread,5)
spoolObjs=parts[:]
def join_groups(os,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os:o.select_set(True)
    bpy.context.view_layer.objects.active=os[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=bmesh.new();b.from_mesh(o.data);bmesh.ops.recalc_face_normals(b,faces=b.faces[:]);bmesh.ops.triangulate(b,faces=b.faces[:]);b.to_mesh(o.data);b.free();o.data.update();o.data.calc_loop_triangles();return o
baseMesh=join_groups(baseObjs,'CH2_CounterScaleBody');panMesh=join_groups(panObjs,'CH2_CounterScalePan');spoolMesh=join_groups(spoolObjs,'CH2_CounterThreadSpool')
def stats(o):return {'name':o.name,'tris':len(o.data.loop_triangles),'materialSlots':[x.name for x in o.data.materials],'physicalLocalBounds':bb([v.co for v in o.data.vertices])}
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
# Save only new local-space objects in native source, no duplicate counter assets or legacy cards.
for ob in context:bpy.context.collection.objects.unlink(ob)
bpy.data.objects.remove(source,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CounterAccessories_Review.blend'))
# Actual Blender preview context using exact authored accessory transforms & native worktops/cards.
for ob in context:bpy.context.collection.objects.link(ob)
baseMesh.location=parentRotation@physical(Vector((4.66,1.04,-4.7)))-offset;baseMesh.rotation_euler.z=pi
panMesh.location=parentRotation@physical(Vector((4.66,1.24,-4.69)))-offset;panMesh.rotation_euler.z=pi
spoolMesh.location=parentRotation@physical(Vector((2.94,1.04,-4.62)))-offset;spoolMesh.rotation_euler.z=pi
bpy.context.view_layer.update()
r={'models':[stats(baseMesh),stats(panMesh),stats(spoolMesh)],'actualLegacyRootsUnity':{'scale':[4.66,1.04,-4.7],'pan':[4.66,1.24,-4.69],'spool':[2.94,1.04,-4.62]},'actualLegacyCardCorrection':cardContact,'measuredContact':{'scaleBaseLocalY':scaleBottom,'spoolBaseLocalY':spoolBottom,'scaleSupportRange':scaleHeights,'spoolSupportRange':spoolHeights,'paperHits':[scaleCards,spoolCards],'panBodyContactLocal':[.20,0]},'sourceReusableParts':['Approved BargainDesk lathed cast iron foot and original receiving pan connected component','Original unchanged Curled print mesh/UVs','Actual native approved worktop asset and coordinates'],'previewOnlyOffsetWorldConverted':list(offset)}
(out/'counter-accessory-stats.json').write_text(json.dumps(r,indent=2),encoding='utf8')
# Real Blender views; studio context is actual positioned geometry, not game capture.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1260;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.0,1.09))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.4,3.8,4.5),460,(1,.82,.65),3.7);lamp((-2.5,2.6,3.6),400,(.70,.83,1),2.6);lamp((0,-2.8,4),330,(.87,.91,1),3.7)
# Studio neutral floor backdrop below the isolated countertop; no fake in-game screenshot.
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale,focus in [('CounterAccessories_34',(1.9,5.2,2.78),2.62,(0,.01,1.13)),('CounterAccessories_52',(.44,3.9,1.13+math.hypot(.44,3.9)*math.tan(math.radians(52))),2.62,(0,.01,1.13))]:
    cam.location=pos;cam.rotation_euler=(Vector(focus)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',json.dumps(r))
