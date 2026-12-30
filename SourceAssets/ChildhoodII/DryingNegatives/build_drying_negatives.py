import bpy,bmesh,math,sys,re,struct,json
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector
out=Path(__file__).parent
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game/Floors/ChildhoodII/Tableaux/Drying negatives-Silver nitrate contact sheet.asset').is_file())
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else repo/'Builds/FP_CH2_DryingNegatives_ReviewB'
out.mkdir(parents=True,exist_ok=True)
root=repo/'Assets/_Game/Floors/ChildhoodII'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def read_native(path):
    s=path.read_text(encoding='utf8')
    data=bytes.fromhex(re.search(r'^    _typelessdata: ([0-9a-f]+)$',s,re.M)[1])
    N=int(re.search(r'^    m_VertexCount: (\d+)$',s,re.M)[1]);assert len(data)==32*N
    idx=bytes.fromhex(re.search(r'^  m_IndexBuffer: ([0-9a-f]+)$',s,re.M)[1])
    indices=struct.unpack('<%dH'%(len(idx)//2),idx);faces=[tuple(indices[i:i+3]) for i in range(0,len(indices),3)]
    p=[struct.unpack_from('<8f',data,i*32) for i in range(N)]
    # Unity X/Y/Z -> Blender X/-Z/Y. Exact original UVs are copied.
    return [Vector((x,-z,y)) for x,y,z,nx,ny,nz,u,v in p],[(u,v) for x,y,z,nx,ny,nz,u,v in p],faces
def mat(n,c,rough):
    m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=(*c,1);p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;return m,p
wood,wbs=mat('Existing Washed ash veneer',(1,1,1),.68)
tx=wood.node_tree.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(repo/'Assets/_Game/Art/Environment/Apartment/Washed ash veneer.png'));wood.node_tree.links.new(tx.outputs['Color'],wbs.inputs['Base Color'])
surf=wood.node_tree.nodes.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(repo/'Assets/_Game/Art/Environment/Finishes/Timber Surface.png'));surf.image.colorspace_settings.name='Non-Color'
inv=wood.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;wood.node_tree.links.new(surf.outputs['Alpha'],inv.inputs[1]);wood.node_tree.links.new(inv.outputs[0],wbs.inputs['Roughness'])
nm=wood.node_tree.nodes.new('ShaderNodeTexImage');nm.image=bpy.data.images.load(str(repo/'Assets/_Game/Art/Environment/Finishes/Timber Relief.png'));nm.image.colorspace_settings.name='Non-Color'
norm=wood.node_tree.nodes.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=.8;wood.node_tree.links.new(nm.outputs['Color'],norm.inputs['Color']);wood.node_tree.links.new(norm.outputs[0],wbs.inputs['Normal'])
metal,mbs=mat('Existing Cold cast iron',(.19,.235,.252),.88)
paper,pbs=mat('Existing Silver nitrate contact sheet',(1,1,1),.88)
negTex=paper.node_tree.nodes.new('ShaderNodeTexImage');negTex.image=bpy.data.images.load(str(root/'SetDressing/Silver nitrate contact sheet.png'));paper.node_tree.links.new(negTex.outputs['Color'],pbs.inputs['Base Color'])
# The six old warped photographs are imported from their actual serialized Mesh.asset.
# They are not generated or altered. This preview uses the same UV/geometry and artwork.
oldv,olduv,oldf=read_native(root/'Tableaux/Drying negatives-Silver nitrate contact sheet.asset')
assert len(oldv)==336
d=bpy.data.meshes.new('Original six contact sheets: preview copy only');d.from_pydata(oldv,[],oldf);d.update();phot=bpy.data.objects.new('Original contact-sheet negatives unchanged',d);bpy.context.collection.objects.link(phot);d.materials.append(paper)
uv=d.uv_layers.new(name='Source UV, unchanged')
for l in d.loops:uv.data[l.index].uv=olduv[l.vertex_index]
# The first seven vertices of each 56-vertex authored sheet are the physical top edge.
tops=[]
for i in range(6):
    top=oldv[i*56:i*56+7];center=sum(top,Vector())/7;t=(top[-1]-top[0]).normalized()
    assert abs(center.z-1.32)<.00001
    tops.append((center,t))
oldParts=[]
for name in ['Cold cast iron','Washed ash veneer','Silver nitrate contact sheet']:
    oldParts+=read_native(root/('Tableaux/Drying negatives-'+name+'.asset'))[0]
