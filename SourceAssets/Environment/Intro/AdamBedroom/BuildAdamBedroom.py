"""Original intro-bedroom set. Blender 4.3+, exports original UV-bearing meshes.
  blender -b --factory-startup --python-exit-code 1 -P BuildAdamBedroom.py -- <resources> <source>
Model coordinates are metres; Z is up and +Y is the front of furniture.
"""
import bpy
import math
import random
import sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out,src=map(Path,sys.argv[sys.argv.index('--')+1:]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
materials={}
config={
 'Beech':((.50,.32,.18),'Veneer',.43,0),
 'Walnut':((.30,.17,.10),'Veneer',.52,0),
 'Edge':((.38,.22,.11),'Veneer',.34,0),
 'Dark':((.085,.102,.107),'Enamel',.68,0),
 'Cream':((.58,.53,.42),'Enamel',.45,0),
 'Ivory':((.75,.71,.51),'Enamel',.5,0),
 'Sage':((.27,.35,.32),'Enamel',.38,0),
 'Steel':((.42,.39,.33),'Enamel',.35,.76),
 'Bronze':((.53,.39,.22),'Enamel',.37,.64),
 'Blue':((.20,.26,.30),'Cloth',.91,0),
 'Curtain':((.55,.47,.35),'Cloth',.89,0),
 'Rust':((.49,.21,.15),'Enamel',.66,0),
 'Paper':((.74,.65,.49),'Cloth',.89,0),
 'Runner':((1,1,1),'Runner',.97,0),
 'Glass':((.10,.17,.19),'Enamel',.26,.15),
 'Lamp':((.94,.72,.4),'Enamel',.56,0),
}
for name,(tint,tex,rough,metal) in config.items():
    material=bpy.data.materials.new(name);material.diffuse_color=(*tint,1);material.use_nodes=True
    nd=material.node_tree.nodes;links=material.node_tree.links; p=nd.get('Principled BSDF')
    p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    albedo=nd.new('ShaderNodeTexImage');albedo.image=bpy.data.images.load(str(out/(tex+'.png')),check_existing=True)
    mul=nd.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1)
    links.new(albedo.outputs['Color'],mul.inputs[1]);links.new(mul.outputs[0],p.inputs['Base Color'])
    normal=nd.new('ShaderNodeTexImage'); normal.image=bpy.data.images.load(str(out/(('Cloth' if tex=='Runner' else tex)+'Normal.png')),check_existing=True)
    normal.image.colorspace_settings.name='Non-Color'
    normalmap=nd.new('ShaderNodeNormalMap');normalmap.inputs['Strength'].default_value=.5
    links.new(normal.outputs['Color'],normalmap.inputs['Color']);links.new(normalmap.outputs['Normal'],p.inputs['Normal'])
    materials[name]=material

def take(obj,name,mat):
    obj.name=mat+'__'+name;obj.data.materials.append(materials[mat]);return obj
def bevel(o,amount,segments=3):
    bpy.context.view_layer.objects.active=o
    b=o.modifiers.new('Softened manufactured edges','BEVEL');b.width=amount;b.segments=segments;b.limit_method='ANGLE'
    bpy.ops.object.modifier_apply(modifier=b.name)
    n=o.modifiers.new('Stable highlight normals','WEIGHTED_NORMAL');n.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=n.name)
def uv(o,reorient=False):
    m=o.data; u=m.uv_layers.active or m.uv_layers.new()
    dims=[max(.018,max(v.co[j] for v in m.vertices)-min(v.co[j] for v in m.vertices)) for j in range(3)]
    lo=[min(v.co[j] for v in m.vertices) for j in range(3)]
    for p in m.polygons:
        axes=sorted(range(3),key=lambda j:abs(p.normal[j]))[:2]
        if (dims[axes[0]] > dims[axes[1]]) == reorient: axes.reverse()
        for li in p.loop_indices:
            v=m.vertices[m.loops[li].vertex_index].co
            u.data[li].uv=((v[axes[0]]-lo[axes[0]])/dims[axes[0]],(v[axes[1]]-lo[axes[1]])/dims[axes[1]])
