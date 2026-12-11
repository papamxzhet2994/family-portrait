import bpy, math, sys, os, random
from mathutils import Vector
from math import cos,sin,pi
def main():
    global M, root
    args=sys.argv[sys.argv.index('--')+1:]
    runtime, source=args
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system='METRIC'
    M={}
    def surface(n, hex, rough, metallic=0):
        m=bpy.data.materials.new(n); m.diffuse_color=tuple((((int(hex[i:i+2],16)/255)+.055)/1.055)**2.4 for i in (0,2,4))+(1,)
        m.use_nodes=True; p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color
        p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metallic
        M[n]=m
    for v in [('Kraft','A78458',.88),('Inner','71513D',.9),('Cream','CEB896',.81),('RedInk','9D372C',.69),('GoldInk','9D693B',.71),
              ('Wood','C6A36B',.78),('Spent','251C1A',.94),('Oxide','9A4431',.77),
              ('Bakelite','B9A689',.53),('Inset','534A3C',.51),('Nickel','918C79',.45,.64),
              ('Tape','302D2B',.53),('Sprocket','A59780',.48),('Seafoam','617E78',.76),('Writing','2C4350',.79)]:
        surface(*v)
    specs=[('BirthdayMatchbox', matchbox),('HallBakeliteSwitch', switch),('AdamsMixtape', tape)]
    all_assets=[]
    for stem, fn in specs:
        root=bpy.data.collections.new(stem);bpy.context.scene.collection.children.link(root)
        fn()
        bpy.ops.object.select_all(action='DESELECT')
        for o in root.objects:o.select_set(True)
        bpy.context.view_layer.objects.active=next(iter(root.objects))
        assert all(o.type=='MESH' for o in root.objects)
        tris=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in root.objects)
        assert 100 < tris < 18000,(stem,tris)
        print('FP_BLENDER',stem,len(root.objects),tris,flush=True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(runtime, stem+'.fbx'),use_selection=True,
            axis_forward='-Z',axis_up='Y',object_types={'MESH'},apply_unit_scale=True,
            mesh_smooth_type='FACE',add_leaf_bones=False, bake_anim=False)
        all_assets.append(root)
    for i,c in enumerate(all_assets):
        for o in c.objects:o.location.x+=(i-1)*.23
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(source,'IntroPersonalProps.blend'),compress=True)

def register(o,n,k):
    for c in list(o.users_collection):
        c.objects.unlink(o)
    root.objects.link(o);o.name=k+'__'+n;o.data.materials.append(M[k]);return o

def bevel(o, radius):
    bpy.context.view_layer.objects.active=o
    b=o.modifiers.new('Worn edges','BEVEL');b.width=radius;b.segments=2
    bpy.ops.object.modifier_apply(modifier=b.name)