lo=[min(x[i] for x in oldParts) for i in range(3)];hi=[max(x[i] for x in oldParts) for i in range(3)]
woodparts=[];metalparts=[];allnew=[]
def assign(o,m,grain='z',smooth=False):
    d=o.data;d.materials.append(m);d.update()
    uv=d.uv_layers.new(name='World grain')
    lo1=[min(v.co[k] for v in d.vertices) for k in range(3)];hi1=[max(v.co[k] for v in d.vertices) for k in range(3)]
    for p in d.polygons:
        if smooth:p.use_smooth=len(p.vertices)==4
        axis=max(range(3),key=lambda j:abs(p.normal[j]));a={'x':0,'y':1,'z':2}.get(grain,2);axes=[i for i in range(3) if i!=axis]
        v=a if a in axes else axes[1];u=next(i for i in axes if i!=v)
        for li in p.loop_indices:
            x=d.vertices[d.loops[li].vertex_index].co;uu=(x[u]-lo1[u])/max(hi1[u]-lo1[u],1e-8);vv=(x[v]-lo1[v])/max(hi1[v]-lo1[v],1e-8)
            uv.data[li].uv=(uu,vv)
    (woodparts if m==wood else metalparts).append(o);allnew.append(o);return o
def mesh(n,v,f,m,grain='z',smooth=False):
    d=bpy.data.meshes.new(n);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o)
    bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
    return assign(o,m,grain,smooth)
def rounded(w,h,r,steps=4):
    pts=[];rx=w/2;ry=h/2
    for sx,sy,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
        for j in range(steps+1):
            t=math.radians(offset+j*90/steps)
            pts.append((sx*(rx-r)+r*cos(t),sy*(ry-r)+r*sin(t)))
    return pts
def wooden_profile(n,x,y,sections,grain='z'):
    v=[];f=[];K=20
    for z,w,h,r,dx,dy in sections:v.extend([(x+dx+u,y+dy+w1,z) for u,w1 in rounded(w,h,r)])
    for i in range(len(sections)-1):
        for j in range(K):f.append((i*K+j,i*K+(j+1)%K,(i+1)*K+(j+1)%K,(i+1)*K+j))
    f.extend([tuple(reversed(range(K))),tuple((len(sections)-1)*K+j for j in range(K))])
    return mesh(n,v,f,wood,grain,False)
def tube(n,pts,r,m=metal,N=10):
    pts=[Vector(p) for p in pts];v=[];f=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        a=d.cross(Vector((0,0,1)));a=(a if a.length>.001 else d.cross(Vector((1,0,0)))).normalized();b=d.cross(a).normalized()
        for j in range(N):q=j*2*pi/N;v.append(p+r*(a*cos(q)+b*sin(q)))
    for i in range(len(pts)-1):
        for j in range(N):f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    f.extend([tuple(reversed(range(N))),tuple((len(pts)-1)*N+j for j in range(N))])
    return mesh(n,v,f,m,'z',True)
# Two physical freestanding side-frame uprights; exact existing upright positions.
# Shallow perpendicular feet fit inside the old total silhouette and don't create new routes/obstacles.
for side in [-1,1]:
    x=side*1.14;y=-.049
    # small profiled rounded wooden post, no raw cube rendering.
    wooden_profile('Ash upright with real turned shoulder',x,y,
        [(0.019,.051,.069,.004,0,0),(.035,.058,.075,.005,0,0),(.152,.054,.072,.005,0,0),
         (.23,.052,.066,.005,0,0),(.72,.049,.061,.004,-side*.002,0), (1.29,.052,.067,.005,-side*.004,.002),
         (1.43,.055,.073,.005,-side*.004,.002),(1.54,.057,.076,.006,-side*.004,.002),
         (1.569,.050,.070,.006,-side*.004,.002)])
    wooden_profile('Old mortised drying-rack shoe',x,-.029,
        [(0,.054,.215,.013,0,0),(.009,.058,.221,.015,0,0),(.027,.056,.213,.013,0,0),(.038,.051,.196,.010,0,0)],'y')
    # Twinned short joinery buttresses within the existing front/back footprint. Keep lower span empty.
    for sign in [-1,1]:
        tube('Rounded ash knee brace',[(x,y,.17),(x,y+sign*.044,.070),(x,-.029+sign*.084,.036)],.016,wood,8)
    # Real metal endplates/eyelet at the wire anchor, screwed into the post.
    h=1.47 if side<0 else 1.51
    tube('Recessed eye screw seated into post',[(x,-.053,h),(x-side*.016,-.045,h),(x-side*.028,-.033,h)],.008,metal,12)
    # Eye ring around the cable in the YZ plane.
    eyepts=[(x-side*.027,-.032+.019*cos(2*pi*j/24),h+.019*sin(2*pi*j/24)) for j in range(25)]
    tube('Cold forged suspension eyelet',eyepts,.0056,metal,10)
# Smooth loaded steel line, sagging deliberately under six prints, physically passes through each eye.
def clamp(t):return max(0,min(1,t))
def wire_at(x):
    L=-1.113;R=1.113;t=clamp((x-L)/(R-L));return Vector((x,-.032+.009*sin(pi*t),1.47+.04*t-.105*4*t*(1-t)))