def box(name,loc,dim,mat,r=.008,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc,rotation=(0,0,rot));o=bpy.context.object;o.scale=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    take(o,name,mat)
    if r: bevel(o,r)
    uv(o)
    return o
def mesh(name,v,f,mat,smooth=True):
    m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
    o=bpy.data.objects.new(name,m);scene.collection.objects.link(o);take(o,name,mat)
    if smooth:
        for p in m.polygons:p.use_smooth=True
    uv(o);return o
def sweep(name,points,r,mat):
    cr=bpy.data.curves.new(name,'CURVE');cr.dimensions='3D';cr.resolution_u=8;cr.bevel_depth=r;cr.bevel_resolution=3;cr.use_fill_caps=True
    sp=cr.splines.new('BEZIER');sp.bezier_points.add(len(points)-1)
    for bp,p in zip(sp.bezier_points,points):bp.co=p;bp.handle_left_type=bp.handle_right_type='AUTO'
    ob=bpy.data.objects.new(name,cr);scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.convert(target='MESH');take(ob,name,mat);uv(ob);return ob
def lathe(name,origin,profile,mat,segments=40):
    ox,oy,oz=origin
    v=[(ox+cos(j*2*pi/segments)*r,oy+sin(j*2*pi/segments)*r,oz+z) for r,z in profile for j in range(segments)]
    f=[(i*segments+j,i*segments+(j+1)%segments,(i+1)*segments+(j+1)%segments,(i+1)*segments+j) for i in range(len(profile)-1) for j in range(segments)]
    return mesh(name,v,f,mat)
def uhandle(name,x,y,z,w,mat='Bronze'):
    sweep(name,[(x-w/2,y,z),(x-w*.46,y+.022,z),(x-w*.28,y+.034,z+.006),(x+w*.28,y+.034,z+.006),(x+w*.46,y+.022,z),(x+w/2,y,z)],.007,mat)
    for a in (-1,1):box(name+' escutcheon',(x+a*w/2,y,z),(.028,.009,.021),mat,.004)
def rod(name,a,b,r,mat):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=18,radius=r,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    take(o,name,mat);bevel(o,.002,2);uv(o);return o
def drawer(name,x,z,w,h,face):
    box(name+' oak drawer',(x,face,z),(w,.024,h),'Beech',.007)
    box(name+' recessed face',(x,face+.012,z),(w-.034,.009,h-.025),'Edge',.004)
    uhandle(name+' aged bail',x,face+.017,z,w*.41)
def book(name,x,y,z,w,h,th,angle,col):
    box(name+' board bottom',(x,y,z+.003),(w,h,.006),col,.003,angle)
    box(name+' writing block',(x,y,z+th*.5),(w-.009,h-.007,th-.010),'Paper',.004,angle)
    box(name+' board top',(x,y,z+th-.003),(w,h,.006),col,.003,angle)
    box(name+' rounded spine',(x-w*.44*cos(angle),y-w*.44*sin(angle),z+th*.5),(.019,h,th),col,.005,angle)
def desk():
    # 1.56 x .87 m top at .858 m: existing CRT and keyboard remain on its surface.
    box('walnut top', (0,0,.831),(1.57,.86,.054),'Beech',.024)
    box('rolled edge and lipping', (0,0,.805),(1.558,.85,.036),'Edge',.014)
    for y in (-.351,.35):
        box('tapered end foot',(-.688,y,.39),(.083,.068,.78),'Walnut',.010)
        box('brass foot ferrule',(-.688,y,.038),(.089,.075,.05),'Bronze',.004)
    box('rear knee stretcher',(-.21,-.347,.30),(.94,.052,.066),'Walnut',.009)
    box('front shaped apron',(-.27,.367,.757),(.91,.033,.062),'Walnut',.012)
    for x in (.189,.718):
        box('drawer bank raised side',(x,.014,.446),(.043,.686,.68),'Walnut',.012)
        box('short inset pedestal foot',(x,.014,.052),(.056,.673,.078),'Edge',.008)
    box('pedestal shadow back',(.451,.013,.454),(.53,.673,.643),'Dark',.006)
    for z,h in ((.678,.132),(.51,.168),(.303,.211)):
        drawer('different depth',.453,z,.472,h,.363)
    box('veneered kneehole liner',(.147,-.014,.444),(.028,.60,.59),'Beech',.007)
