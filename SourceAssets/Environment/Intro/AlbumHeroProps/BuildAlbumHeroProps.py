import bpy, math, os, random, sys
from mathutils import Vector
from math import sin,cos,pi
asset_dir,source_dir=sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system="METRIC"
bpy.context.preferences.filepaths.save_version=0
rng=random.Random(822)
palette={
 "Case":("313439",.62,0.03), "Rim":("565C61",.36,.44), "Glass":("203142",.19,.12),
 "Leather":("55372B",.82,.01), "Edge":("936643",.62,.02), "Paper":("C1AB7E",.85,0),
 "Brass":("9B7946",.39,.72), "BrassDark":("584532",.54,.6), "Steel":("797371",.27,.64),
 "Dark":("2C241E",.82,0), "Skin":("A77863",.68,0), "Nail":("AF8779",.56,0), "Cloth":("4A4954",.93,0),
 "Ink":("57402F",.82,0), "Diode":("4C5457",.35,.2),
}
maps={}
for n,(v,rr,mm) in palette.items():
    m=bpy.data.materials.new(n)
    m.diffuse_color=tuple((int(v[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    m.use_nodes=True
    v=m.node_tree.nodes.get("Principled BSDF")
    v.inputs["Base Color"].default_value=m.diffuse_color
    v.inputs["Roughness"].default_value=rr
    v.inputs["Metallic"].default_value=mm
    tex=m.node_tree.nodes.new('ShaderNodeTexNoise')
    tex.inputs['Scale'].default_value=106 if n in ('Cloth','Paper','Leather') else 42
    bump=m.node_tree.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.21 if n in ('Cloth','Paper','Leather') else .09
    bump.inputs['Distance'].default_value=.0007
    m.node_tree.links.new(tex.outputs['Fac'],bump.inputs['Height'])
    m.node_tree.links.new(bump.outputs['Normal'],v.inputs['Normal'])
    maps[n]=m

# Blender XY becomes Unity XY via a +90 degree turn about X before export:
# right is +X, in-plane up is +Z, front is -Y.
def rename(o,n,m):
    for c in list(o.users_collection): c.objects.unlink(o)
    group.objects.link(o);o.name=m+"__"+n;o.data.materials.append(maps[m])
    return o
def select(o):
    bpy.ops.object.select_all(action="DESELECT");o.select_set(True);bpy.context.view_layer.objects.active=o
def finish(o,r):
    if r:
        select(o); b=o.modifiers.new("Machined radius","BEVEL");b.width=r;b.segments=3
        bpy.ops.object.modifier_apply(modifier=b.name)
    return o
def box(n,m,p,d,r=.001,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=d
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler.z=angle
    return rename(finish(o,r),n,m)
def disk(n,m,p,rad,d,s=28):
    bpy.ops.mesh.primitive_cylinder_add(vertices=s,radius=rad,depth=d,location=p)
    return rename(finish(bpy.context.object,min(rad,d)*.13),n,m)
def wire(n,m,ps,r):
    c=bpy.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.bevel_resolution=1;c.use_fill_caps=True
    q=c.splines.new('POLY');q.points.add(len(ps)-1)
    for t,p in zip(q.points,ps):t.co=(*p,1)
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o);select(o);bpy.ops.object.convert(target='MESH')
    return rename(bpy.context.object,n,m)
def ellipse(n,m,c,rx,ry,r,a=0,b=2*pi,N=36):
    return wire(n,m,[(c[0]+rx*cos(a+(b-a)*i/N),c[1]+ry*sin(a+(b-a)*i/N),c[2]) for i in range(N+1)],r)
def solid(n,m,xy,z,thick,r=.00065):
    N=len(xy);v=[(x,y,z+h) for h in (0,thick) for x,y in xy]
    f=[tuple(reversed(range(N))),tuple(range(N,2*N))]
    f += [(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    mesh=bpy.data.meshes.new(n);mesh.from_pydata(v,[],f);mesh.update()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o)
    return rename(finish(o,r),n,m)
def tube(n,m,pts):
    v=[];f=[];K=10
    for i,(*p,w,h) in enumerate(pts):
        for j in range(K):
            a=2*pi*j/K; v.append((p[0]+w*cos(a),p[1],p[2]+h*sin(a)))
        if i:
            a=(i-1)*K
            f += [(a+j,a+(j+1)%K,a+(j+1)%K+K,a+j+K) for j in range(K)]
    f.append(tuple(range(K-1,-1,-1))); f.append(tuple(range(len(v)-K,len(v))))
    mesh=bpy.data.meshes.new(n);mesh.from_pydata(v,[],f);mesh.update()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o)
    for poly in mesh.polygons:poly.use_smooth=len(poly.vertices)==4
    return rename(o,n,m)

def phone():
    box("rubber case", "Case",(0,0,0),(.069,.137,.010),.0042)
    box("bevelled metal chassis","Rim",(0,0,.0027),(.065,.133,.008),.0035)
    box("black screen gasket","Dark",(0,0,.00686),(.061,.128,.0024),.00095)
    box("glass","Glass",(0,0,.00826),(.0575,.1175,.0012),.00045)
    box("speaker slit","Dark",(0,.0603,.00722),(.013,.0011,.0008),.00025)
    for x in [-.010,.012]:
        disk("front sensor","Diode",(x,.0603,.00728),.0008,.00065,16)
    box("silent switch","Rim",(-.0347,.0385,0),(.0023,.011,.0034),.0007)
    for y in [.019,.006]:
        box("volume rocker","Rim",(-.0348,y,0),(.0024,.008,.0033),.0006)
    box("power key","Rim",(.0348,.023,0),(.0024,.013,.0034),.0006)
    box("charging port","Dark",(0,-.0684,.0005),(.0095,.0009,.0036),.0004)
    for i in range(7):
        box("milled speaker hole","Dark",(.013+.00205*i,-.0687,.0010),(.00085,.0011,.00135),.00019)
    box("rear camera block","Case",(-.021,.051,-.0056),(.019,.024,.0028),.0014)
    for x,y in [(-.024,.055),(-.018,.046)]:
        disk("rear polished ring","Rim",(x,y,-.007),.0045,.001,26)
        disk("rear lens glass","Glass",(x,y,-.0078),.0034,.001,26)
    disk("camera LED","Diode",(-.016,.057,-.007),.0014,.001)
    for i in range(9):
        x=rng.uniform(-.027,.023); y=rng.uniform(-.061,-.053)
        wire("worn case scratch","Rim",[(x,y,-.00521),(x+.0023,y+.0007,-.00521)],.00008)

def key():
    ellipse("cast oval bow","Brass",(0,.044,0),.024,.028,.0046)
    ellipse("pressed inner lip","BrassDark",(0,.044,.0022),.020,.024,.00145)
    solid("steel blade and asymmetric wards","Brass",
      [(-.008,.026),(.008,.026),(.008,-.017),(.016,-.021),(.016,-.029),
       (.008,-.029),(.008,-.037),(.021,-.039),(.021,-.049),(.014,-.049),
       (.014,-.061),(.004,-.070),(-.006,-.066),(-.008,-.056)],-.0022,.0055)
    wire("long cut in blade","BrassDark",[(-.002,-.009,.00333),(-.002,-.046,.00333),(.004,-.052,.00333)],.00085)
    for i in range(5):
        x=rng.uniform(-.004,.0035); y=.010+rng.uniform(-.023,.008)
        wire("wear from keyring","Steel",[(x,y,.0035),(x+.003,y+.0006,.0035)],.00022)

def escutcheon():
    xy=[(-.030,-.077),(-.037,-.063),(-.037,.063),(-.027,.079),(.027,.079),(.037,.063),(.037,-.063),(.030,-.077)]
    solid("hand-filed brass backplate","BrassDark",xy,-.001,.005)
    stroke=[(-.030,-.059),(-.030,.060),(-.024,.070),(.024,.070),(.030,.060),(.030,-.059),(.024,-.070),(-.024,-.070),(-.030,-.059)]
    wire("raised bevel around patina","Brass",[(x,y,.0049) for x,y in stroke],.00175)
    for y in [-.065,.066]:
        disk("screw counterbore","Dark",(0,y,.0044),.0062,.0012)
        disk("slot-head brass screw","Brass",(0,y,.006),.0045,.0011)
        wire("driver slot","BrassDark",[(-.0038,y-.001,.0068),(.0038,y+.001,.0068)],.00043)
    disk("lever spindle steel flange","Brass",(0,.030,.007),.021,.009)
    wire("cast lever arcing away from panel","Brass",[(0,.03,.009),(0,.030,.025),(-.009,.030,.038),(-.028,.026,.047),(-.060,.027,.049),(-.090,.035,.052),(-.105,.041,.046)],.0087)
    for i in range(13):
        x=-.030-i*.0046; y=.024+(.002 if i>7 else 0)
        wire("ribbing along handle grip","BrassDark",[(x,y,.042),(x-.0008,y+.009,.047)],.00055)
    ellipse("lock cylinder","Steel",(0,-.038,.0052),.013,.018,.0027)
    hole=[(-.004,-.050),(.004,-.050),(.002,-.041),(.006,-.035),(.004,-.030),(-.004,-.030),(-.006,-.035),(-.002,-.041)]
    solid("recessed key silhouette","Dark",hole,.00525,.00065,.00018)
    for i in range(15):
        x=rng.uniform(-.024,.024);y=rng.uniform(-.059,.060)
        if abs(x)<.012 and -.058<y<-.022:continue
        wire("catchlight scratch","Brass",[(x,y,.0040),(x+.001,y+.0052,.0042)],.00014)

def grasp():
    # Coordinates are local to the key bow; the sleeve extends away from the lock.
    tube("coat cuff and seam","Cloth",[(.018,.045,.009,.022,.021),(.020,.070,.013,.024,.024),(.023,.126,.015,.028,.029)])
    tube("wrist and knuckle bridge","Skin",[(.013,-.009,.006,.009,.010),(.018,.012,.008,.021,.014),(.020,.035,.009,.020,.013),(.018,.051,.009,.018,.011)])
    for i,x in enumerate([.003,.014,.025,.036]):
        y=-.015-i*.0020
        tube("curled finger "+str(i),"Skin",[(x,.015,.012,.0052,.0061),(x,y+.011,.017,.0054,.0059),(x,y,.010,.0053,.0054),(x-.002,y-.002,.002,.0049,.0049),(x-.003,y+.002,-.004,.0038,.0032)])
        box("short nail "+str(i),"Nail",(x-.001,y-.002,.003),(.0062,.0041,.0020),.0006)
    tube("opposed thumb","Skin",[(-.001,.013,.004,.0064,.0057),(-.012,.003,.004,.0064,.0057),(-.014,-.005,-.003,.0056,.0051),(-.007,-.009,-.008,.0049,.0035)])
    for i in range(4):
        wire("cuff stitch","Ink",[(.012+i*.004,.049,.027),(.0135+i*.004,.054,.028)],.00050)

def album():
    solid("notched leather rear cover","Leather", [(-.272,-.183),(-.286,-.174),(-.287,.171),(-.270,.185),(.270,.185),(.289,.169),(.286,-.171),(.274,-.184)],-.010,.014,.005)
    tube("worn raised binding","Edge",[(0,-.185,.004,.022,.008),(0,-.16,.007,.026,.010),(0,.155,.006,.027,.009),(0,.185,.002,.022,.007)])
    for sign in (-1,1):
        for j in range(27):
            x=sign*(.020+rng.uniform(-.0017,.0017)); y=-.157+j*.012
            wire("double saddle stitch","Paper",[(x-.0013,y,.013),(x+.0011,y+.003,.0145)],.00078)
        for end in (-1,1):
            x=sign*.274;y=end*.168
            solid("bent tinned corner cap","BrassDark",[(x-sign*.024,y),(x,y+end*.006),(x+sign*.013,y-end*.005),(x+sign*.009,y-end*.022)],.001,.009,.001)
    for i in range(20):
        x=rng.uniform(-.258,.257);y=rng.choice((-1,1))*rng.uniform(.173,.180)
        wire("cut leather nick","Edge",[(x,y,.0043),(x+.008,y-.002,.0045)],.0006)

for i,(stem,fn) in enumerate((("SonyaPhone",phone),("DoorKey",key),("PatinaLock",escutcheon),("KeyHand",grasp),("AlbumBinding",album))):
    group=bpy.data.collections.new(stem);bpy.context.scene.collection.children.link(group)
    fn()
    # Pivot all parts around a visible common origin. Apply orientation/scale
    # to geometry so Unity root transforms don't depend on imported object axes.
    basis=bpy.data.objects.new(stem+"_origin",None);group.objects.link(basis)
    for o in group.objects:
        if o!=basis:o.parent=basis
    basis.rotation_euler.x=pi/2
    bpy.ops.object.select_all(action='DESELECT')
    for o in group.objects:o.select_set(True)
    bpy.context.view_layer.objects.active=basis
    tris=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in group.objects if o.type=="MESH")
    assert 400<tris<30000,(stem,tris)
    print("FP_HERO_BLENDER",stem,len(group.objects),tris,flush=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(asset_dir,stem+'.fbx'),use_selection=True,
        axis_forward='-Z',axis_up='Y',object_types={'EMPTY','MESH'},apply_unit_scale=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
    basis.location.x=i*.34
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(source_dir,'AlbumHeroProps.blend'),compress=True)