line=[wire_at(-1.113+2.226*j/64) for j in range(65)]
tube('Loaded sagging steel suspension wire',line,.0075,metal,12)
# Spiral line tension sleeves adjacent to the existing anchors; subtle real hardware, no decoration.
for side in [-1,1]:
    p=wire_at(side*1.065);coords=[]
    for j in range(33):
        t=j/32;x=side*(1.025+.055*t);q=wire_at(x);a=t*4*pi
        coords.append((q.x,q.y+.013*cos(a),q.z+.013*sin(a)))
    tube('Tiny screw-tension spring at anchor',coords,.004,metal,8)
# Six original photo top edges drive the jaw position exactly. Physically pinched clips have
# two formed steel straps, actual pivot/spring and curved drop to the sagging wire.
for i,(c,T) in enumerate(tops):
    N=Vector((-T.y,T.x,0)).normalized();Z=Vector((0,0,1))
    def point(u,n,z):return c+u*T+n*N+z*Z
    for side in [-1,1]:
        # Each pinched plate is a closed formed solid strip, not a single rectangular iron block.
        v=[];f=[]
        rows=[(-.008,.016,.004),(.006,.018,.005),(.020,.021,.010),(.036,.019,.013),(.046,.015,.010)]
        for z,w,n in rows:
            v.extend([point(-w,side*n-.002,z),point(w,side*n-.002,z),point(w,side*n+.002,z),point(-w,side*n+.002,z)])
        for k in range(len(rows)-1):
            for j in range(4):f.append((4*k+j,4*k+(j+1)%4,4*(k+1)+(j+1)%4,4*(k+1)+j))
        f.extend([tuple(reversed(range(4))),tuple(4*(len(rows)-1)+j for j in range(4))])
        mesh('Stamped spring clip jaw %s %d'%(side,i),v,f,metal)
    pivot=point(0,0,.026)
    tube('Clip hinge pin %d'%i,[pivot-T*.024,pivot+T*.024],.0066,metal,12)
    coil=[]
    for j in range(37):
        t=j/36;a=t*4*pi;p=pivot+T*(-.012+.024*t)+N*(.0075*cos(a))+Z*(.0075*sin(a));coil.append(p)
    tube('Small torsion spring %d'%i,coil,.0017,metal,8)
    # Wire hangs directly from its sagging x position to the physical clip shoulder.
    w=wire_at(c.x)
    start=point(0,0,.044)
    hpts=[start,start+Z*.012,Vector((c.x,w.y,w.z-.019)),Vector((c.x,w.y-.011,w.z-.003)),Vector((c.x,w.y,w.z+.010)),Vector((c.x,w.y+.011,w.z+.003))]
    tube('Hook from tension wire to original negative %d'%i,hpts,.0039,metal,10)
# Keep every added physical surface within the old entire prop's authored AABB, including prints.
vs=[v.co.copy() for o in allnew for v in o.data.vertices]
newLo=[min(x[i] for x in vs) for i in range(3)];newHi=[max(x[i] for x in vs) for i in range(3)]
assert all(newLo[i]>=lo[i]-.002 and newHi[i]<=hi[i]+.002 for i in range(3)),(lo,hi,newLo,newHi)
def combine(parts,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.data.update();o.data.calc_loop_triangles();return o
w=combine(woodparts,'DryingNegatives_AshFrame');m=combine(metalparts,'DryingNegatives_WireClips')
stats={'newPhysical':[{'name':o.name,'tris':len(o.data.loop_triangles),'xyzBounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)]} for o in [w,m]],
 'oldFullBoundsBlender':[lo,hi],'newPhysicalBoundsBlender':[newLo,newHi],'originalSheetMesh':{'vertices':len(oldv),'triangles':len(oldf),'unchangedTopPositions':[list(c) for c,t in tops]},'noNewCollider':True}
(out/'rack-stats.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
for im in [tx.image,surf.image,nm.image,negTex.image]:im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DryingNegatives_Review.blend'))
# Actual Blender preview only; current six prints retain the exact image/mesh and original thin sheet form.
def plain(n,c):
    m,p=mat(n,c,.85);return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.085,.091,.092)))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1200;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,0,.85))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.3,3.8,3.6),550,(1,.85,.67),3.0);lamp((-2.4,2.7,3.2),430,(.66,.84,1),2.6);lamp((0,-2.5,3.5),300,(.87,.91,1),2.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,aim,scale in [('DryingNegatives_34',(-2.0,6.1,2.45),(0,0,.79),2.95),('DryingNegatives_52',(.34,3.9,.79+math.hypot(.34,3.9)*math.tan(math.radians(52))),(0,0,.79),2.85),('DryingNegatives_clipDetail',(-.48,2.5,1.71),(-.55,-.015,1.37),.72)]:
    cam.location=pos;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