def nightstand():
    for x in (-.239,.239):
        for y in (-.218,.218):
            lathe('turned foot',(x,y,0),[(0,0),(.032,0),(.038,.013),(.045,.044),(.049,.079),(0,.08)],'Walnut',24)
    box('table top',(0,0,.69),(.64,.613,.056),'Beech',.021)
    for x in (-.276,.276):
        box('grain matched side',(x,0,.37),(.045,.565,.62),'Walnut',.012)
        box('bookmatched veneer inlay',(x*1.086,0,.364),(.012,.43,.517),'Beech',.004)
    box('recess cabinet shadow',(0,0,.386),(.555,.544,.58),'Dark',.009)
    drawer('morning drawer',0,.563,.50,.153,.279)
    box('lower beveled door',(0,.282,.299),(.502,.036,.345),'Beech',.009)
    box('raised lower panel',(0,.306,.299),(.42,.023,.264),'Edge',.018)
    uhandle('fingertip pull',-.14,.324,.334,.082)
    box('skirt under cupboard',(0,.254,.114),(.57,.064,.043),'Walnut',.008)
def wardrobe():
    box('shadow carcass',(0,0,1.016),(1.405,.712,1.979),'Walnut',.021)
    box('moulded plinth',(0,0,.063),(1.419,.737,.126),'Edge',.019)
    box('tiered top crown',(0,0,1.975),(1.431,.754,.115),'Edge',.016)
    box('bevel cap',(0,0,2.025),(1.438,.759,.057),'Beech',.014)
    for i,x in enumerate((-.344,.344)):
        box('separate door slab',(x,.375,1.083),(.667,.043,1.746),'Beech',.016)
        for z,h in ((.482,.461),(1.327,1.084)):
            box('raised panel outer rail',(x,.401,z),(.574,.018,h),'Walnut',.019)
            box('raised panel field',(x,.416,z),(.524,.024,h-.058),'Edge',.018)
        hx=x+(.235 if i==0 else -.235)
        uhandle('aged brass pull',hx,.422,1.03,.092)
        for z in (.414,1.658):
            rod('butt hinge pin',(x+(-.314 if i==0 else .314),.41,z-.028),(x+(-.314 if i==0 else .314),.41,z+.028),.008,'Bronze')
def chair():
    for x in (-.207,.207):
        for y in (-.176,.176):
            rod('beech leg',(x*1.21,y*1.25,.017),(x,y,.447),.028,'Walnut')
        sweep('laminated side rail',[(x,.188,.407),(x,0,.394),(x,-.185,.41)],.027,'Edge')
        sweep('rear bentwood upright',[(x,-.197,.34),(x,-.214,.532),(x,-.237,.72),(x*.95,-.217,.846)],.028,'Walnut')
    box('curved plywood seat',(0,0,.444),(.491,.439,.061),'Beech',.029)
    box('lined cushion',(0,.005,.483),(.447,.382,.063),'Blue',.024)
    box('laminated lumbar back',(0,-.214,.728),(.464,.061,.215),'Edge',.026)
    box('linen upholstery back',(0,-.175,.725),(.408,.040,.161),'Blue',.017)
def lamp():
    lathe('weighted lamp foot',(0,0,0),[(0,.002),(.077,.002),(.093,.008),(.093,.022),(.08,.035),(.028,.042),(0,.042)],'Sage')
    sweep('goose neck stem',[(0,0,.035),(0,-.015,.15),(.011,-.051,.34),(.02,.015,.42),(.017,.036,.414)],.014,'Bronze')
    lathe('spun enamel shade',(.017,.039,0),[(.112,.329),(.116,.335),(.112,.345),(.093,.374),(.068,.405),(.045,.423),(.030,.427),(.027,.414)],'Sage')
    lathe('rolled inner rim',(.017,.039,0),[(.071,.358),(.101,.331),(.108,.332),(.112,.338)],'Ivory')
    lathe('frosted lamp bulb',(.017,.039,0),[(0,.326),(.023,.333),(.034,.352),(.032,.369),(.015,.39),(0,.399)],'Lamp')
    box('toggle in base',(-.039,.042,.046),(.029,.023,.011),'Bronze',.004)
    sweep('cloth covered cable',[(.052,-.049,.011),(.124,-.086,.008),(.17,-.168,.007),(.148,-.238,.01)],.003,'Dark')
