from pathlib import Path
import bpy,bmesh,math,sys,json
from math import sin,cos,pi
from mathutils import Vector,Matrix
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
room=repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas(n,tint):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(shared/'TallWardrobe/WardrobeAlbedo.png'));a.image.colorspace_settings.name='sRGB'
    f=m.node_tree.nodes.new('ShaderNodeMixRGB');f.blend_type='MULTIPLY';f.inputs[0].default_value=1;f.inputs[2].default_value=(*tint,1);l.new(a.outputs['Color'],f.inputs[1]);l.new(f.outputs[0],p.inputs['Base Color'])
    s=m.node_tree.nodes.new('ShaderNodeTexImage');s.image=bpy.data.images.load(str(shared/'TallWardrobe/WardrobeSurface.png'));s.image.colorspace_settings.name='Non-Color';l.new(s.outputs['Color'],p.inputs['Metallic'])
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(s.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    return m
def simple(n,col,rough=.8):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m

# Apply physical finish corrections, not just lighting tweaks.
def srgb_linear(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4

wood=atlas('FPR_CH2_DetachedOakLeaf',tuple(srgb_linear(x) for x in (.66,.62,.56)))
iron=simple('Cold cast iron',tuple(srgb_linear(x) for x in (.19,.235,.252)),.88)
rust=simple('Rust under paint',tuple(srgb_linear(x) for x in (.36,.22,.178)),.88)
paper=bpy.data.materials.new('School paper and chalk (legacy floor sheet review only)');paper.use_nodes=True;p=paper.node_tree.nodes['Principled BSDF'];p.inputs['Roughness'].default_value=.9;t=paper.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(room/'School paper and chalk.png'));paper.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
parts=[]
def finish(o,M,tile,grain='z',bevel=0,weighted=True):
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    d=o.data;d.materials.clear();d.materials.append(M);d.update()
    bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
    if bevel>0:
        b=o.modifiers.new('Worn routed edges','BEVEL');b.width=bevel;b.segments=3;b.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=b.name)
        if weighted:
            w=o.modifiers.new('Face weighted broad panels','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=w.name)
    d=o.data;d.update()
    while d.uv_layers:d.uv_layers.remove(d.uv_layers[0])
    uv=d.uv_layers.new(name='SurfaceUV');mn=[min(v.co[k] for v in d.vertices) for k in range(3)];mx=[max(v.co[k] for v in d.vertices) for k in range(3)]
    for p in d.polygons:
        a=max(range(3),key=lambda j:abs(p.normal[j]));axes=[i for i in range(3) if i!=a];g={'x':0,'y':1,'z':2}.get(grain,2);u=g if g in axes else axes[0];v=next(i for i in axes if i!=u)
        for li in p.loop_indices:
            x=d.vertices[d.loops[li].vertex_index].co;uu=(x[u]-mn[u])/max(mx[u]-mn[u],.000001);vv=(x[v]-mn[v])/max(mx[v]-mn[v],.000001)
            if M==wood:
                ox=(tile%4)*.25;oy=(1-tile//4)*.5
                # Preserve actual wood grain direction. Shift panels within tile, avoid identical repeats.
                sc=.87+.06*((len(parts)*.127)%1);shift=(len(parts)*.173)%1
                uv.data[li].uv=(ox+.005+.24*(sc*uu+(1-sc)*shift),oy+.009+.482*vv)
            else:uv.data[li].uv=(uu,vv)
    parts.append(o);o.select_set(False);return o
def mesh(name,verts,faces,M,tile=0,grain='z',bevel=0):
    d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
    return finish(o,M,tile,grain,bevel)
def prism(name,xz,y0,y1,M=wood,tile=0,grain='z',bevel=.004):
    N=len(xz);v=[(x,y,z) for y in (y0,y1) for x,z in xz]
    f=[tuple(reversed(range(N))),tuple(N+i for i in range(N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    return mesh(name,v,f,M,tile,grain,bevel)
def box(name,lo,hi,M=wood,tile=0,grain='z',bevel=.004):
    x,z=lo[0],lo[2];X,Z=hi[0],hi[2];return prism(name,[(x,z),(X,z),(X,Z),(x,Z)],lo[1],hi[1],M,tile,grain,bevel)
def oct_xy(cx,cy,hx,hy,c):
    return [(cx-hx+c,cy-hy),(cx+hx-c,cy-hy),(cx+hx,cy-hy+c),(cx+hx,cy+hy-c),(cx+hx-c,cy+hy),(cx-hx+c,cy+hy),(cx-hx,cy+hy-c),(cx-hx,cy-hy+c)]
def molding(name,sections,M=wood,tile=0,grain='x'):
    vv=[];ff=[];N=8
    for z,cx,cy,hx,hy,c in sections:vv +=[(x,y,z) for x,y in oct_xy(cx,cy,hx,hy,c)]
    for i in range(len(sections)-1):
        for j in range(N):ff.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    ff.extend([tuple(reversed(range(N))),tuple((len(sections)-1)*N+j for j in range(N))])
    return mesh(name,vv,ff,M,tile,grain)
def strip(name,a,b,width,y0,y1,M,tile,bevel=.003):
    A=Vector(a);B=Vector(b);t=(B-A).normalized();n=Vector((-t.y,t.x))*width/2
    # hand-forged or cut diagonal bracing with tapered clipped shoulders
    pts=[A+.014*t+n*.68,A+.032*t+n,B-.022*t+n,B+n*.54,B-n*.58,B-.023*t-n,A+.028*t-n,A+.014*t-n*.70]
    o=prism(name,[tuple(v) for v in pts],y0,y1,M,tile,'z',bevel)
    # reset grain coordinates on wood diagonal along its actual length, not world vertical.
    if M==wood:
        for i,l in enumerate(o.data.loops):
            v=o.data.vertices[l.vertex_index].co;uv=o.data.uv_layers.active.data[i].uv
            uu=(Vector((v.x,v.z))-A).dot(t)/(B-A).length
            vv=(Vector((v.x,v.z))-A).dot(n.normalized())/width+.5
            uv[0]=(tile%4)*.25+.006+.236*max(0,min(1,uu));uv[1]=(1-tile//4)*.5+.009+.482*max(0,min(1,vv))
    return o
def rivet(name,x,y,z,r,depth,M=iron,tile=0):
    # Shallow flared countersunk pad and rounded small dome, physical fastener along front Y.
    N=20;vv=[];ff=[]
    for d,rr in [(0,r*.78),(.002,r),(.005,r),(.009,r*.79),(depth,r*.39)]:
        for i in range(N):
            t=2*pi*i/N;vv.append((x+rr*cos(t),y+d,z+rr*sin(t)))
    for i in range(4):
        for j in range(N):ff.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    ff.extend([tuple(reversed(range(N))),tuple(4*N+j for j in range(N))])
    o=mesh(name,vv,ff,M,tile,'z',0)
    for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
    return o
# Original special scenic door is NOT the actual threshold: width 1.36 + side rails, height1.53,
# four vertical wooden strips, diagonal wood/iron braces, three dots and three bone tabs.
# Dark low display cradle preserves exact old 1.70 x .54 floor footprint and upper prop support.
molding('Dark saw-cut plinth with resting heel',[(.02,0,.04,.822,.253,.023),(.033,0,.04,.85,.27,.030),(.055,0,.04,.85,.27,.024),(.071,0,.04,.82,.253,.022),(.096,0,.04,.805,.242,.021),(.148,0,.04,.827,.266,.024),(.16,0,.04,.842,.269,.024)],wood,7)
# The old 2cm lower shadow gap is closed by four tiny original-footprint solid support pads.
for px in [-.745,.745]:
    for py in [-.13,.185]:
        box('Short dark floor-contact bearing pad',(px-.076,py-.048,0),(px+.076,py+.048,.033),wood,7,'x',.004)
# Top lip and real horizontal resting contact for previous borrowed object at (+.56,.188,-.15).
molding('Shaped solid worn ledge',[(.16,0,.04,.823,.241,.023),(.168,0,.04,.839,.256,.025),(.182,0,.04,.839,.256,.026),(.188,0,.04,.819,.24,.021)],wood,1)
# Front edge top cross-strip exactly previous x-.11, y .27, height .19, width1.17.
molding('Short broken locating strip at front of display cradle',[(.164,-.11,.270,.566,.057,.009),(.174,-.11,.270,.585,.0645,.010),(.204,-.11,.270,.582,.062,.010),(.216,-.11,.270,.574,.051,.011)],wood,2)
# Reversed slab old back z+ .237 => physical -Y .237, the outer dark edge is not a doorway frame.
# Asymmetry slight: chipped corners and plank-tongue joints, no spikes or real hinge frame.
back=[(-.680,.033),(-.676,.21),(-.681,.53),(-.682,1.10),(-.669,1.520),(-.638,1.537),(-.24,1.534),(.057,1.526),(.397,1.542),(.649,1.531),(.678,1.502),(.679,1.08),(.677,.66),(.679,.23),(.664,.037)]
prism('Short discarded oak door back plate; irregular cut top',back,-.282,-.191,wood,1,'z',.008)
facing=[(-.631,.060),(-.627,1.49),(-.603,1.516),(-.335,1.501),(.061,1.504),(.382,1.519),(.620,1.50),(.640,1.474),(.634,.054)]
prism('Recessed faded green rear door field',facing,-.196,-.172,wood,3,'z',.005)
# Genuine inset vertical boards fitted into field, narrow gaps and uneven worn ends.
for i in range(4):
    x=-.44+i*.285;w=.232/2;zlo=.058+[.002,.013,.008,.004][i];zhi=1.505+[.002,-.008,.003,-.017][i]
    p=[(x-w,zlo+.022),(x-w+.015,zlo),(x+w-.019,zlo+.006),(x+w,zlo+.029),(x+w+.002,zhi-.034),(x+w-.014,zhi),(x-w+.018,zhi-.003),(x-w-.004,zhi-.041)]
    # One damaged edge reveals underlying aged wood. Narrow loss of material only,
    # still four real planks. The top rail and physical board remain intact.
    if i==1:p=p[:4]+[(x+w,.58),(x+w-.020,.61),(x+w-.008,.654),(x+w,.677)]+p[4:]
    if i==3:p=p[:7]+[(x-w-.002,1.08),(x-w+.016,1.041),(x-w+.004,.982),(x-w-.004,.954)]+p[7:]
    prism('Original vertical reverse-face plank '+str(i+1),p,-.179,-.147,wood,[2,6,0,2][i],'z',.006)
    # Fine shoulder in the old worn routed face. Not makeup, physical tongue joint.
    if i!=1:
        box('Narrow plank edge tongue', (x-w+.004,-.178,zlo+.032),(x-w+.012,-.145,zhi-.035),wood,1,'z',.002)
# Edge stiles represent the removed slab's own edges, not passage/jamb.
for s in [-1,1]:
    a,b=sorted((s*.703,s*.626))
    q=[(a,.039),(b,.032),(b+.004,1.518),(b-.012,1.544),(a+.014,1.542),(a,1.517)]
    prism('Rounded chipped slab edge stile',q,-.276,-.148,wood,1,'z',.010)
# End grain is visible at top and bottom; structure has true transverse rails.
box('Top structural rear rail',(-.625,-.196,1.407),(.628,-.143,1.515),wood,0,'x',.006)
box('Bottom structural rear rail',(-.625,-.196,.137),(.628,-.149,.222),wood,1,'x',.007)
# Diagonal wooden brace and broad hand-forged flat iron strap cross at differing depths.
# Their short endpoints deliberately avoid the shape of an operable lock.
strip('Timber cross brace, slanting the wrong way',(.52,.29),(-.53,1.20),.071,-.151,-.114,wood,1,.005)
strip('Dull cast iron strap with hand-forged clipped ends',(-.64,.19),(.56,1.31),.092,-.152,-.112,iron,0,.003)
# Old oxidized steel edges; sparse recessed paint losses, no additional clutter.
for t in [.10,.43,.89]:
    A=Vector((-.64,.19));B=Vector((.56,1.31));T=(B-A).normalized();N=Vector((-T.y,T.x));C=A+(B-A)*t+N*.032
    pp=[C-T*.034-N*.005,C-T*.014+N*.008,C+T*.029+N*.006,C+T*.015-N*.008,C-T*.010-N*.013]
    prism('Small dull rust loss along forged strap original edge',[tuple(p) for p in pp],-.112,-.1104,rust,0,'z',.0005)
# Crossed straps occupy one physical level; steel lies on top of timber near their meeting.
for t in [.045,.28,.59,.78,.96]:
    x=-.64+1.20*t;z=.19+1.12*t
    rivet('Iron strap peened broad head',x,-.112,z,.012,.011,rust if t==.28 else iron)
for t in [.045,.32,.72,.96]:
    x=.52-1.05*t;z=.29+.91*t
    rivet('Timber diagonal old bolt',x,-.114,z,.010,.009,iron)
# Original three visible dots are backed mechanical studs; they are not knobs/handles or cues.
for i in range(3):
    z=.37+.31*i
    box('Old small iron mounting patch',(.49,-.152,z-.043),(.58,-.127,z+.043),wood,7,'z',.006)
    rivet('Flattened old wide peened mechanism cap',.53,-.127,z,.058,.016,rust if i==1 else iron)
    prism('Darkened flat slot in old peened mechanism cap',[(.501,z-.008),(.559,z-.002),(.558,z+.007),(.502,z+.001)],-.1112,-.1098,wood,7,'x',.0005)
    q=[(-.588,z-.026),(-.452,z-.031),(-.441,z+.018),(-.46,z+.036),(-.58,z+.027)]
    prism('Small pale broken painted marking '+str(i+1),q,-.156,-.129,wood,6,'x',.003)
    rivet('Marking nail left',-.575,-.129,z,.0048,.006,iron)
    rivet('Marking nail right',-.462,-.129,z,.0048,.006,iron)
for s in [-1,1]:
    rivet('Old upper mounting screw',s*.614,-.143,1.406,.020,.013,iron)
doorparts=parts[:];parts=[]
# WrongNumbers old separate board: .91 x1.10; five narrow abstract mismatched fragments (not a readable code).
# Front panel dark, five original glyph-like tags alternately offset vertically. Old floor paper remains untouched in runtime.
q=[(-.455,.029),(-.458,.33),(-.456,.73),(-.454,1.09),(-.429,1.115),(-.13,1.108),(.14,1.112),(.435,1.105),(.455,1.083),(.455,.56),(.450,.037)]
prism('Old discarded number mounting board',q,-.265,-.194,wood,1,'z',.008)
prism('Dark recessed face on number board',[(-.413,.066),(-.415,1.067),(-.398,1.088),(.393,1.083),(.419,1.065),(.419,.068)],-.203,-.171,wood,7,'z',.006)
# Routed edge battens like old board, with modest split/chip.
for s in [-1,1]:
    lo,hi=sorted((s*.4775,s*.417))
    prism('Worn number-board edge batten',[(lo,.029),(hi,.033),(hi,1.091),(hi-.009,1.113),(lo+.013,1.105),(lo,1.086)],-.271,-.155,wood,1,'z',.005)
    # floor seated small integral mounting shoe inside old depth; no separate support outside bounds.
    box('Short dark board bottom shoe',(lo,-.265,0),(hi,-.137,.071),wood,7,'z',.006)
    rivet('Board top rail fastener',s*.389,-.171,1.016,.018,.018,iron)
# Sculptural fragments formed as chipped, offset, non-legible slashed plaques.
# Exactly 5 positions. The irregular edge sizes never exceed original .085 x .274.
for i in range(5):
    x=-.29+.145*i;z=.685-(i%2)*.12
    a=.039;h=.137;sign=1 if i%2==0 else -1
    pts=[(-a,-h+.024),(-a+.009,-h),(.015,-h+.004),(a,-h+.026),(a,h-.036),(a-.014,h),(-a+.015,h-.006),(-a,h-.027)]
    zz=math.radians([2,-3,1,3,-2][i]);C=cos(zz);S=sin(zz);poly=[(x+u*C-v*S,z+u*S+v*C) for u,v in pts]
    prism('Mismatched worn marking plate '+str(i+1),poly,-.172,-.137,wood,6 if i%2==0 else 3,'z',.004)
    # Dark edge inset and large diagonal original red erasure. No number/text added.
    # A thin raised, imperfect strip with very shallow relief approximates stained paint.
    line=[(x-.031,.70),(x-.018,.673),(x+.011,.612),(x+.039,.56)]
    path=[(line[0][0]-.008,line[0][1]-.001),(line[0][0]+.007,line[0][1]),(line[1][0]+.006,line[1][1]),(line[2][0]+.008,line[2][1]),(line[3][0]+.004,line[3][1]),(line[3][0]-.010,line[3][1]-.006),(line[2][0]-.008,line[2][1]-.004),(line[1][0]-.008,line[1][1])]
    # The source diagonal is at constant world height for both staggered rows (not a numeral).
    prism('Abstract old red cancellation stroke '+str(i+1),path,-.1375,-.129,rust,0,'z',.001)
    for dz in [-.10,.10]:
        rivet('Tiny plate fixing nail',x,-.137,z+dz,.006,.008,iron)
numparts=parts[:]
def join_groups(group,prefix,offset):
    out=[]
    groups=[(M,[o for o in group if o.data.materials[0]==M]) for M in [wood,iron,rust]]
    for M,os in groups:
        if not os:continue
        bpy.ops.object.select_all(action='DESELECT')
        for o in os:o.select_set(True)
        bpy.context.view_layer.objects.active=os[0];bpy.ops.object.join();o=bpy.context.object
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        o.name=prefix+M.name.replace(' ','')
        b=bmesh.new();b.from_mesh(o.data);bmesh.ops.recalc_face_normals(b,faces=b.faces[:]);bmesh.ops.triangulate(b,faces=b.faces[:]);b.to_mesh(o.data);b.free();o.data.update();o.data.calc_loop_triangles()
        o.location.x=offset;out.append(o)
    return out
door=join_groups(doorparts,'CH2_ReversedDoor_',0)
nums=join_groups(numparts,'CH2_WrongNumbers_',1.69)
def bounds(os):
    return [[min(v.co[k] for o in os for v in o.data.vertices),max(v.co[k] for o in os for v in o.data.vertices)] for k in range(3)]
db=bounds(door);nb=bounds(nums)
assert db[0][0]>=-.8501 and db[0][1]<=.8501 and db[1][0]>=-.2821 and db[1][1]<=.3346 and db[2][1]<=1.548
assert nb[0][0]>=-.478 and nb[0][1]<=.478 and nb[1][0]>=-.279 and nb[1][1]<=-.10 and nb[2][1]<=1.12
# Visual model support contact under the copied optional old prop. Keep original contact x=.56, y=.15, z=.188,
# and preserve the original procedural PaperSheet exactly in integration.
from mathutils.bvhtree import BVHTree
d=door[0].data
b=BVHTree.FromPolygons([v.co.copy() for v in d.vertices],[tuple(p.vertices) for p in d.polygons],all_triangles=True)
contact=b.ray_cast(Vector((.56,.15,1)),Vector((0,0,-1)),1)
assert contact[0] and abs(contact[0].z-.188)<1e-5,contact
stats={'ReversedDoor':{'boundsPhysicalXYZ':db,'Place':[.93,.41],'nativeMeshMaterialLayers':[{ 'name':o.name,'tris':len(o.data.loop_triangles),'material':o.data.materials[0].name} for o in door],'borrowedPropOriginalUnityContact':[.56,.188,-.15],'surfaceZ':contact[0].z,'doorLeafFront': 'four planks plus two braces, three dots and pale tabs; no handle or threshold','optionalBorrowedPropPreserved':True},'WrongNumbers':{'boundsPhysicalXYZ':nb,'Place':[.57,.40],'nativeMeshMaterialLayers':[{ 'name':o.name,'tris':len(o.data.loop_triangles),'material':o.data.materials[0].name} for o in nums],'fiveOriginalWrongMarkings':True,'legacyPaperSheetPreserved':True,'studioOnlyXOffset':1.69}}
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
(out/'wrongdoor-stats.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'WrongDoor_Review.blend'))
# Legacy floor sheet modeled only for review at exact original salt 9 plane corners and size.
# Runtime keeps original PaperSheet method, orientation, triangular curl, paint lines unchanged.
ps=[(-.135,.285,.029),(.335,.360,.028),(.321,-.095,.062),(-.087,-.055,.024)] # corrected below to exact source:
x=.47*.5;dep=.38*.5;wob=-.075
ps=[(.10-x,.095+dep,.029),(.10+x,.095+dep-wob,.028),(.10+x-.014,.095-dep,.062),(.10-x+.048,.095-dep+.04,.024)]
# actual old paper extends y=.36? Original wobbled edge is outside initial nominal paper d only.
md=bpy.data.meshes.new('Legacy paper review proxy');md.from_pydata(ps,[],[(0,1,2,3)]);md.update();ob=bpy.data.objects.new('Original floor sheet reference only',md);bpy.context.collection.objects.link(ob);ob.location.x=1.69;md.materials.append(paper)
uv=md.uv_layers.new(name='UVMap')
for i,c in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[i].uv=c
# Actual Blender preview only. No added contextual fake gameplay.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1220;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.35
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(simple('Review floor only',(.081,.091,.092),.87))
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((.65,0,.70))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.3,3.8,3.8),610,(1,.82,.65),3.7);lamp((-2.6,2.4,2.6),410,(.70,.83,1),2.6);lamp((0,-2.8,3.7),280,(.87,.91,1),3.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale,focus in [('WrongDoor_34',(2.4,5.4,2.7),3.52,(.63,0,.77)),('WrongDoor_52',(1.14,4.0,.76+math.hypot(.51,4)*math.tan(math.radians(52))),3.5,(.63,0,.76))]:
    cam.location=pos;cam.rotation_euler=(Vector(focus)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',json.dumps(stats))
