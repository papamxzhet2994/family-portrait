"""Model builders called by BlenderFurniturePass.py for the facilities batch."""
from math import sin,cos,pi
import math
import bpy

def build_set(api):
    box,cyl,tube,done=(api[k] for k in ('box','cyl','tube','done'))
    def softbox(n,loc,dim,mat,b=.04,tilt=None):
        bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        m=o.modifiers.new('Rounded upholstered volume','BEVEL');m.width=min(b,min(dim)*.43);m.segments=3
        bpy.ops.object.modifier_apply(modifier=m.name)
        m=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
        if tilt:o.rotation_euler=tilt
        return done(o,n,mat)
    def sphere(n,loc,r,mat):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=loc);o=bpy.context.object;o.scale=(r,r,r)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        for f in o.data.polygons:f.use_smooth=True
        return done(o,n,mat)
    def loft(n,rings,mat,axis='z',segments=32,power=1,caps=(False,False)):
        sp=lambda x:math.copysign(abs(x)**power,x)
        v=[];f=[]
        for cx,cy,cz,rx,ry in rings:
            for i in range(segments):
                a=2*pi*i/segments;u=rx*sp(cos(a));w=ry*sp(sin(a))
                v.append((cx+u,cy+w,cz) if axis=='z' else (cx+u,cy,cz-w))
        for j in range(len(rings)-1):
            for i in range(segments):
                a=j*segments+i;b=j*segments+(i+1)%segments;f.append((a,b,b+segments,a+segments))
        if caps[0]:f.append(tuple(reversed(range(segments))))
        if caps[1]:f.append(tuple(range((len(rings)-1)*segments,len(rings)*segments)))
        m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update()
        o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
        for polygon in m.polygons:polygon.use_smooth=len(polygon.vertices)==4
        return done(o,n,mat)
    def glass_cupboard():
        box('Recessed steel base',(0,0,.043),(.89,.35,.086),'ink',.010)
        for x in (-.445,.445):box('Rounded enamel side panels',(x,0,.93),(.048,.390,1.71),'mint',.008)
        box('Enamel cap',(0,0,1.772),(.94,.39,.056),'mint',.011)
        box('Recessed cupboard backing',(0,.174,.925),(.85,.024,1.67),'ink',.004)
        for i,z in enumerate((.145,.455,.782,1.10,1.428)):
            box('Rounded enamel shelf',(0,0,z),(.86,.34,.026),'mint',.006)
            x=-.40
            for j in range((5,7,4,8,3)[i]):
                w=.034+((i*3+j*5)%4)*.009;h=.13+((i*7+j*3)%8)*.015;dep=.244
                mat=('mint','wood','blue','ink')[j%4];y=.006+(j%3)*.008
                for sign in (-1,1):box('Worn textbook cover',(x+sign*w*.44,y,z+.014+h*.5),(w*.12,dep,h),mat,0)
                box('Cream recessed pages',(x,y+.004,z+.014+h*.5),(w*.76,dep*.89,h*.90),'paper',0)
                box('Rounded bound spine',(x,y-dep*.49,z+.014+h*.5),(w,dep*.14,h),mat,.002);x+=w+.010
        for cx in (-.215,.215):
            for z in (.20,1.665):box('Rounded chrome cabinet rail',(cx,-.206,z),(.418,.022,.035),'chrome',.004)
            for x in (cx-.205,cx+.205):box('Glass sash upright',(x,-.207,.93),(.025,.027,1.49),'metal',.003)
        for sign in (-1,1):
            x=sign*.035
            box('Handle base plate',(x,-.220,.88),(.035,.014,.134),'ink',.003)
            for z in (.84,.93):cyl('Handle standoff',(x,-.234,z),.009,.025,'metal',(0,1,0),verts=8)
            cyl('Chrome cabinet grip',(x,-.247,.885),.010,.11,'chrome',verts=10)
            # Original glassGreen is opaque; keep only thin reflections instead of opaque panes.
            box('Faded glass reflection',(sign*.26,-.209,1.24),(.090,.003,.006),'glassGreen',0,tilt=(0,-sign*.29,0))
    def balance_bench():
        box('Rounded solid timber balance seat',(0,0,.361),(1.94,.38,.077),'varnish',.013)
        box('Pale timber worn front lip',(0,-.181,.383),(1.87,.012,.008),'paper',.001)
        box('Structural timber stretcher',(0,0,.11),(1.79,.12,.075),'varnish',.007)
        for x in (-.72,.72):
            for y in (-.17,.17):
                tube('Splayed tubular bench leg',[(x,y,.03),(x,y*.84,.14),(x,y*.62,.32)],.027,'mint')
                box('Old rubber base shoe',(x,y,.018),(.12,.106,.036),'rubber',.007)
            cyl('Cross brace',(x,0,.19),.017,.25,'mint',(0,1,0),verts=10)
            for y in (-.115,.115):cyl('Flush metal fixing head',(x,y,.401),.013,.003,'metal',verts=10)
    def wall_bars():
        for x in (-.446,.446):
            box('Solid rounded Swedish ladder upright',(x,.035,1.26),(.098,.11,2.52),'varnish',.012)
            for z in (.16,1.36,2.36):
                box('Steel wall mounting bracket',(x,.096,z),(.094,.045,.057),'metal',.007)
                for dx in (-.027,.027):cyl('Mounting rivet',(x+dx,.124,z),.008,.009,'metal',(0,1,0),verts=8)
        for i in range(12):
            z=.199+i*.200
            cyl('Rounded worn hardwood rung',(0,-.022,z),.035,.82,'varnish',(1,0,0),verts=16)
            cyl('Pale worn rung crest',(0,-.049,z+.020),.004,.64,'paper',(1,0,0),verts=8)
        for x in (-.402,.402):cyl('Top steel securing bracket',(x,-.035,2.36),.019,.13,'metal',(0,-.65,.76),verts=10)
    def vault_horse():
        for x in (-.65,.65):
            for y in (-.237,.237):
                tube('Angled wooden horse leg',[(x,y,.036),(x*.95,y*.92,.28),(x*.83,y*.63,.99)],.043,'varnish',sides=10)
                box('Moulded rubber foot',(x,y,.035),(.105,.101,.07),'rubber',.010)
                tube('Metal adjustment sleeve',[(x*.98,y*.96,.17),(x*.92,y*.85,.45)],.047,'metal',sides=10)
            cyl('Steel transverse support',(x*.92,0,.42),.020,.416,'metal',(0,1,0),verts=10)
        softbox('Continuous rounded vaulting horse body',(0,0,1.067),(1.502,.498,.215),'varnish',.083)
        for x in (-.704,.704):
            softbox('Rounded dark end cap',(x,0,1.067),(.065,.48,.201),'rubber',.035)
            for y in (-.204,.204):cyl('Pale seam line',(x,y,1.067),.005,.177,'paper',verts=8)
            cyl('Pale top seam',(x,0,1.174),.004,.39,'paper',(0,1,0),verts=8)
    def ball_rack():
        for x in (-.413,.413):
            for y in (-.20,.20):cyl('Rounded tubular rack upright',(x,y,.502),.021,.955,'metal',verts=12)
        for z in (.29,.60,.885):
            for y in (-.195,.195):cyl('Painted outer rail',(0,y,z),.022,.91,'mint',(1,0,0),verts=10)
            for y in (-.057,.057):cyl('Inner supporting ball cradle rail',(0,y,z-.005),.017,.85,'mint',(1,0,0),verts=10)
            for x in (-.39,.39):cyl('Cross-member',(x,0,z),.018,.39,'metal',(0,1,0),verts=10)
        for i,(x,z,y,r,c) in enumerate([(-.255,.398,.023,.133,'rustRed'),(.054,.408,.02,.123,'paper'),(.294,.401,-.01,.111,'blue'),
            (-.181,.719,.019,.137,'paper'),(.153,.712,.008,.128,'rustRed'),(.23,.958,.034,.078,'mint')]):
            sphere('Old sewn sports ball',(x,y,z),r,c)
            # Curved seam bands: loops stop just short of repeating the root point, keeping valid winding.
            for a in range(2 if i in (0,4) else 1):
                pts=[(x+(r+.001)*cos(j*2*pi/36),y+(r+.001)*sin(j*2*pi/36)*cos(a*pi/2),
                      z+(r+.001)*sin(j*2*pi/36)*sin(a*pi/2)) for j in range(36)]
                tube('Worn ball seam',pts,.0035,'rubber',sides=5)
    def examination_couch():
        for x in (-.24,.24):
            for y in (-.70,.68):
                tube('Rounded chrome frame',[(x,y,.027),(x,y,.14),(x*.95,y*.94,.645)],.021,'chrome',sides=12)
                cyl('Rubber floor foot',(x,y,.023),.034,.046,'rubber',verts=12)
            cyl('Long welded lower brace',(x,0,.272),.016,1.35,'metal',(0,1,0),verts=10)
            cyl('Upper stretcher tube',(x,0,.603),.022,1.48,'chrome',(0,1,0),verts=12)
        for y in (-.62,.50):cyl('Transverse support',(0,y,.47),.013,.47,'chrome',(1,0,0),verts=10)
        softbox('Rounded foam examination mattress',(0,.275,.685),(.627,1.31,.104),'mint',.043)
        box('Thin folded disposable paper cover',(0,.32,.743),(.58,1.08,.007),'paper',.002)
        softbox('Raised hinged padded backrest',(0,-.649,.786),(.623,.54,.092),'mint',.039,tilt=(-.24,0,0))
        softbox('Paper-covered pillow',(0,-.791,.865),(.512,.243,.064),'paper',.023,tilt=(-.24,0,0))
        for x in (-.245,.245):
            tube('Metal reclining brace',[(x,-.384,.652),(x,-.715,.782)],.022,'metal',sides=10)
            cyl('Reclining pivot',(x,-.40,.658),.027,.032,'chrome',(1,0,0),verts=12)
    def enamel_sink():
        for x in (-.214,.214):
            for y in (-.140,.144):
                tube('Rounded support leg',[(x,y,.027),(x,y,.15),(x*.98,y*.94,.655)],.017,'chrome',sides=10)
                cyl('Rubber support foot',(x,y,.019),.027,.038,'rubber',verts=10)
            cyl('Welded frame brace',(x,0,.211),.015,.255,'chrome',(0,1,0),verts=10)
        outer=[(0,0,.610,.218,.164),(0,0,.629,.235,.176),(0,0,.714,.273,.204),(0,0,.743,.276,.210),
               (0,0,.757,.269,.205),(0,0,.762,.255,.190),(0,0,.757,.232,.170)]
        loft('Curved enamel basin outer wall and rolled rim',outer,'enamel',power=.55,caps=(True,False))
        inner=[outer[-1],(0,0,.740,.220,.161),(0,-.009,.704,.188,.132),(0,-.010,.675,.140,.092),(0,-.010,.659,.084,.057)]
        loft('Deep porcelain basin cavity',inner,'ceramic',power=.55,caps=(False,True))
        cyl('Steel drain rim',(0,-.010,.666),.031,.016,'metal',verts=20)
        cyl('Black drain centre',(0,-.010,.675),.020,.003,'ink',verts=16)
        tube('Curved old chrome tap',[(.005,.173,.751),(.005,.173,.842),(.005,.169,.877),(.005,.151,.905),
             (.005,.112,.916),(.005,.072,.909),(.005,.043,.890),(.005,.033,.872)],.015,'chrome',sides=12)
        for x in (-.133,.138):
            cyl('Tap valve stem',(x,.153,.771),.016,.046,'chrome',verts=12)
            cyl('Dark tap cross handle',(x,.153,.795),.009,.056,'rubber',(1,0,0),verts=10)
            cyl('Dark tap cross handle',(x,.153,.795),.009,.045,'rubber',(0,1,0),verts=10)
        tube('Exposed S-trap waste pipe',[(0,0,.608),(0,0,.456),(0,.032,.419),(0,.078,.412),
             (0,.122,.423),(0,.174,.469),(0,.213,.480)],.019,'chrome',sides=12)
    def crt_monitor():
        for x in (-.13,.13):
            for y in (-.115,.115):box('Rubber monitor foot',(x,y,.015),(.05,.05,.03),'ink',.004)
        softbox('Weighted ivory monitor pedestal',(0,.02,.065),(.31,.30,.09),'metal',.024)
        cyl('Swivel collar',(0,.015,.113),.083,.061,'paper',verts=20)
        body=[(0,-.225,.344,.239,.174),(0,-.225,.335,.268,.203),(0,-.198,.335,.270,.207),(0,.02,.335,.262,.201),
              (0,.150,.335,.230,.174),(0,.222,.335,.185,.142),(0,.244,.335,.150,.115)]
        loft('Rounded tapered ivory CRT housing',body,'paper',axis='y',power=.37,caps=(False,True))
        bezel=[(0,-.225,.344,.239,.174),(0,-.247,.348,.230,.167),(0,-.251,.348,.199,.142),(0,-.254,.348,.184,.128)]
        loft('Dark rounded CRT bezel',list(reversed(bezel)),'ink',axis='y',power=.44)
        screen=[(0,-.283,.348,.041,.030),(0,-.280,.348,.095,.070),(0,-.270,.348,.146,.104),(0,-.254,.348,.184,.128)]
        loft('Convex green glass screen',screen,'screen',axis='y',power=.52,caps=(True,False))
        for j in range(7):box('Rear ventilation slot',(.13,.15-j*.018,.486),(.103,.008,.003),'metal',.001)
        cyl('Ivory power button',(.187,-.252,.191),.010,.016,'chalk',(0,1,0),verts=14)
        box('Faded green power indicator',(.145,-.254,.192),(.015,.003,.009),'mint',.001)
        for j in range(8):box('Speaker vent',(-.060+j*.020,-.250,.172),(.011,.005,.013),'metal',.001)
    return {'glass-cupboard':glass_cupboard,'gym-balance-bench':balance_bench,'gym-wall-bars':wall_bars,
            'gym-vault-horse':vault_horse,'gym-ball-rack':ball_rack,'ExaminationCouch':examination_couch,
            'EnamelSink':enamel_sink,'CRTMonitor':crt_monitor}
