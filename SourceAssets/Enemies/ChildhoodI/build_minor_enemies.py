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
    dict(Carbon=(53,43,46), Chitin=(96,57,51), Ivory=(180,146,101), Rust=(144,63,45)),
    dict(Thorax=(79,102,83), Abdomen=(69,66,79), Wing=(153,175,155), Vein=(66,104,101), Compound=(161,81,75)),
    dict(Felt=(141,136,127), Lint=(182,162,140), Thread=(111,91,92), Eye=(231,216,157), Soot=(45,37,48)),
    dict(Enamel=(125,157,146), Patina=(74,83,74), Tin=(149,129,87), Painted=(186,109,66), Black=(50,42,37))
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
    tex=bpy.data.images.new(name,128,128,alpha=False)
    pix=[]
    rr=r.Random(sum(ord(c) for c in name)*313)
    for y in range(128):
        for x in range(128):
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
                if chip < .022 or (x*23 + y*3)%113 < 2: n*=.66
                n*=.985+.11*m.cos(x*.05-y*.133)
            else:
                n*=.97+.09*m.cos(x*.44+y*.12)
                if chip < .014: n*=1.37
            pix.extend([max(0,min(1,k*n/255)) for k in col]+[1])
    tex.pixels=pix
    tex.filepath_raw=str(folder/(name+'.png'))
    tex.file_format='PNG'
    tex.save()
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

def mite(root):
    limbs(root,'Carbon')
    skin('Seed shaped abdomen',(0,.123,.285),(.229,.285,.184),'Carbon',root,18,10,.16,.12)
    for i in range(5):
        y=.035+i*.072
        pts=[(.173*m.cos(TAU/2*j/12),y+.025*m.sin(TAU/2*j/12),.314+.135*m.sin(TAU/2*j/12)) for j in range(13)]
        tube('Ridge%02d'%i,pts,[.018-.002*i]*len(pts),'Chitin',root)
    skin('Flattened skull',(0,-.165,.226),(.177,.133,.119),'Chitin',root,16,8,.14)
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
        ring=[(s*x,y,.016+m.sin(i)*.013) for i,(x,y) in enumerate([(0,0),(.18,-.087),(.42,-.124),(.62,-.064),(.71,.035),(.65,.142),(.46,.238),(.24,.194),(.062,.066)])]
        points=[(s*.29,.034,.057)]+ring
        mesh('Scalloped membrane',points,[(0,i+1,(i+1)%len(ring)+1) for i in range(len(ring))],'Wing',hinge,
             uv=[(.5,.5)]+[(.5+x*.66,.5+y*1.8) for x,y,z in ring],smooth=True)
        for k in (3,4,5,6,7):
            tube('Raised vein',[(0,0,0),(s*.285,.044,.058),ring[k]],[.018,.010,.003],'Vein',hinge)
        tube('Bent antenna',[(s*.039,-.287,.61),(s*.105,-.392,.681),(s*.17,-.423,.67)],[.012,.011,.005],'Vein',root)
    tube('Proboscis',[(.012,-.248,.48),(-.029,-.365,.402),(-.047,-.389,.336)],[.044,.027,.014],'Abdomen',root)

def dust(root):
    skin('Matted lint core',(0,0,.331),(.341,.275,.298),'Felt',root,21,13,.30,-.26)
    for i in range(13):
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