def work():
    box('angled monitor foot',(0,-.027,.023),(.295,.22,.047),'Dark',.029)
    sweep('tapered hinge neck',[(0,-.024,.047),(0,-.058,.107),(0,-.051,.193)],.042,'Dark')
    box('monitor vented shell',(0,-.028,.324),(.531,.091,.337),'Dark',.031)
    box('edge of bevelled bezel',(0,.014,.327),(.515,.028,.318),'Cream',.017)
    box('recess under screen',(0,.031,.341),(.473,.01,.272),'Dark',.013)
    box('smoked panel',(0,.037,.341),(.451,.012,.253),'Glass',.009)
    for i in range(19):
        x=-.213+i*.023
        box('rear vent',(x,-.074,.44),(.011,.002,.031),'Steel',.001)
    for i in range(5):
        box('OSD button',(.125+i*.019,.035,.186),(.012,.004,.009),'Dark',.0015)
    box('tower side sheet',(.75,-.049,-.575),(.203,.435,.566),'Dark',.019)
    box('inset tower face',(.75,.169,-.574),(.18,.046,.541),'Cream',.012)
    for j in range(2):
        box('optical disc tray',(.75,.196,-.405-j*.051),(.143,.009,.033),'Dark',.004)
    for j in range(10):
        box('tower ventilation groove',(.75,.195,-.628-j*.010),(.127,.004,.006),'Dark',.0018)
    box('power button',(.715,.199,-.521),(.028,.007,.028),'Sage',.004)
    box('USB recess',(.786,.2,-.514),(.034,.005,.011),'Dark',.002)
    sweep('signal cable',[(.055,-.065,.169),(.11,-.139,.117),(.157,-.171,.028),(.28,-.163,.006)],.0034,'Dark')
def keyboard():
    box('dished keyboard body',(-.02,.329,.017),(.423,.158,.035),'Cream',.013)
    for iy in range(4):
        for ix in range(12):
            if iy==0 and 4<=ix<=7:continue
            k=box('dished key cap',(-.204+ix*.033,.272+iy*.033,.042),(.029,.025,.014),'Ivory' if ix<10 else 'Sage',.0035)
            if iy in (1,2,3) and ix<10:
                box('worn legend',(-.2088+ix*.033,.275+iy*.033,.049),(.004,.006,.0009),'Dark',.0002)
    box('long space bar',(-.022,.272,.042),(.128,.026,.014),'Ivory',.004)
    mouse=lathe('molded mouse top',(.271,.341,.007),[(.005,0),(.031,.002),(.034,.014),(.029,.024),(.02,.031),(.0001,.033)],'Cream',32)
    for v in mouse.data.vertices:v.co.y=.341+(v.co.y-.341)*1.48
    sweep('mouse split',[(.271,.351,.039),(.271,.371,.038),(.271,.39,.031)],.001,'Dark')
    sweep('mouse cable',[(.275,.30,.02),(.31,.24,.014),(.29,.176,.007),(.33,.145,.01)],.0024,'Dark')
def dresser_detail():
    # Bowled radio cabinet and alarm setting wheel; this sits on the existing clock anchor.
    box('rounded clock radio housing',(0,0,.046),(.235,.15,.091),'Cream',.022)
    box('black lens on radio',(-.044,.074,.052),(.12,.012,.044),'Glass',.008)
    for n in range(7):
        box('radio grille',(.068,.077,.028+n*.007),(.045,.004,.003),'Dark',.001)
    for dx in (-.065,-.047,-.019,.001):
        for zz in (.045,.056):
            box('dim LED clock segment',(dx,.081,zz),(.012,.002,.0028),'Rust',.001)
    box('snooze bar',(-.036,-.006,.095),(.064,.034,.012),'Sage',.006)
    sweep('cloth radio wire',[(.091,-.042,.024),(.127,-.078,.013),(.122,-.132,.008)],.0024,'Dark')
