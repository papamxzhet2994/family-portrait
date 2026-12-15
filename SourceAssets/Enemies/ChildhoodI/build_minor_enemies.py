"""Blender 5.2: blender -b --python SourceAssets/Enemies/ChildhoodI/build_minor_enemies.py
Run from the Unity checkout root. Original meshes, mapped surfaces and bestiary plates.
"""
import bpy
import math as m
import random as r
from pathlib import Path
from mathutils import Vector

ROOT = Path.cwd() / 'Assets/_Game/Floors/ChildhoodI/MinorEnemies'
ART = ROOT / 'Art'
PORTRAIT = ROOT / 'Resources/ChildhoodIMinor/Bestiary'
for d in (ART, PORTRAIT): d.mkdir(parents=True, exist_ok=True)
TAU = m.tau
PALETTES = [
    dict(Carbon=(50,42,45), Chitin=(111,62,49), Ivory=(206,168,103), Rust=(152,69,46)),
    dict(Thorax=(78,111,91), Abdomen=(73,65,81), Wing=(151,183,170), Vein=(79,127,116), Compound=(178,82,73)),
    dict(Felt=(138,130,113), Lint=(189,174,145), Thread=(112, 80,83), Eye=(237,220,165), Soot=(48,39,49)),
    dict(Enamel=(96,157,142), Patina=(62,84,76), Tin=(174,146,95), Painted=(193,113,64), Black=(49,43,40))
]
rng = r.Random(232)
materials = {}
folder = ART