def box(n,k,loc, size, r=.001, angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.scale=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if r: bevel(o,r)
    o.rotation_euler.z=angle
    return register(o,n,k)

def disc(n,k,x,y,z,r,depth=.001,vertices=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=r,depth=depth,location=(x,y,z))
    o=bpy.context.object;bevel(o,depth*.23)
    return register(o,n,k)

def stroke(n,k,pts, radius=.00055):
    # Beveled physical ink, wound wire, or raised embossing, baked to mesh for Unity.
    c=bpy.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=radius;c.bevel_resolution=1;c.use_fill_caps=True
    line=c.splines.new('POLY');line.points.add(len(pts)-1)
    for p,v in zip(line.points,pts):p.co=(*v,1)
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH')
    return register(bpy.context.object,n,k)

def ring(n,k,x,y,z,r,start=0,end=2*pi,w=.00065,count=24):
    return stroke(n,k,[(x+r*cos(start+(end-start)*i/count),y+r*sin(start+(end-start)*i/count),z) for i in range(count+1)],w)

def matchbox():
    box('paper sleeve','Cream',(0,0,.009),(.054,.038,.016),.0025)
    box('inner tray','Kraft',(.0205,0,.0078),(.052,.0315,.0118),.0014)
    box('tray recess','Inner',(.036,0,.013),(.0212,.0262,.0027),.0008)
    box('striker strip','Inner',(0,-.0191,.008),(.050,.001,.008),.0004)
    box('quiet rust print','RedInk',(-.001,0,.01735),(.043,.029,.0008),.001)
    for y in [-.010,.010]:
        stroke('offset printing','GoldInk',[(-.018,y,.0181),(.009,y,.0181),(.016,y*.9,.0181)],.00055)
    stroke('flame mark','Cream',[(-.007,-.005,.0181),(-.010,0,.0181),(-.005,.006,.0181),(-.002,.002,.0181),
      (.001,.007,.0181),(.005,.001,.0181),(.002,-.006,.0181),(-.007,-.005,.0181)],.0008)
    for i in range(3):
        y=-.008+i*.007
        stroke('match in opened drawer','Wood',[(.026,y,.015),(.041,y+.001,.0153)],.0011)
        disc('match head','Oxide',.042,y+.001,.0157,.00165,.0025,10)
    for i,(x,y,a) in enumerate([(0,.027,.12),(.025,.034,.32)]):
        p=(x+.036*cos(a),y+.036*sin(a),.0024)
        stroke('struck match','Wood',[(x,y,.002),(x+.018*cos(a),y+.018*sin(a),.0026),p],.00115)
        stroke('charred end','Spent',[p,(p[0]+.006*cos(a),p[1]+.006*sin(a),.0028)],.0014)

def switch():
    box('aged bevelled wall plate','Bakelite',(0,0,.008),(.084,.115,.016),.006)
    box('rocker socket','Inset',(0,0,.0165),(.032,.050,.003),.003)
    o=box('rocker with sloped face','Cream',(0,.0007,.020),(.023,.037,.008),.0025)
    o.rotation_euler.x=.20
    for y in [-.043,.043]:
        disc('washer well','Inset',0,y,.0168,.0056,.0019)
        disc('flat screw head','Nickel',0,y,.0182,.0042,.002)
        stroke('screw slot','Spent',[(-.0029,y-.0014,.01935),(.0029,y+.0014,.01935)],.00050)
    for s in [-1,1]:
        stroke('polished corner','Kraft',[(s*.036,.041,.016),(s*.037,.033,.016),(s*.037,.027,.016)],.00065)

def tape():
    box('bevelled charcoal tape shell','Tape',(0,0,.0056),(.100,.063,.0112),.0032)
    box('stepped cassette nose','Tape',(0,-.028,.0094),(.073,.013,.008),.0017)
    box('folded green label','Seafoam',(0,.010,.01135),(.086,.033,.0008),.0013)
    box('exposed reel window','Inset',(0,.003,.0121),(.057,.014,.0012),.003)
    for x in [-.021,.021]:
        disc('reel surround','Spent',x,.003,.0129,.0070,.00115)
        ring('molded reel','Sprocket',x,.003,.0136,.0048,w=.00062)
        for k in range(5):
            a=2*pi*k/5
            stroke('reel teeth','Sprocket',[(x+.0047*cos(a),.003+.0047*sin(a),.0137),(x+.00305*cos(a),.003+.00305*sin(a),.0137)],.0006)
        for y in [-.022,.025]:
            disc('corner screw','Nickel',x*1.87,y,.0115,.0018,.0006,12)
    z=.0122
    stroke('side A ink','Writing',[(-.034,.015,z),(-.031,.022,z),(-.027,.015,z)],.00058)
    stroke('side A crossbar','Writing',[(-.032,.0174,z),(-.028,.0174,z)],.00049)
    for y,xlast in [(.020,.028),(.016,.017)]:
        stroke('faded hand-lettering','Writing',[(-.020,y,z),(-.012,y+.001,z),(-.005,y-.0006,z),(.004,y+.001,z),(.011,y-.0004,z),(xlast,y,z)],.00054)
    # A thin loose tape loop lies against the notebook without jutting into the shot.
    stroke('unwound ribbon','Inner',[(.025,-.033,.007),(.033,-.043,.004),(.048,-.048,.002),
      (.057,-.039,.002),(.051,-.032,.003),(.043,-.033,.004)],.0007)
main()