def books():
    book('cloth bound songbook',0,0,0,.221,.162,.042,-.13,'Blue')
    book('former school atlas',.007,-.009,.042,.191,.144,.034,.17,'Rust')
    book('dog-eared personal notes',-.031,.021,.076,.155,.112,.021,-.08,'Walnut')
def stationery():
    book('lined pocket scorebook',-.036,.028,.001,.155,.221,.019,.17,'Sage')
    for i in range(11):
        x=-.121+sin(i*.18)*.012
        y=-.052+.015*i
        sweep('spiral binding',[(x+.009,y,.023),(x-.004,y,.024),(x-.011,y,.015),(x-.001,y,.009)],.0019,'Steel')
    rod('yellow pencil',(0.026,-.074,.008),(.108,.04,.008),.0043,'Edge')
    rod('pencil graphite',(.108,.04,.008),(.117,.052,.008),.0025,'Dark')
    box('eraser',(-.12,-.055,.009),(.029,.014,.016),'Rust',.003,-.3)
def radiator():
    for i in range(10):
        x=(i-4.5)*.084
        box('cast iron tall rib',(x,0,.354),(.060,.191,.509),'Cream',.026)
        box('front rib', (x,.104,.354),(.046,.037,.461),'Ivory',.019)
    for z in (.139,.566):
        rod('cast manifold',(-.449,0,z),(.45,0,z),.032,'Cream')
    for x in (-.28,.28):
        rod('radiator support',(x,-.008,.01),(x,-.008,.175),.021,'Steel')
    sweep('return pipe',[(.447,0,.142),(.494,.012,.138),(.51,.003,.097),(.502,.003,.021)],.014,'Cream')
    sweep('supply and fitting',[(-.445,0,.571),(-.494,.002,.575),(-.507,.011,.64)],.013,'Cream')
    lathe('valve handwheel',(-.506,.013,.642),[(0,0),(.029,0),(.032,.011),(.026,.023),(0,.023)],'Bronze',24)
def curtains():
    # Wide enough to flank rather than hide the existing window face.
    rod('curtain rod',(-.738,-.017,.02),(.739,-.017,.02),.013,'Walnut')
    def panel(lo,hi):
        rows,cols=29,42;verts=[];faces=[]
        for iy in range(rows):
            t=iy/(rows-1)
            for ix in range(cols):
                u=ix/(cols-1);xx=lo+u*(hi-lo)
                verts.append((xx+.014*t*sin(7*u+ix*.071),-.017+.052*cos(7*math.pi*u+.42*sin(t*pi))*(1-.18*t),
                              -1.26*t+.023*t*t*sin(u*pi*5)))
        for j in range(rows-1):
            for i in range(cols-1):
                k=j*cols+i;faces.append((k,k+1,k+cols+1,k+cols))
        o=mesh('tapered woven curtain',verts,faces,'Curtain')
        bpy.context.view_layer.objects.active=o
        mod=o.modifiers.new('Hem-backed cloth','SOLIDIFY');mod.thickness=.003
        bpy.ops.object.modifier_apply(modifier=mod.name)
        for x in (lo+.04,(lo+hi)*.5,hi-.04):
            sweep('curtain ring',[(x,-.017,.003),(x,.005,.021),(x,-.015,.047),(x,-.036,.025),(x,-.017,.003)],.0035,'Bronze')
    panel(-.685,-.363);panel(.346,.681)
def runner():
    verts=[];f=[]; q=26;w=1.54;d=1.81
    for j in range(q):
        for i in range(q):
            x=i/(q-1);y=j/(q-1)
            verts.append(((x-.5)*w+.015*sin(y*2*pi),(y-.5)*d,.005+.004*sin(x*3*pi)**2+.028*(x*y)**9))
    for j in range(q-1):
        for i in range(q-1):
            k=j*q+i;f.append((k,k+1,k+q+1,k+q))
    o=mesh('woven main runner',verts,f,'Runner')
    uv_layer=o.data.uv_layers.active
    for l in o.data.loops:
        p=verts[l.vertex_index]; uv_layer.data[l.index].uv=(p[0]/w+.5,p[1]/d+.5)
    rng=random.Random(67)
    for r in (-1,1):
        for i in range(42):
            x=(i/41-.5)*w
            sweep('cotton fringe',[(x,r*d/2,.006),(x+.003,r*(d/2+.011),.005),(x+rng.uniform(-.007,.007),r*(d/2+rng.uniform(.018,.04)),.004)],.0011,'Paper')
