"""Third School I Blender batch: major original school fixtures and equipment."""
from math import sin,cos,pi
import math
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
    def ball(n,loc,rad,mat,segments=10,rings=6):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=loc);o=bpy.context.object
        o.scale=(rad,rad,rad) if isinstance(rad,(float,int)) else rad
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        for f in o.data.polygons:f.use_smooth=True
        return done(o,n,mat)
    def ring(n,loc,r,gauge,mat,axis=(0,0,1),seg=32,minor=6):
        bpy.ops.mesh.primitive_torus_add(major_segments=seg,minor_segments=minor,location=loc,major_radius=r,minor_radius=gauge)
        o=bpy.context.object;o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
        for f in o.data.polygons:f.use_smooth=True
        return done(o,n,mat)
    def loft(n,rings,mat,segments=24,power=1,caps=(False,False)):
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
    def radiator():
        # Nine individual cast fins with open gaps and two connected headers.
        for i in range(9):
            x=-.448+i*.112
            for y in (-.055,.066):
                cyl('Rounded cast enamel radiator column',(x,y,.32),.033,.42,'enamel',verts=12)
            for z in (.116,.536):cyl('Cast fin manifold shoulder',(x,.005,z),.039,.176,'enamel',(0,1,0),verts=12)
            box('Oxidized fin joining web',(x,.005,.325),(.026,.11,.375),'metal',.007)
        for z in (.117,.536):cyl('Continuous steel header',(0,.044,z),.025,1.064,'metal',(1,0,0),verts=16)
        for x in (-.395,.395):box('Broad cast support foot',(x,.027,.047),(.095,.14,.094),'metal',.011)
        cyl('Old valve neck',(.485,.045,.565),.018,.068,'metal',verts=12)
        ring('Mint-painted adjustment wheel',(.497,.046,.592),.032,.008,'mint',seg=20)
        cyl('Valve handle centre',(.497,.046,.592),.012,.025,'mint',verts=10)
        for a in range(3):
            th=a*2*pi/3;cyl('Cast wheel spoke',(.497+.015*cos(th),.046+.015*sin(th),.592),.005,.03,'mint',(cos(th),sin(th),0),verts=8)
    def mop_bucket():
        cx,cy=-.046,-.039
        rings=[(cx,cy,.013,.141,.141),(cx,cy,.041,.159,.159),(cx,cy,.245,.21,.21),
            (cx,cy,.258,.22,.22),(cx,cy,.269,.216,.216),(cx,cy,.266,.202,.202),
            (cx,cy,.250,.196,.196),(cx,cy,.041,.148,.148),(cx,cy,.029,.141,.141)]
        loft('Hollow rolled-rim painted metal bucket',rings,'mint',segments=32,caps=(True,True))
        ring('Rolled metal rim',(cx,cy,.264),.215,.008,'metal',seg=32)
        ring('Lower bucket reinforcement ring',(cx,cy,.048),.160,.009,'metal',seg=28)
        for s in (-1,1):
            cyl('Handle pivot',(cx+s*.21,cy,.237),.025,.016,'metal',(1,0,0),verts=12)
        pts=[(cx+.214*cos(i*pi/20),cy-.038*sin(i*pi/20),.237+.192*sin(i*pi/20)) for i in range(21)]
        tube('Continuous curved bucket bail handle',pts,.008,'metal',sides=8)
        cyl('Rubber bail grip',(cx,cy-.038,.429),.016,.078,'rubber',(1,0,0),verts=12)
        tube('Worn long wooden mop shaft',[(.116,.030,.106),(.145,.065,.51),(.218,.199,1.21)],.019,'wood',sides=12)
        softbox('Mop head fastening collar',(.109,.031,.107),(.111,.063,.062),'mint',.013)
        for i in range(12):
            a=i*2*pi/12;x=.109+.067*cos(a);y=.031+.065*sin(a)
            tube('Folded damp cotton mop strand',[(.109+.024*cos(a),.031+.024*sin(a),.113),(x,y,.059),
              (x+.025*cos(a),y+.025*sin(a),.073+.008*sin(3*a))],.011,'fabric',sides=7)
    def curtain():
        # Draped fabric panel with soft uneven pleats and a closed thin edge.
        nx,ny=30,8;verts=[];faces=[]
        for side in (-1,1):
            for j in range(ny+1):
                t=j/ny
                for i in range(nx+1):
                    u=i/nx;x=(u-.5)*2.12*(1+.035*(1-t))
                    y=(.072*sin(2*pi*u*5+.43*t)+.020*sin(2*pi*u*9-.7*t))*(.62+.38*t)
                    z=.106+.045*cos(2*pi*u*3)*(1-t)+(2.05-.106)*t+.026*sin(pi*u)*sin(pi*t)
                    verts.append((x,y+side*.005,z))
        N=(nx+1)*(ny+1)
        for j in range(ny):
            for i in range(nx):
                a=j*(nx+1)+i;q=(a,a+1,a+nx+2,a+nx+1)
                faces.append(q);faces.append(tuple(k+N for k in reversed(q)))
        rim=[*range(nx+1),*(j*(nx+1)+nx for j in range(1,ny+1)),*(ny*(nx+1)+i for i in range(nx-1,-1,-1)),*(j*(nx+1) for j in range(ny-1,0,-1))]
        for i,a in enumerate(rim):
            b=rim[(i+1)%len(rim)];faces.append((a,b,b+N,a+N))
        m=bpy.data.meshes.new('Continuous draped curtain cloth');m.from_pydata(verts,[],faces);m.update()
        import bmesh
        bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
        o=bpy.data.objects.new('Heavy naturally wrinkled curtain',m);bpy.context.collection.objects.link(o)
        for f in m.polygons:f.use_smooth=f.index<2*nx*ny
        done(o,o.name,'fabric');uv=m.uv_layers.new(name='Continuous cloth warp and weft')
        for l in m.loops:
            idx=l.vertex_index%N;uv.data[l.index].uv=((idx%(nx+1))/nx,(idx//(nx+1))/ny)
        o['custom_uv']=True
        cyl('Steel curtain rail',(0,.025,2.12),.029,2.22,'metal',(1,0,0),verts=16)
        for x in (-1.07,1.07):ball('Rounded rail finial',(x,.025,2.12),(.04,.04,.04),'metal')
        for i in range(9):
            x=-.96+i*.24
            ring('Old curtain suspension ring',(x,.025,2.107),.031,.006,'chrome',(1,0,0),seg=16)
    def green_board():
        w,h=2.18,.98
        box('Solid framed dark slate panel',(0,0,h*.5),(w-.057,.033,h-.057),'chalkboard',.004)
        for x in (-w/2+.021,w/2-.021):box('Rounded vertical wood frame',(x,0,h*.5),(.042,.063,h),'wood',.007)
        for z in (.021,h-.021):box('Rounded horizontal frame rail',(0,0,z),(w-.084,.063,.042),'wood',.007)
        box('Deep chalk gutter tray',(0,-.046,.045),(w-.15,.088,.021),'ink',.004)
        box('Raised tray lip',(0,-.085,.058),(w-.15,.012,.026),'ink',.003)
        for i in range(3):cyl('Short worn chalk stick',(-w*.26+i*.047,-.060-i*.004,.067),.007,.033,'chalk',(1,0,0),verts=10)
        box('Worn wooden eraser',(w*.298,-.049,.082),(.099,.039,.046),'wood',.008)
        # Exact exercise marks retained from historical board.
        for a,b in [((-.50,.65),(-.15,.65)),((-.49,.69),(-.49,.52)),((.06,.54),(.16,.71)),((.16,.71),(.28,.54)),
            ((.1,.61),(.24,.61)),((.44,.63),(.54,.63)),((.49,.69),(.49,.58)),((.63,.65),(.76,.65)),
            ((-.51,.36),(-.27,.36)),((-.17,.36),(.01,.36))]:
            x,z=a;xx,zz=b
            cyl('Half-erased chalk exercise streak',((x+xx)/2,-.019,(z+zz)/2),.006,math.hypot(xx-x,zz-z),'chalk',(xx-x,0,zz-z),verts=6)
    def basketball():
        box('Solid wooden school backboard',(0,.47,2.47),(1.54,.10,.90),'wood',.020)
        box('Rounded painted face panel',(0,.412,2.47),(1.48,.018,.85),'paper',.008)
        box('Heavy mount base',(0,.49,.05),(.27,.16,.10),'wood',.015)
        box('Rounded steel support pillar',(0,.51,1.12),(.14,.10,2.18),'chrome',.012)
        for x in (-.706,.706):box('Red perimeter stripe',(x,.398,2.47),(.029,.012,.82),'rustRed',.003)
        for z in (2.062,2.878):box('Red perimeter stripe',(0,.398,z),(1.44,.012,.029),'rustRed',.003)
        for x in (-.232,.232):
            box('Painted shooting square',(x,.391,2.34),(.022,.012,.31),'rustRed',.002)
            cyl('Angled hoop bracket',(x,.41,2.045),.027,.41,'chrome',(0,-.24,.33),verts=10)
        for z in (2.194,2.486):box('Painted shooting square',(0,.391,z),(.47,.012,.022),'rustRed',.002)
        box('Welded steel hoop block',(0,.29,2.19),(.16,.23,.055),'rustRed',.008)
        ring('Continuous rounded basketball hoop',(0,-.096,2.19),.384,.020,'rustRed',seg=48,minor=8)
        for j in range(12):
            a=j*pi/6;p=(.376*cos(a),-.096+.376*sin(a),2.17)
            for bend in (-1,1):
                b=a+bend*pi/12;q=(.256*cos(b),-.096+.256*sin(b),2.025);e=(.173*cos(a),-.096+.173*sin(a),1.89)
                tube('Woven tapered cotton net',[p,q,e],.005,'chalk',sides=5)
        ring('Woven net lower gathering',(0,-.096,1.89),.174,.006,'chalk',seg=24,minor=5)
    def tower():
        for x in (-.087,.087):
            for y in (-.17,.17):box('Dark rubber tower foot',(x,y,.015),(.04,.045,.030),'ink',.004)
        softbox('Rounded ivory steel desktop chassis',(0,.015,.266),(.243,.45,.466),'paper',.016)
        box('Rounded molded plastic front',(0,-.223,.271),(.211,.018,.436),'paper',.005)
        # Distinct 5.25-inch optical drive and floppy slot, recessed black bays.
        box('Recessed optical drive dark surround',(0,-.235,.425),(.170,.013,.063),'ink',.004)
        box('Rounded CD tray',(0,-.246,.427),(.150,.012,.035),'metal',.004)
        box('Thin optical drive pull slot',(0,-.253,.431),(.122,.003,.006),'ink',.001)
        box('Small drive eject tab',(.059,-.253,.409),(.023,.003,.010),'paper',.001)
        box('Dark floppy bay',(0,-.237,.337),(.158,.010,.025),'ink',.003)
        box('Beveled blank drive bay cover',(0,-.238,.301),(.150,.015,.045),'metal',.004)
        cyl('Large warm power button',(.055,-.241,.199),.020,.016,'brick',(0,1,0),verts=20)
        cyl('Small reset button',(-.039,-.241,.199),.009,.013,'chalk',(0,1,0),verts=12)
        for i in range(7):
            box('Recessed lower ventilation slot',(-.063+i*.021,-.238,.116),(.013,.005,.055),'ink',.002)
        for i in range(9):box('Rear side ventilation slot',(.118,.06+i*.013,.395),(.003,.008,.087),'metal',.001)
    def stove():
        for x in (-.54,.54):
            for y in (-.33,.33):softbox('Heavy stove foot',(x,y,.072),(.075,.075,.144),'chrome',.011)
        softbox('Rounded industrial enamel oven cabinet',(0,.022,.405),(1.18,.733,.591),'mint',.017)
        box('Rounded heavy enamel cooktop',(0,.020,.733),(1.20,.744,.068),'enamel',.012)
        box('Raised steel splashback',(0,.372,.793),(1.20,.025,.081),'chrome',.005)
        for x in (-.304,.304):
            for y in (-.147,.185):
                cyl('Black cast burner plate',(x,y,.779),.113,.028,'ink',verts=24)
                ring('Steel concentric burner ring',(x,y,.796),.103,.006,'chrome',seg=24,minor=5)
                ring('Inner burner ring',(x,y,.796),.071,.004,'chrome',seg=20,minor=5)
                for i in range(4):
                    a=i*pi/2
                    box('Raised cast pan rest',(x+.092*cos(a),y+.092*sin(a),.800),(.068,.022,.020),'ink',.004,tilt=(0,0,a))
        for x in (-.292,.292):
            box('Recessed dark oven gasket',(x,-.351,.373),(.542,.035,.334),'ink',.006)
            box('Rounded steel oven door',(x,-.373,.373),(.516,.023,.304),'chrome',.010)
            box('Inset oven door panel',(x,-.389,.373),(.451,.012,.238),'mint',.008)
            for dx in (-.15,.15):cyl('Oven handle standoff',(x+dx,-.399,.508),.013,.028,'mint',(0,1,0),verts=10)
            cyl('Continuous oven pull handle',(x,-.414,.508),.018,.324,'mint',(1,0,0),verts=14)
        for x in (-.42,-.25,-.08,.08,.25,.42):
            cyl('Rounded old Bakelite control knob',(x,-.365,.631),.024,.033,'ink',(0,1,0),verts=16)
            box('Enamel pointer mark',(x,-.384,.643),(.013,.004,.010),'enamel',.001)
    def skeleton():
        # Articulated anatomical teaching skeleton, standing on a metal display stand.
        for y in (-.139,.139):cyl('Black display stand foot',(0,y,.023),.023,.276,'ink',(1,0,0),verts=12)
        for x in (-.126,.126):cyl('Display stand lateral brace',(x,0,.027),.011,.278,'metal',(0,1,0),verts=10)
        cyl('Vertical steel support pole',(0,.110,.788),.014,1.522,'metal',verts=12)
        cyl('Upper neck support',(0,.065,1.54),.013,.09,'metal',(0,1,0),verts=10)
        # Curved vertebrae and rib cage with a visibly hollow centre.
        tube('Spinal column',[(0,.043,.939),(0,.050,1.15),(0,.024,1.425)],.021,'ceramic',sides=10)
        for i in range(11):
            z=.972+i*.039;ball('Individual vertebral section',(0,.044,z),(.028,.026,.014),'paper')
        for side in (-1,1):
            u=side
            tube('Curved clavicle',[(u*.112,0,1.337),(u*.102,.013,1.355),(u*.024,.016,1.353)],.019,'ceramic',sides=10)
            ball('Shoulder articulation',(u*.116,0,1.324),.024,'ceramic')
            tube('Narrow upper arm bone',[(u*.117,0,1.332),(u*.172,-.008,1.18),(u*.218,-.017,1.058)],.017,'ceramic',sides=10)
            ball('Elbow joint',(u*.218,-.017,1.058),.021,'ceramic')
            tube('Forearm radius',[(u*.213,-.015,1.059),(u*.248,-.070,.848)],.012,'ceramic',sides=10)
            tube('Separate ulna',[(u*.230,-.016,1.050),(u*.256,-.063,.847)],.008,'ceramic',sides=8)
            softbox('Sculpted hand palm',(u*.250,-.072,.821),(.031,.025,.055),'ceramic',.009,tilt=(0,-u*.07,0))
            for j in range(4):
                x=u*(.237+j*.008)
                tube('Individual hand phalanx',[(x,-.075,.804),(x+u*.002,-.081,.782)],.0045,'ceramic',sides=6)
            # Round hip ball and paired major leg bones.
            ball('Hip joint',(u*.069,.015,.946),(.030,.029,.031),'ceramic')
            tube('Femur',[(u*.069,.015,.946),(u*.075,.011,.747),(u*.081,-.006,.543)],.025,'ceramic',sides=10)
            ball('Patella knee joint',(u*.081,-.028,.543),(.025,.018,.031),'ceramic')
            tube('Tibia',[(u*.085,-.007,.547),(u*.073,0,.171)],.018,'ceramic',sides=10)
            tube('Separate fibula',[(u*.104,.004,.540),(u*.094,.012,.163)],.008,'ceramic',sides=8)
            ball('Ankle joint',(u*.080,0,.167),.022,'ceramic')
            tube('Foot metatarsal',[(u*.080,0,.167),(u*.085,-.090,.137),(u*.084,-.127,.127)],.018,'ceramic',sides=10)
            # Layered pelvic wing, open through the front, not a featureless slab.
            softbox('Pelvic iliac wing',(u*.066,.020,.970),(.078,.060,.082),'ceramic',.021,tilt=(0,u*.21,0))
            tube('Lower pelvic bone',[(u*.066,.020,.964),(u*.047,-.032,.925),(u*.011,-.030,.930)],.013,'ceramic',sides=8)
            for k in range(7):
                z=1.317-k*.039;w=(.082,.107,.127,.130,.122,.109,.086)[k]
                pts=[(u*.014,.045,z),(u*w*.70,.036,z-.008),(u*w,-.025,z-.022),
                    (u*w*.80,-.065,z-.034),(u*.015,-.067,z-.039)]
                tube('Individual curved rib',pts,.0085,'ceramic',sides=8)
        tube('Sternum',[(0,-.073,1.085),(0,-.060,1.315)],.015,'ceramic',sides=10)
        # Convex skull, recessed dark orbital cavities, cheekbones and separate jaw.
        ball('Rounded anatomical skull cranium',(0,.017,1.555),(.078,.067,.088),'ceramic',segments=20,rings=12)
        softbox('Sculpted maxilla',(0,-.028,1.496),(.087,.054,.045),'ceramic',.016)
        for x in (-.031,.031):
            ball('Dark inset orbital cavity',(x,-.047,1.532),(.028,.012,.023),'ink',segments=12,rings=8)
            ball('Sculpted cheekbone',(x*1.35,-.037,1.507),(.026,.024,.021),'ceramic')
        ball('Dark nasal socket',(0,-.057,1.500),(.010,.006,.017),'ink',segments=10,rings=6)
        for side in (-1,1):
            u=side;tube('Separate mandible jaw curve',[(u*.055,-.020,1.501),(u*.044,-.036,1.467),
                (u*.021,-.053,1.457),(0,-.054,1.459)],.011,'ceramic',sides=8)
        box('Dark mouth opening',(0,-.056,1.476),(.050,.012,.009),'ink',.002)
        for j in range(8):box('Small resin upper teeth',(-.024+j*.0067,-.064,1.482),(.005,.007,.008),'paper',.001)
    return {'utility-radiator':radiator,'utility-mop-bucket':mop_bucket,'folded-curtain':curtain,
        'green-board':green_board,'gym-basket-hoop':basketball,'DesktopTower':tower,'canteen-stove':stove,'SkeletonStand':skeleton}
