"""UNSTABLE FREQUENCY — a fictional broken bench calibration instrument, made
for FAMILY PORTRAIT. Blender 4.3 meters, Unity +Z front after FBX conversion.
All geometry and patina are original decorative art, not electrical designs.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Assets/_Game/Resources/RewardModels/unstable_frequency'
OUT.mkdir(exist_ok=True,parents=True);bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8);h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
# 4 original worn surface swatches: muted green enamel, faded nickel, old
# handset plastic and dark liner. Marks sit along edges and cast-metal pores.
N=256; yy,xx=np.mgrid[:N,:N];u=(xx+.5)/N;v=(yy+.5)/N;atlas=np.zeros((N*2,N*2,3))
for i,base in enumerate([[89,87,52],[139,138,130],[148,112,54],[189,168,122]]):
    rg=np.random.default_rng(954+i)
    field=4*np.sin(tau*(u*1.1+v*1.5))+3*np.cos(tau*(u*4.3-v*.5))+5*np.sin(tau*(u*1.85+v*.74))
    wear=np.maximum(0,1-np.minimum(u,1-u)*7)+np.maximum(0,1-np.minimum(v,1-v)*9)
    worn=(np.sin(tau*(u*8+v*2))*.48+np.cos(tau*(u*5-v*7.7))*.52)*wear
    col=np.array(base)+(field+rg.normal(0,2.1,(N,N)))[:,:,None]
    col+=wear[:,:,None]*(8 if i!=3 else 3)*[1,.9,.70]
    col+=np.maximum(0,worn-.08)[:,:,None]*(25 if i in (0,1) else 9)*[1,.82,.60]
    if i==0:
        # Localized finger grease and small enamel losses on old housing edges.
        edge=np.exp(-((u-.035)/.05)**2)+np.exp(-((v-.968)/.04)**2)
        chip=np.maximum(0,np.sin(tau*(u*16.3+v*13.9))*.6+np.cos(tau*(v*6-u*3.1))*.4-.56)
        col+=edge[:,:,None]*chip[:,:,None]*[47,34,21]
        col-=np.exp(-((u-.23)/.25)**2-((v-.34)/.12)**2)[:,:,None]*[5,7,5]
    if i==1:
        col+=(2*np.sin(tau*v*78)+1.2*np.sin(tau*(u*2+v*149)))[:,:,None]
        # Distinguish worn steel on the distorted bend from clean forged edges:
        # restrained dark patina along the previous stress mark, narrow rubbed shoulders.
        stain=np.exp(-((u-.83)/.085)**2)*(0.55+.45*np.cos(tau*v*3.1)**2)
        col-=stain[:,:,None]*[17,15,12]
        col+=np.exp(-((v-.14)/.045)**2)[:,:,None]*[10,9,8]
    if i==2:
        oxidation=np.maximum(0,(np.sin(tau*(u*1.6+v*.74))+.3*np.cos(tau*(u*6.2-v*4.3))-.22))
        col-=oxidation[:,:,None]*[23,19,12]
    if i==3:col+=5*np.sin(tau*(u*4.1+v*1.3+2*np.sin(tau*(v*1.2+u*.44))))[:,:,None]
    atlas[i//2*N:(i//2+1)*N,i%2*N:(i%2+1)*N]=np.clip(col,0,255)
png(OUT/'CalibratorAtlas.png',atlas)
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def mat(name,color,rough,metal=0,tex=None,em=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*map(srgb,color),1)
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if tex:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(OUT/tex),check_existing=True);m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    if em:p.inputs['Emission Color'].default_value=(*em,1);p.inputs['Emission Strength'].default_value=1
    return m
base=mat('FP_Unstable_CastEnamel',(1,1,1),.68,.04,tex='CalibratorAtlas.png')
steel=mat('FP_Unstable_Steel',(1,1,1),.40,.73,tex='CalibratorAtlas.png')
brass=mat('FP_Unstable_Brass',(1,1,1),.47,.65,tex='CalibratorAtlas.png')
fiber=mat('FP_Unstable_Insulator',(1,1,1),.84,tex='CalibratorAtlas.png')
meter=mat('FP_Unstable_Scale',(1,1,1),.79,tex='AnalogScale.png')
dark=mat('FP_Unstable_Dark',(.18,.19,.15),.62,.08)
orange=mat('FP_Unstable_Fault',(.72,.23,.09),.38,.05,em=(.24,.043,.009))
needle=mat('FP_Unstable_Needle',(.78,.32,.13),.50,.18)
obs=[]
def uv(zone,u,v):
    if zone is None:return (u,v)
    return ((zone%2+min(1,max(0,u))*.980+.010)*.5,(zone//2+min(1,max(0,v))*.980+.010)*.5)
def geo(name,vs,fs,uvs,mt,smooth=True,keep=True):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();ul=me.uv_layers.new(name='SurfaceUV')
    for f in me.polygons:
        f.use_smooth=smooth
        for li in f.loop_indices:ul.data[li].uv=uvs[me.loops[li].vertex_index]
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
    me.materials.append(mt);o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
    if keep:obs.append(o)
    return o
def rings(name,vertices,coords,mt,cap=False,smooth=True,keep=True):
    n=len(vertices[0]);L=len(vertices);fs=[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(L-1) for i in range(n-1)]
    if cap:fs.extend([tuple(range(n-1,0,-1)),tuple((L-1)*n+i for i in range(n-1))])
    return geo(name,[p for q in vertices for p in q],fs,[p for q in coords for p in q],mt,smooth,keep)
def case(name,hx,hy,cx,cy,prof,zone,mt,rc=.024,keep=True):
    rows=[];uvs=[]
    rc=min(rc,hx,hy)
    for j,(scale,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(33):
            c=(k//8)%4;t=(k%8)/7;a=t*pi/2+c*pi/2
            sx,sy=[(1,1),(-1,1),(-1,-1),(1,-1)][c]
            x=(hx-rc)*sx+rc*cos(a);y=(hy-rc)*sy+rc*sin(a)
            row.append((cx+scale*x,cy+scale*y,z));tex.append(uv(zone,k/32,j/max(1,len(prof)-1)))
        rows.append(row);uvs.append(tex)
    ob=rings(name,rows,uvs,mt,True,keep=keep)
    for f in ob.data.polygons:
        if len(f.vertices)>4:
            for li in f.loop_indices:
                p=ob.data.vertices[ob.data.loops[li].vertex_index].co;ob.data.uv_layers.active.data[li].uv=uv(zone,.5+(p.x-cx)/(hx*2),.5+(p.y-cy)/(hy*2))
    return ob
def lathe(name,cx,cy,prof,mt,zone,n=24,yscale=1,cap=False):
    rows=[];coords=[]
    for j,(r,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(n+1):
            a=tau*k/n;row.append((cx+r*cos(a),cy+yscale*r*sin(a),z));tex.append(uv(zone,k/n,j/max(1,len(prof)-1)))
        rows.append(row);coords.append(tex)
    return rings(name,rows,coords,mt,cap)
def wire(name,path,r,mt,zone,sides=8):
    rows=[];uvs=[]
    for k,p in enumerate(path):
        c=Vector(p);d=Vector(path[min(k+1,len(path)-1)])-Vector(path[max(0,k-1)]);d.normalize()
        a=d.cross(Vector((0,0,1)))
        if a.length<.05:a=d.cross(Vector((1,0,0)))
        a.normalize();b=d.cross(a).normalized()
        row=[];tex=[]
        for j in range(sides+1):
            aa=tau*j/sides;row.append(c+r*(a*cos(aa)+b*sin(aa)));tex.append(uv(zone,k/(len(path)-1),j/sides))
        rows.append(row);uvs.append(tex)
    return rings(name,rows,uvs,mt,True)
def spline(points,subdiv=5):
    q=[Vector(p) for p in points];out=[]
    for i in range(len(q)-1):
        a,b,c,d=[q[max(0,min(i+j,len(q)-1))] for j in (-1,0,1,2)]
        for k in range(subdiv):
            t=k/subdiv;out.append(((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)*.5)
    return out+[q[-1]]
# Cast weighted base with a sloping instrument face instead of a generic box.
# Broad shell flange and brass deck are physically different parts.
case('Weighted cast plinth',.249,.137,0,0,[(.89,-.218),(.960,-.214),(1,-.203),(1,-.182),(.987,-.174)],0,base,rc=.028)
case('Cast instrument casing',.238,.131,0,.005,[(.99,-.181),(1,-.171),(1,-.134),(.983,-.107),(.934,-.073),
    (.881,-.059),(.857,-.055)],0,base,rc=.031)
case('Narrow rolled upper brass deck',.213,.114,0,.009,[(.95,-.061),(1,-.057),(1,-.047),(.976,-.039)],2,brass,rc=.022)
# Four actual fasteners on the heavy deck, inset steel heads with slotted tops.
for x in (-.175,.175):
    for y in (-.069,.072):
        lathe('Recessed raised screw',x,y,[(.013,-.042),(.016,-.038),(.013,-.032),(.001,-.031)],steel,1,n=20,cap=True)
        wire('Dark slot in screw head',[(x-.0075,y,-.030),(x+.0075,y,-.030)],.0014,dark,None,sides=6)
# Panel coordinates: the slanted meter face points upward toward the actual
# gameplay camera. An overhanging steel lip protects the old analog print.
panel=Matrix.Translation((0,-.130,-.125))@Matrix.Rotation(math.radians(69),4,'X')
def face_part(ob):
    ob.data.transform(panel);return ob
face_part(case('Inset dark calibration face',.214,.073,0,0,[(.96,-.012),(1,-.006),(1,.006),(.975,.011)],None,dark,rc=.013))
face_part(case('Worn meter bezel',.152,.058,-.039,.002,[(.95,.010),(1,.013),(1,.024),(.97,.027)],2,brass,rc=.008))
dial=case('Analog frequency calibration strip',.141,.048,-.039,.002,[(.96,.025),(1,.027),(1,.029)],None,meter,rc=.004)
for f in dial.data.polygons:
    for li in f.loop_indices:
        p=dial.data.vertices[dial.data.loops[li].vertex_index].co
        dial.data.uv_layers.active.data[li].uv=(.5+(p.x+.039)/.282,.5+(p.y-.002)/.096)
face_part(dial)
# A bent, stuck needle at the right edge of the scale, held off the actual printed face.
# The pivot hub and narrow needle cast a subtle physical shadow.
face_part(lathe('Needle bushing',-.039,-.040,[(.007,.029),(.009,.032),(.007,.036),(.001,.036)],steel,1,n=20,cap=True))
face_part(wire('Stuck analog pointer',[(-.039,-.040,.033),(.019,-.012,.035),(.059,.021,.036)],.0032,needle,None,sides=8))
# Small fault lens, surrounded by an actual machined collar.
face_part(lathe('Fault lamp retaining ring',.154,-.018,[(.024,.012),(.027,.016),(.025,.025),(.018,.028),(.018,.016),(.024,.012)],steel,1,n=24))
face_part(lathe('Restrained amber fault light',.154,-.018,[(.016,.025),(.017,.030),(.014,.036),(.005,.040),(.001,.041)],orange,None,n=20,cap=True))
# Faded label seam next to lens; no new dialogue, warning or story prose.
face_part(case('Small recessed terminal blank',.027,.007,.155,.029,[(.96,.009),(1,.011),(.96,.014)],None,dark,rc=.005))
# Mount the bent steel fork in a substantial brass stem, not a free tuning fork.
lathe('Brass anchor flange',0,.024,[(.055,-.044),(.060,-.039),(.057,-.028),(.043,-.021),(.040,-.017),
    (.026,-.018),(.025,-.039),(.055,-.044)],brass,2,n=36)
lathe('Hex compression collar',0,.024,[(.033,-.020),(.037,-.014),(.037,.013),(.032,.020),(.021,.020),(.021,-.015),(.033,-.020)],brass,2,n=6)
lathe('Long exposed brass fork stem',0,.024,[(.020,.015),(.022,.019),(.021,.084),(.024,.097),(.024,.115),(.018,.124),(.002,.124)],
    brass,2,n=24,cap=True)
# A real continuous fork: broad squareish polished steel tines join around a thick bridge.
# Left prong remains straight; right is visibly forced outward then twists into a hook.
# Sweep a chamfered rectangular section through a smooth centerline with varying width,
# keeping the end faces solid instead of overlapping individual cubes.
points=[(-.112,.024,.307),(-.113,.024,.272),(-.113,.024,.202),(-.113,.024,.148),(-.101,.024,.119),
    (-.072,.024,.105),(-.032,.024,.100),(0,.024,.099),(.036,.024,.101),(.085,.024,.110),
    (.110,.024,.135),(.119,.027,.175),(.139,.031,.208),(.172,.038,.238),(.176,.046,.260),
    (.160,.052,.283),(.132,.065,.296)]
P=spline(points,4)
rows=[];uvs=[]
for i,p in enumerate(P):
 t=i/(len(P)-1)
 d=Vector(P[min(i+1,len(P)-1)])-Vector(P[max(0,i-1)]);d.normalize()
 a=d.cross(Vector((0,1,0))).normalized();b=d.cross(a).normalized()
 # Hook broad face twists a little as it bends; rounded bevel picks up bright highlights.
 roll=max(0,(t-.67)/.33)*math.radians(26)
 aa=a*cos(roll)+b*sin(roll);bb=-a*sin(roll)+b*cos(roll)
 width=.024;thick=.018
 # Both forged tine tips get a short, real bevel in silhouette.
 taper=.82+.18*min(1,i/2,(len(P)-1-i)/2)
 w=width*taper;h=thick*taper
 prof=[(-w+.0028,-h),(w-.0028,-h),(w,-h+.0028),(w,h-.0028),(w-.0028,h),(-w+.0028,h),(-w,h-.0028),(-w,-h+.0028),(-w+.0028,-h)]
 row=[p+aa*x+bb*y for x,y in prof];rows.append(row);uvs.append([uv(1,t,j/(len(prof)-1)) for j in range(len(prof))])
fork=rings('One bent and one straight steel tine with continuous forged bridge',rows,uvs,steel,True)
# Preserve flat machined faces and thin bevel glints instead of shading the
# rectangular tine section like a circular pipe.
for f in fork.data.polygons:
    if len(f.vertices)>4:f.use_smooth=False
wmod=fork.modifiers.new('Weighted forged bar normals','WEIGHTED_NORMAL')
wmod.keep_sharp=True;wmod.weight=45
bpy.context.view_layer.objects.active=fork;bpy.ops.object.modifier_apply(modifier=wmod.name)
# Loose displaced insulating shim, an old chipped fiber plate beside the fitting;
# physically resting on right edge of the upper deck, not floating.
shim=case('Loose insulating shim',.038,.036,.189,.028,[(.95,-.036),(1,-.033),(.95,-.024)],3,fiber,rc=.007)
shim.data.transform(Matrix.Translation((.189,.028,-.032))@Matrix.Rotation(math.radians(11),4,'Y')@Matrix.Rotation(math.radians(-18),4,'Z')@Matrix.Translation((-.189,-.028,.032)))
# A notch in the fiber insulator (small real loss on one side) leaves an uneven corner.
cut=case('Temporary damaged shim cutter',.009,.013,.224,.036,[(1,-.06),(1,.006)],None,fiber,rc=.005,keep=False)
bpy.context.view_layer.objects.active=shim
m=shim.modifiers.new('Broken corner','BOOLEAN');m.operation='DIFFERENCE';m.solver='EXACT';m.object=cut
bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cut,do_unlink=True)
# Merge into a single static render mesh. Tilt slightly backward, putting the
# damaged fork front and analog scale in view from the high camera.
bpy.ops.object.select_all(action='DESELECT')
for ob in obs:ob.select_set(True)
bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.object
o.name='Unstable_Frequency';o.data.name='BentMountedCalibrator'
o.data.transform(Matrix.Translation((0,0,.022))@Matrix.Rotation(math.radians(-20),4,'X')@Matrix.Rotation(math.radians(2),4,'Z'))
bm=bmesh.new();bm.from_mesh(o.data)
bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4],quad_method='BEAUTY',ngon_method='BEAUTY')
bm.to_mesh(o.data);bm.free();o.data.update();o.data.calc_loop_triangles()
assert all(t.area>=1e-12 for t in o.data.loop_triangles)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('Unstable Frequency:',len(o.data.loop_triangles),'tris',o.dimensions[:])