def window_frame():
    for x in (-.596,.596):
        box('outer wooden casement upright',(x,.012,0),(.088,.101,1.188),'Cream',.011)
    for z in (-.566,.568):
        box('painted outer crossbar',(0,.012,z),(1.183,.101,.092),'Cream',.01)
    box('bottom windowsill',(0,.063,-.635),(1.326,.238,.066),'Ivory',.010)
    box('centre wooden mullion',(0,.013,0),(.076,.097,1.12),'Cream',.008)
    for side in (-1,1):
        x=side*.303
        box('smoked evening pane',(x,-.018,.006),(.548,.014,1.046),'Glass',.005)
        for j in (-1,1):
            box('pane side molding',(x+j*.266,.026,.006),(.018,.035,1.052),'Ivory',.004)
            box('pane top molding',(x,.026,.006+j*.523),(.548,.035,.018),'Ivory',.004)
        for zz in (-.375,.388):
            rod('casement hinge',(side*.564,.082,zz-.034),(side*.564,.082,zz+.034),.008,'Bronze')
    sweep('turn handle',[(.063,.055,.025),(.064,.083,.012),(.073,.092,-.041)],.009,'Bronze')
def mirror():
    for x in (-.312,.312):
        box('outer rounded solid walnut stile',(x,.008,0),(.051,.064,.837),'Walnut',.015)
        box('inner grain bead',(x*.95,.042,0),(.012,.016,.789),'Edge',.004)
    for z in (-.396,.396):
        box('walnut mitered rail',(0,.008,z),(.670,.064,.048),'Walnut',.013)
        box('inner trim rail',(0,.043,z*.95),(.605,.014,.013),'Edge',.004)
    for x in (-.315,.315):
        for z in (-.397,.397):
            box('dark peg in mitre',(x,.042,z),(.009,.004,.009),'Bronze',.002)
funcs={'WritingDesk':desk,'NightCabinet':nightstand,'VeneerWardrobe':wardrobe,'PlywoodChair':chair,'DeskLamp':lamp,
       'Workstation':work,'KeyboardAndMouse':keyboard,'ClockRadio':dresser_detail,'Books':books,'Stationery':stationery,
       'Radiator':radiator,'WindowCasement':window_frame,'CurtainPair':curtains,'WovenRunner':runner,'MirrorFrame':mirror}
# Build sources in separate collections; native file deliberately keeps parts editable.
groups={}
for name,fn in funcs.items():
    before=set(bpy.data.objects);fn();created=[o for o in bpy.data.objects if o not in before]
    c=bpy.data.collections.new(name);scene.collection.children.link(c)
    for o in created:
        for old in list(o.users_collection):old.objects.unlink(o)
        c.objects.link(o)
    groups[name]=created
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(src/'AdamBedroomSet.blend'),compress=True)
for name,items in groups.items():
    # Join only the exported copy, so there is one draw group per surface on each prop.
    bpy.ops.object.select_all(action='DESELECT');ob=[]
    for mat in sorted({o.data.materials[0].name for o in items}):
        copies=[]
        for o in items:
            if o.data.materials[0].name!=mat:continue
            copy=o.copy();copy.data=o.data.copy();scene.collection.objects.link(copy);copies.append(copy)
        for o in copies:o.select_set(True)
        bpy.context.view_layer.objects.active=copies[0]
        if len(copies)>1:bpy.ops.object.join()
        got=bpy.context.view_layer.objects.active;got.name=mat+'__'+name
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        got.select_set(False);ob.append(got)
    for o in ob:o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',object_types={'MESH'},apply_unit_scale=True,
        add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE')
    for o in ob:bpy.data.objects.remove(o,do_unlink=True)
