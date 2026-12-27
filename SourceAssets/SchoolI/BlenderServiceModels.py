"""Large original canteen and workshop fittings, fourth School I Blender batch."""
from math import sin,cos,pi
import math
import random
import bpy
from mathutils import Vector

def build_set(api):
    box,cyl,tube,done=(api[k] for k in ('box','cyl','tube','done'))
    def softbox(n,loc,dim,mat,b=.04,tilt=None):
        bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        m=o.modifiers.new('Rounded material edges','BEVEL');m.width=min(b,min(dim)*.43);m.segments=2
        bpy.ops.object.modifier_apply(modifier=m.name)
        m=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
        if tilt:o.rotation_euler=tilt
        return done(o,n,mat)
    def ring(n,loc,r,gauge,mat,axis=(0,0,1),seg=28,minor=6):
        bpy.ops.mesh.primitive_torus_add(major_segments=seg,minor_segments=minor,location=loc,major_radius=r,minor_radius=gauge)
        o=bpy.context.object;o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
        for f in o.data.polygons:f.use_smooth=True
        return done(o,n,mat)
    def loft(n,rings,mat,segments=32,power=1,caps=(False,False)):
        sp=lambda x:math.copysign(abs(x)**power,x);v=[];f=[]
        for x,y,z,rx,ry in rings:
            for i in range(segments):
                a=i*2*pi/segments;v.append((x+rx*sp(cos(a)),y+ry*sp(sin(a)),z))
        for j in range(len(rings)-1):
            for i in range(segments):
                a=j*segments+i;b=j*segments+(i+1)%segments;f.append((a,b,b+segments,a+segments))
        if caps[0]:f.append(tuple(reversed(range(segments))))
        if caps[1]:f.append(tuple(range((len(rings)-1)*segments,len(rings)*segments)))
        m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
        for p in m.polygons:p.use_smooth=len(p.vertices)==4
        return done(o,n,mat)
    def prism(n,outline,y0,y1,mat):
        # A closed extruded silhouette with the front visible from -Y.
        count=len(outline);v=[(x,y,z) for y in (y0,y1) for x,z in outline]
        f=[tuple(reversed(range(count))),tuple(range(count,2*count))]
        for i in range(count):
            j=(i+1)%count;f.append((i,j,j+count,i+count))
        m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update()
        import bmesh
        bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
        o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
        return done(o,n,mat)
    def serving_hatch():
        # True open service aperture above a solid counter, not a closed fake wall.
        for x in (-.739,.739):
            softbox('Rounded enamel side pillars',(x,.141,1.34775),(.157,.285,.8725),'mint',.012)
        box('Broad rolled top surround',(0,.141,1.88),(1.65,.285,.192),'mint',.012)
        box('Solid lower service counter',(0,.141,.438),(1.65,.285,.876),'mint',.009)
        # Exact historical counter working surface at 0.9115m, serving equipment unaffected.
        softbox('Worn substantial varnished counter top',(0,-.021,.875),(1.65,.59,.073),'varnish',.016)
        for i,x in enumerate((-.55,-.27,.01,.29,.572)):
            box('Recessed panel reveal',(x,-.010,.421),(.270,.018,.784),'mint',.005)
            softbox('Individual old enamel lower panel',(x,-.026,.421),(.248,.025,.762),'enamel',.010)
            box('Narrow folded metal panel edge',(x,-.039,.769),(.202,.012,.014),'metal',.003)
        for x in (-.617,.617):
            box('Rounded rolling shutter guide',(x,-.013,1.285),(.045,.031,.747),'metal',.006)
            box('Dark recessed shutter channel',(x,-.033,1.285),(.015,.006,.720),'ink',.001)
        softbox('Raised retracted shutter cassette',(0,.012,1.738),(1.26,.074,.093),'chalkboard',.018)
        # Rolled shutter only above aperture, each pressed rib has actual rounded edges.
        for i in range(6):
            z=1.627+i*.017;box('Individual rolled steel shutter rib',(0,.021,z),(1.24,.031,.014),'metal',.003)
        box('Pale old sign enamel plaque',(0,-.014,1.899),(.62,.014,.089),'enamel',.007)
        for i,w in enumerate((.266,.188,.244)):
            box('Faded original sign line',(0,-.023,1.871+i*.021),(w,.003,.005),'ink',.001)
    def stockpot():
        # Rounded heavy steel cookware, separate rolled-rim lid and functional handle silhouette.
        body=[(0,0,0,.238,.238),(0,0,.023,.264,.264),(0,0,.043,.277,.277),
              (0,0,.464,.279,.279),(0,0,.497,.282,.282),(0,0,.514,.294,.294),
              (0,0,.517,.273,.273),(0,0,.488,.260,.260),(0,0,.034,.243,.243)]
        loft('Hollow curved stainless steel stockpot body',body,'chrome',caps=(True,True))
        ring('Rolled top steel lip',(0,0,.515),.287,.008,'chrome')
        lid=[(0,0,.517,.286,.286),(0,0,.529,.296,.296),(0,0,.542,.297,.297),
             (0,0,.555,.266,.266),(0,0,.570,.235,.235),(0,0,.576,.108,.108)]
        loft('Separate softly domed stockpot lid',lid,'chrome',caps=(False,True))
        ring('Old rubber lid gasket',(0,0,.529),.290,.006,'rubber')
        for s in (-1,1):
            for y in (-.055,.055):
                box('Rubber isolation handle mount',(s*.274,y,.421),(.014,.027,.041),'rubber',.005)
            pts=[(s*.272,-.055,.428),(s*.325,-.053,.428),(s*.365,-.047,.424),
                 (s*.383,-.030,.413),(s*.383,.030,.413),(s*.365,.047,.424),
                 (s*.325,.053,.428),(s*.272,.055,.428)]
            tube('Curved steel D-handle',pts,.011,'chrome',sides=10)
        cyl('Lid knob steel stud',(0,0,.604),.037,.056,'chrome',verts=16)
        softbox('Rounded heatproof bakelite lid grip',(0,0,.628),(.132,.126,.038),'rubber',.017)
    def drink_urn():
        cy=.048
        rings=[(0,cy,0,.188,.188),(0,cy,.020,.213,.213),(0,cy,.037,.216,.216),
               (0,cy,.067,.209,.209),(0,cy,.091,.197,.197),(0,cy,.514,.204,.204),
               (0,cy,.558,.201,.201),(0,cy,.584,.188,.188),(0,cy,.618,.171,.171)]
        loft('Rounded aged stainless tea urn',rings,'chrome',segments=32,caps=(True,True))
        ring('Rolled steel lower bead',(0,cy,.080),.205,.008,'chrome')
        ring('Old rubber insulation band',(0,cy,.439),.205,.006,'rubber')
        lid=[(0,cy,.617,.177,.177),(0,cy,.636,.177,.177),(0,cy,.651,.160,.160),(0,cy,.660,.138,.138)]
        loft('Rounded painted removable tea urn lid',lid,'mint',segments=28,caps=(False,True))
        cyl('Black lid knob',(0,cy,.673),.027,.025,'rubber',verts=16)
        softbox('Original enamel badge',(0,-.151,.381),(.17,.011,.086),'enamel',.005)
        for i in range(2):box('Unlettered old blue label rule',(-.013,-.157,.367+.025*i),(.103-.03*i,.004,.009),'blue',.001)
        # Broad vintage tap assembly, curved downspout and separate handle.
        cyl('Large rounded tap union',(0,-.160,.211),.039,.025,'chrome',(0,1,0),verts=16)
        pts=[(0,-.153,.211),(0,-.205,.211)]+[(0,-.205-.040*sin(i*pi/16),.211-.040*(1-cos(i*pi/16))) for i in range(1,9)]
        tube('Curved steel pouring spout',pts,.022,'chrome',sides=12)
        cyl('Tap valve stem',(0,-.235,.243),.012,.045,'chrome',verts=12)
        softbox('Black tap lever',(0,-.235,.259),(.107,.035,.028),'rubber',.011)
    def washbasin():
        # Real hollow wash trough and rounded drawn-enamel edge.
        for x in (-.299,.299):
            for y in (-.151,.151):
                tube('Rounded steel washbasin frame',[(x,y,.02),(x,y,.15),(x*.99,y*.97,.71)],.023,'chrome',sides=12)
        cyl('Reinforced horizontal frame brace',(0,.169,.446),.017,.615,'chrome',(1,0,0),verts=10)
        outer=[(0,.005,.694,.285,.158),(0,.005,.710,.315,.177),(0,.005,.756,.365,.218),
               (0,.005,.801,.3835,.231),(0,.005,.820,.375,.228),(0,.005,.832,.350,.212)]
        loft('Rounded stainless trough outer shell',outer,'chrome',segments=32,power=.46,caps=(True,False))
        inner=[outer[-1],(0,.005,.830,.326,.192),(0,.005,.803,.287,.160),
               (0,.005,.749,.220,.106),(0,.005,.728,.155,.074)]
        loft('Inward curved true enamel basin cavity',inner,'enamel',segments=32,power=.46,caps=(False,True))
        cyl('Dark inset floor drain',(0,.005,.732),.033,.008,'ink',verts=20)
        ring('Polished drain surround',(0,.005,.734),.032,.004,'chrome',seg=20)
        box('Raised enamel splashback',(0,.212,.869),(.757,.053,.109),'enamel',.010)
        for x in (-.159,.159):
            tube('Curved tall chrome wash tap',[(x,.163,.832),(x,.163,.977),(x,.156,1.029),
                 (x,.112,1.056),(x,.078,1.048),(x,.055,1.009)],.016,'chrome',sides=12)
            cyl('Tap stem',(x,.165,.952),.012,.040,'chrome',verts=10)
            softbox('Old blue tap handle',(x,.165,.973),(.061,.042,.016),'blue',.007)
        tube('Exposed waste pipe',[(0,.065,.709),(0,.065,.483),(0,.080,.444),(0,.112,.421),
             (0,.175,.421),(0,.210,.432),(0,.224,.49)],.023,'chrome',sides=12)
    def vice_bench():
        # Robust old timber woodworking bench; top working plane is exactly 0.8615m.
        for x in (-.745,.745):
            for y in (-.2825,.2825):
                box('Heavy rounded timber bench leg',(x,y,.3985),(.095,.095,.797),'varnish',.009)
            box('Timber transverse stretcher',(x,-.008,.364),(.079,.565,.063),'varnish',.007)
        box('Long structural rear stretcher',(0,.28,.364),(1.488,.06,.081),'varnish',.009)
        for x in (-.65,.65):box('Upper bracing block',(x,0,.743),(.11,.53,.088),'varnish',.007)
        softbox('Thick rounded bench top',(0,.029,.809),(1.68,.733,.105),'varnish',.018)
        box('Dark recessed bench apron',(.14,-.348,.756),(.28,.031,.073),'ink',.004)
        for x in (-.55,-.46,-.37,-.28):cyl('Flush peg hole',(x,-.180,.862),.015,.003,'ink',verts=12)
        # The vice remains a recognisable small cast fixture with the original maximum height.
        softbox('Cast iron vice base',(-.497,-.250,.890),(.35,.252,.058),'rustRed',.017)
        softbox('Rounded fixed jaw housing',(-.588,-.250,.930),(.122,.262,.138),'rustRed',.020)
        softbox('Separate moving jaw housing',(-.396,-.250,.930),(.122,.262,.138),'metal',.018)
        for x in (-.588,-.396):
            box('Dark inset jaw pad',(x,-.272,.998),(.124,.213,.039),'ink',.005)
        cyl('Rounded old vice spindle',(-.55,-.302,.907),.016,.32,'metal',(1,0,0),verts=12)
        cyl('Rounded vice cross handle',(-.725,-.301,.906),.012,.146,'metal',verts=10)
        for z in (.838,.974):cyl('Handle end cap',(-.725,-.301,z),.017,.014,'ink',verts=12)
    def toolboard():
        softbox('Rounded timber peg board',(0,.068,.498),(1.015,.052,.996),'wood',.009)
        # True shallow dark peg holes, evenly spaced and low-detail.
        for i in range(8):
            for j in range(7):
                x=-.418+.119*i;z=.118+.102*j
                cyl('Dark peg hole recess',(x,.038,z),.007,.003,'ink',(0,1,0),verts=8)
        box('Deep rounded lower tool ledge',(0,-.023,.154),(.97,.167,.038),'wood',.008)
        # Recognisable hanging saw with solid tooth silhouette and thick handle.
        outline=[(-.395,.620)]
        for j in range(12):
            x=-.386+.023*j;z=.621+.0013*j
            outline.extend([(x,z),(x+.011,z-.022),(x+.019,z)])
        outline += [(-.104,.638),(-.094,.760),(-.360,.801)]
        prism('Thin worn saw blade',outline,.016,.022,'metal')
        tube('Rounded blue saw D-handle',[(-.107,.012,.746),(-.055,.012,.744),(.001,.012,.729),
             (.023,.012,.665),(-.023,.012,.619),(-.068,.012,.632),(-.106,.012,.653)],.017,'blue',sides=10)
        # Hammer, wrench and file are separate simple sculpted shapes.
        softbox('Rounded old hammer head',(.210,.008,.827),(.163,.05,.054),'metal',.012)
        tube('Wooden hammer handle',[(.207,.005,.812),(.197,.009,.67),(.176,.012,.517)],.021,'wood',sides=10)
        cyl('Spanner handle',(.346,.006,.574),.018,.247,'metal',(.054,.002,.241),verts=12)
        tube('Open spanner fork left',[(.373,.006,.690),(.349,.006,.744),(.381,.006,.792)],.017,'metal',sides=10)
        tube('Open spanner fork right',[(.373,.006,.690),(.413,.006,.720),(.417,.006,.777)],.017,'metal',sides=10)
        tube('Narrow metal hand file', [(-.321,.007,.29),(-.080,.009,.441)],.015,'metal',sides=10)
        tube('Rounded blue file grip',[(-.427,.008,.218),(-.319,.008,.292)],.021,'blue',sides=12)
        for x,z in ((-.39,.79),(.21,.875),(.39,.80),(-.30,.45)):
            cyl('Hanging steel peg',(x,.034,z),.008,.042,'metal',(0,1,0),verts=8)
    def timber_rack():
        for x in (-.7265,.7265):
            for y in (-.2035,.2035):box('Rounded steel stock rack upright',(x,y,.8125),(.048,.048,1.625),'metal',.006)
        for z in (.16,.639,1.119):
            for y in (-.204,.204):box('Mint painted rack longitudinal beam',(0,y,z),(1.50,.044,.045),'mint',.006)
            for x in (-.54,-.18,.18,.54):box('Steel rack transverse support',(x,0,z),(.045,.431,.039),'metal',.004)
        rng=random.Random(606)
        for z in (.203,.682,1.161):
            for i in range(4):
                x=rng.uniform(-.09,.09);y=-.141+i*.091;ln=rng.uniform(.98,1.33);dep=rng.uniform(.055,.080)
                mat='wood' if i%2==0 else 'paper'
                # Separate actual stacked timber boards with rounded end edges.
                box('Sawn wood stock board',(x,y,z),(ln,dep,.042),mat,.004,tilt=(0,0,(i-1.5)*.004))
                box('Small metal stock band',(x-.33,y,z+.022),(.033,.079,.003),'metal',.0007)
        for i,x in enumerate((-.511,-.293,.389,.564)):
            top=rng.uniform(1.33,1.59)
            # Upright plank stock uses rectangular timber profiles, rather than faceted cylinders.
            length=math.hypot(.31,top-.041)
            box('Leaning square-section timber plank',(x+.021,-.051,(top+.041)/2),
                (.085,.082,length),'wood',.004,tilt=(-math.atan2(.31,top-.041),.026,0))
    return {'canteen-serving-hatch':serving_hatch,'canteen-stockpot':stockpot,'canteen-drink-urn':drink_urn,
        'canteen-washbasin':washbasin,'workshop-vice-bench':vice_bench,'workshop-toolboard':toolboard,
        'workshop-timber-rack':timber_rack}