def material(name,col):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=tuple(t/255. for t in col)+(1,)
    mat.use_nodes=True
    nd=mat.node_tree.nodes
    bs=nd.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.82 if name in ('Felt','Thread','Lint') else .52 if name in ('Wing','Tin','Enamel','Chitin','Compound') else .68
    resolution=192
    tex=bpy.data.images.new(name,resolution,resolution,alpha=False)
    pix=[]; surface=[]
    rr=r.Random(sum(ord(c) for c in name)*313)
    for py in range(resolution):
        for px in range(resolution):
            x,y=px*128/resolution,py*128/resolution
            chip = rr.random()
            n=.84+.072*m.sin(.16*x+.48*m.sin(y*.20))+.056*m.cos(y*.122+x*.07)+rr.uniform(-.10,.10)
            if name in ('Felt','Lint','Thread'):
                n*=.95+.13*m.sin(x*2.7+y*.48)
                if chip < .026: n*=1.28
            elif name == 'Wing':
                n*=.97+.16*m.cos(y*.13+x*.43+1.6*m.sin(x*.06))
                if chip < .026: n*=.81
            elif name == 'Compound':
                n*=1.06 if (x+y//4*3)%8>2 and y%6>1 else .73
            elif name in ('Enamel','Painted','Tin','Patina'):
                # Staggered wear lines and larger rubbed patches survive the game-camera mip.
                wear=.10*m.sin(x*.12+y*.16)+.13*m.sin(x*.32-y*.37)+.15*m.cos(x*.08+y*.19)
                if wear>.27 or chip < .022 or (x*23 + y*3)%113 < 2: n*=.71
                if wear<-.25: n*=1.23
                n*=.985+.11*m.cos(x*.05-y*.133)
            else:
                n*=.97+.09*m.cos(x*.44+y*.12)
                if chip < .014: n*=1.37
            pix.extend([max(0,min(1,k*n/255)) for k in col]+[1])
            base=.08 if name in ('Felt','Lint','Thread') else .49 if name in ('Wing','Chitin','Tin','Enamel','Compound') else .25
            polish=max(.05,min(.71,base+(n-.86)*.47-.06*m.sin(x*.17+y*.26)))
            metal=max(0.,min(.55, (.28 if name=='Tin' else .08 if name in ('Enamel','Patina') else 0.)+(1-n)*.20))
            surface.extend([metal,0,0,polish])
    tex.pixels=pix
    tex.filepath_raw=str(folder/(name+'.png'))
    tex.file_format='PNG'
    tex.save()
    packed=bpy.data.images.new(name+' Surface',resolution,resolution,alpha=True)
    packed.colorspace_settings.name='Non-Color'
    packed.pixels=surface
    packed.filepath_raw=str(folder/(name+'-Surface.png'))
    packed.file_format='PNG'
    packed.save()
    tx=nd.new('ShaderNodeTexImage'); tx.image=tex
    mat.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
    if name in ('Eye','Ivory'):
        bs.inputs['Emission Color'].default_value=tuple(t/255. for t in col)+(1,)
        bs.inputs['Emission Strength'].default_value=.14
    return mat

def mesh(name,verts,faces,mat,parent,origin=(0,0,0),uv=None,smooth=False):
    data=bpy.data.meshes.new(name)
    v=Vector(origin)
    data.from_pydata([Vector(p)-v for p in verts],[],faces);data.update()
    o=bpy.data.objects.new(name,data); bpy.context.collection.objects.link(o)
    o.parent=parent; o.location=v
    data.materials.append(materials[mat])
    l=data.uv_layers.new(name='SurfaceUV')
    for poly in data.polygons:
        poly.use_smooth=smooth
        for li in poly.loop_indices:
            idx=data.loops[li].vertex_index
            p=Vector(verts[idx])
            l.data[li].uv=uv[idx] if uv else ((p.x*1.25+p.y*.41+.5)%1,(p.z*1.44+p.y*.85+.5)%1)
    return o

def joint(name,at,parent):
    o=bpy.data.objects.new(name,None); bpy.context.collection.objects.link(o)
    o.parent=parent;o.location=at
    return o

def skin(name,at,sz,mat,parent,n=12,k=8,noise=.11,pinch=0):
    v=[];f=[];uv=[]
    for row in range(k+1):
        lat=m.pi*(.004+.992*row/k)
        for i in range(n):
            angle=TAU*i/n
            d=1+noise*(.56*m.sin(3*angle+lat)+.34*m.cos(row*1.7+i*2.33))
            x=m.sin(lat)*m.cos(angle)*sz[0]*d
            y=m.sin(lat)*m.sin(angle)*sz[1]*d
            z=m.cos(lat)*sz[2]+pinch*x
            v.append(tuple(Vector(at)+Vector((x,y,z))))
            uv.append((i/n,row/k))
    for j in range(k):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;f.append((a,a+n,b+n,b))
    f.append(tuple(range(n))); f.append(tuple(k*n+i for i in range(n-1,-1,-1)))
    return mesh(name,v,f,mat,parent,at,uv,True)

def tube(name,points,radius,mat,parent,n=7):
    points=[Vector(p) for p in points]; v=[];f=[];uv=[]
    for i,p in enumerate(points):
        tangent=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        a=tangent.cross(Vector((0,0,1)))
        if a.length<.05:a=tangent.cross(Vector((0,1,0)))
        a.normalize();b=tangent.cross(a).normalized()
        for j in range(n):
            t=TAU*j/n
            v.append(p+(a*m.cos(t)+b*m.sin(t))*radius[i])
            uv.append((j/n,i/(len(points)-1)))
    for i in range(len(points)-1):
        for j in range(n):
            q=i*n+j; w=i*n+(j+1)%n
            f.append((q,w,w+n,q+n))
    f.append(tuple(range(n-1,-1,-1))); f.append(tuple((len(points)-1)*n+i for i in range(n)))
    return mesh(name,v,f,mat,parent,points[0],uv,True)

def panel(name,outline,back,mat,parent):
    n=len(outline)
    v=list(outline)+[tuple(Vector(x)+Vector(back)) for x in outline]
    f=[tuple(range(n-1,-1,-1)),tuple(n+i for i in range(n))]
    f += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    o=mesh(name,v,f,mat,parent,outline[0])
    bev=o.modifiers.new('Stamped bevel','BEVEL');bev.width=.011;bev.segments=2
    o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    return o

def limbs(root,mat,sc=1,h=.24):
    for j in range(8):
        s=-1 if j<4 else 1;i=j%4; y=(i-1.6)*.12*sc
        hip=joint('Leg%02d'%j,(s*.133*sc,y,h),root)
        n=(-.31+i*.19)*sc
        tube('Coxa',[(0,0,0),(s*.133*sc,n*.44,.105*sc),(s*.30*sc,n*.77,.022*sc)], [.035*sc,.028*sc,.018*sc],mat,hip)
        tube('Tarsus',[(s*.275*sc,n*.72,.033*sc),(s*.42*sc,n,-h+.024),(s*.455*sc,n-.028*sc,-h+.013)], [.022*sc,.016*sc,.004*sc],mat,hip)

def raised_plate(name, y, width, end, peak, root, index):
    # Three arched sections make interlocking chitin plates, rather than lines
    # laid on a sphere. One edge is nicked and the tail narrows asymmetrically.
    verts=[];faces=[];uv=[]
    for j in range(4):
        t=j/3
        for i in range(13):
            a=m.pi*i/12
            w=width*(.96+.06*m.sin(t*m.pi))*(1-.09*t)
            x=w*m.cos(a)+.008*m.sin(index*1.93)
            z=end+(peak-end)*m.sin(a)+.014*m.sin(m.pi*t)*m.sin(a)
            if index==2 and i in (2,3) and j==3: z-=.026
            verts.append((x,y+.093*t-.022*m.sin(a),z))
            uv.append((i/12,t))
    for j in range(3):
        for i in range(12):
            q=j*13+i
            faces.append((q,q+13,q+14,q+1))
    plate=mesh(name,verts,faces,'Chitin',root,(0,y,end),uv,True)
    shell=plate.modifiers.new('Shell thickness','SOLIDIFY');shell.thickness=.013
    bevel=plate.modifiers.new('Rounded shell edge','BEVEL');bevel.width=.006;bevel.segments=2
    pts=verts[:13]
    tube(name+' lifted rim',pts,[.009+.004*m.sin(m.pi*i/12) for i in range(13)],'Rust',root,6)

def mite(root):
    limbs(root,'Carbon')
    skin('Seed shaped abdomen',(0,.123,.285),(.229,.285,.184),'Carbon',root,18,10,.16,.12)
    for i in range(5):
        y=.035+i*.072
        pts=[(.173*m.cos(TAU/2*j/12),y+.025*m.sin(TAU/2*j/12),.314+.135*m.sin(TAU/2*j/12)) for j in range(13)]
        tube('Ridge%02d'%i,pts,[.018-.002*i]*len(pts),'Chitin',root)
    for i,(yw,wide,peak) in enumerate([(-.04,.164,.434),(.035,.209,.469),(.107,.226,.486),(.182,.217,.472),(.255,.173,.428)]):
        raised_plate('Interlocked carapace %d'%i,yw,wide,.304,peak,root,i)
    skin('Flattened skull',(0,-.165,.226),(.177,.133,.119),'Chitin',root,16,8,.14)
    tube('Face split',[(-.121,-.24,.268),(-.052,-.288,.265),(.005,-.289,.249),(.085,-.265,.279)],[.016,.010,.010,.012],'Carbon',root)
    for s in (-1,1):
        for i in range(2):
            skin('Amber ocellus',(s*(.047+.056*i),-.257+.021*i,.275+.014*i),(.021,.019,.018),'Ivory',root,8,6)
        p=joint('JawL' if s<0 else 'JawR',(s*.09,-.231,.179),root)
        tube('Hook',[(0,0,0),(s*.044,-.111,-.038),(-s*.026,-.163,-.052),(-s*.064,-.127,-.048)],[.032,.024,.016,.005],'Rust',p)
        tube('Feeler',[(s*.10,-.225,.29),(s*.14,-.337,.365),(s*.20,-.395,.35)],[.015,.009,.002],'Carbon',root)

def fly(root):
    skin('Striped abdomen',(0,.14,.405),(.154,.263,.153),'Abdomen',root,16,9,.16,-.16)
    skin('Olive thorax',(0,-.052,.533),(.178,.174,.146),'Thorax',root,16,10,.15)
    skin('Skewed face',(-.015,-.22,.537),(.154,.126,.118),'Thorax',root,16,9,.24)
    for s in (-1,1):
        skin('Mosaic compound eye',(s*.10,-.259,.573+(s*.024)),(.092,.069,.089),'Compound',root,13,9,.05)
        for i in range(3):
            y=(i-1)*.095
            foot=joint('Leg%02d'%((0 if s<0 else 3)+i),(s*.102,y,.496),root)
            tube('Folded leg',[(0,0,0),(s*.121,.063,-.11),(s*.08,-.021,-.207),(s*.153,-.065,-.191)],[.017,.014,.010,.003],'Vein',foot)
        hinge=joint('WingL' if s<0 else 'WingR',(s*.13,.015,.61),root)
        outline=[(0,0),(.18,-.087),(.42,-.124),(.62,-.064),(.71,.035),(.65,.142),(.46,.238),(.24,.194),(.062,.066)]
        if s>0:
            outline=[(0,0),(.18,-.087),(.38,-.146),(.57,-.091),(.63,.009),(.56,.038),(.59,.121),(.43,.213),(.07,.064)]
        ring=[(s*x,y,.014+.036*m.sin(i*.68)+.03*x) for i,(x,y) in enumerate(outline)]
        points=[(s*.29,.034,.057)]+ring
        mesh('Scalloped membrane',points,[(0,i+1,(i+1)%len(ring)+1) for i in range(len(ring))],'Wing',hinge,
             uv=[(.5,.5)]+[(.5+x*.66,.5+y*1.8) for x,y,z in ring],smooth=True)
        for k in (3,4,5,6,7):
            tube('Raised vein',[(0,0,0),(s*.285,.044,.058),ring[k]],[.018,.010,.003],'Vein',hinge)
        for k in (3,5,7):
            a=Vector(ring[k]); b=Vector(ring[k+1]); middle=(a+b)*.5
            source=Vector((s*.25,.022,.051))
            tube('Secondary vein',[source,source.lerp(middle,.56)+Vector((0,.016,.011)),middle],[.008,.006,.003],'Vein',hinge,5)
        tube('Bent antenna',[(s*.039,-.287,.61),(s*.105,-.392,.681),(s*.17,-.423,.67)],[.012,.011,.005],'Vein',root)
        for k in range(6):
            y=.053+k*.039
            tube('Thorax bristle',[(s*.138,y,.511),(s*.188,y+.019,.57),(s*.198,y+.037,.593)],[.011,.007,.002],'Vein',root,5)
    tube('Proboscis',[(.012,-.248,.48),(-.029,-.365,.402),(-.047,-.389,.336)],[.044,.027,.014],'Abdomen',root)

def dust(root):
    skin('Matted lint core',(0,0,.331),(.341,.275,.298),'Felt',root,21,13,.30,-.26)
    for i in range(17):
        t=i*2.3999; p=(.24*m.cos(t),.19*m.sin(t),.29+.14*m.sin(i*1.73))
        skin('Felt fold%02d'%i,p,(.145,.106,.133),'Lint' if i%4==0 else 'Felt',root,11,8,.29,.45)
    for i in range(43):
        t=i*2.3999; z=.13+rng.random()*.37; x=.27*m.cos(t); y=.22*m.sin(t)
        if y<-.10 and .27<z<.48: continue
        tube('Loose strand%02d'%i,[(x,y,z),(x*1.25,y*1.24,z+.05),(x*1.41,y*1.36,z-.016),(x*1.42+.028,y*1.47,z+.021)],[.014,.012,.008,.002],'Thread' if i%4==0 else 'Lint',root,5)
    for i in range(6):
        t=i*TAU/6; j=joint('Leg%02d'%i,(.20*m.cos(t),.173*m.sin(t),.14),root)
        tube('Knotted thread',[(0,0,.03),(.10*m.cos(t),.1*m.sin(t),-.07),(.14*m.cos(t),.14*m.sin(t),-.10)],[.051,.045,.029],'Thread',j)
    for s in (-1,1):
        k=1 if s==1 else .78
        skin('Pocket under eye', (s*.112,-.212,.368+s*.029),(.092*k,.052,.086*k),'Soot',root,13,8)
        skin('Porcelain eye',(s*.112,-.244,.368+s*.029),(.066*k,.044,.069*k),'Eye',root,14,9)
        skin('Tiny pupil',(s*.102,-.286,.372+s*.029),(.027*k,.011,.038*k),'Soot',root,11,7)
    tube('Loose hem',[(-.095,-.252,.207),(.01,-.276,.185),(.096,-.254,.202)],[.017,.025,.014],'Soot',root)
    # A stitched scrap of curtain peeks out of the dust, with frayed edges.
    patch=[(-.187,.098,.548),(-.116,.165,.586),(-.060,.166,.604),(-.026,.182,.58),
           (.021,.135,.611),(.045,.084,.625),(-.011,.036,.651),(-.13,.027,.600)]
    points=[(-.073,.108,.635)]+patch
    cloth=mesh('Torn curtain scrap',points,[(0,(i+1)%len(patch)+1,i+1) for i in range(len(patch))],'Thread',root)
    hem=cloth.modifiers.new('Folded fibers','SOLIDIFY');hem.thickness=.013
    for i in range(6):
        x=-.139+i*.025
        tube('Exposed seam',[(x,.102,.626),(x+.013,.114,.639),(x+.026,.099,.636)],[.008,.009,.006],'Lint',root,5)

def wind(root):
    chassis=[(-.237,-.26,.16),(-.261,-.263,.29),(-.21,-.276,.48),(-.076,-.294,.579),(.146,-.277,.545),(.257,-.267,.382),(.246,-.26,.15),(.088,-.262,.12),(-.138,-.264,.13)]
    panel('Crimped tin chassis',chassis,(0,.535,0),'Enamel',root)
    panel('Dented nose',[(-.192,-.294,.25),(-.172,-.335,.413),(-.053,-.361,.493),(.151,-.332,.432),(.194,-.294,.25)],(0,.067,0),'Patina',root)
    panel('Crooked cheek',[(-.145,-.366,.318),(-.025,-.386,.397),(.041,-.392,.332),(.003,-.390,.28)],(0,.019,0),'Painted',root)
    for s in (-1,1):
        skin('Glass button',(s*.092,-.356,.422-.016*s),(.055,.027,.061),'Tin',root,13,8)
        skin('Crazed slot',(s*.091,-.379,.423-.016*s),(.021,.012,.031),'Black',root,10,7)
        for y in (-.166,.149):
            wheel=joint(('WheelL' if s<0 else 'WheelR')+('Front' if y<0 else 'Back'),(s*.235,y,.117),root)
            skin('Delaminated rubber',(s*.037,0,0),(.056,.116,.111),'Black',wheel,14,9,.22)
            skin('Exposed axle',(s*.083,0,0),(.02,.068,.071),'Tin',wheel,12,8)
        for i in range(3):
            tube('Tin stamping',[(s*.255,.075+i*.033,.252),(s*.266,.120+i*.027,.316)],[.015,.010],'Patina',root)
    key=joint('Key',(0,.164,.55),root)
    tube('Spring spindle',[(0,0,0),(0,0,.122),(0,.017,.278)],[.033,.030,.023],'Tin',key)
    for s in (-1,1):
        ring=[(s*(.077+.074*m.cos(TAU*i/15)),.021,.239+.061*m.sin(TAU*i/15)) for i in range(16)]
        tube('Cut-out winding bow',ring,[.017]*len(ring),'Tin',key,8)
    tube('Cracked paint seam',[(-.215,-.311,.392),(-.161,-.324,.36),(-.112,-.346,.30),(-.142,-.315,.264)],[.009,.008,.009,.005],'Black',root)
    tube('Axle bumper',[(-.207,-.264,.143),(-.182,-.341,.123),(.174,-.336,.125),(.205,-.265,.145)],[.028,.026,.027,.028],'Tin',root)
    panel('Dented copper service plate',[(.261,-.18,.21),(.268,-.15,.39),(.266,.121,.386),(.264,.165,.31),(.26,.143,.236)],(.013,0,0),'Tin',root)
    for y in (-.123,-.053,.022,.098):
        tube('Black cooling slot',[(.279,y,.265),(.279,y+.012,.334)],[.012,.009],'Black',root,6)
    for yy,zz in ((-.139,.351),(.116,.342),(-.13,.235),(.111,.233)):
        skin('Side rivet',(.281,yy,zz),(.012,.017,.017),'Painted',root,8,6)
    panel('Buckled side skirt',[(-.267,-.186,.151),(-.287,-.127,.254),(-.266,.138,.239),(-.262,.199,.151)],(-.010,0,0),'Patina',root)
    panel('Worn enamel roof stripe',[(-.116,-.148,.574),(-.073,-.16,.592),(.021,-.08,.594),(.053,.169,.586),(.006,.187,.589),(-.042,.016,.594)],(0,0,.005),'Painted',root)
    tube('Roof seam',[(-.166,-.19,.542),(-.108,-.199,.566),(.074,-.197,.56),(.16,-.16,.53)],[.010,.012,.012,.010],'Patina',root,6)
    skin('Exposed spring collar',(0,.159,.55),(.072,.067,.028),'Patina',root,16,7)

def light(name,at,power,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=at
    o.rotation_euler=(Vector((0,0,.30))-o.location).to_track_quat('-Z','Y').to_euler()

for index,(name,build) in enumerate(zip(('Mite','Fly','Dustling','WindUp'),(mite,fly,dust,wind))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    folder=ART/name; folder.mkdir(exist_ok=True)
    materials={n:material(n,col) for n,col in PALETTES[index].items()}
    rig=joint(name,(0,0,0),None)
    build(rig)
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,
        global_scale=1,axis_forward='-Z',axis_up='Y',object_types={'EMPTY','MESH'},bake_anim=False,path_mode='STRIP')
    scene=bpy.context.scene
    if scene.world is None: scene.world=bpy.data.worlds.new('Studio fill')
    scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.27,.25,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.34
    cam=bpy.data.cameras.new('Bestiary'); co=bpy.data.objects.new('Bestiary',cam);bpy.context.collection.objects.link(co)
    co.location=(1.87,-3.02,2.50)
    co.rotation_euler=(Vector((0,0,.32))-co.location).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO';cam.ortho_scale=1.81 if name=='Fly' else 1.49
    scene.camera=co
    light('Warm rim',(-1.3,1.3,2.4),225,(1,.71,.47),1.6)
    light('Soft key',(1.1,-2,2.7),185,(.93,.98,.90),2.5)
    light('Blue bounce',(-2,-.8,1.0),100,(.55,.69,1),2.0)
    scene.render.engine='CYCLES'; scene.cycles.samples=12
    scene.render.resolution_x=360;scene.render.resolution_y=320;scene.render.resolution_percentage=100
    scene.render.film_transparent=True
    scene.render.filepath=str(PORTRAIT/(name+'.png'))
    bpy.ops.render.render(write_still=True)
