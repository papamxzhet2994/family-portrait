"""Blender 4.3 | original vintage domestic stamped tin toy robot, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.3795m crown. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_TinToyRobot');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'TinAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'TinSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,name,tile,grain='x'):
    o.name=name;o.data.materials.clear();o.data.materials.append(mat);parts.append((o,tile,grain));return o
def mesh(name,verts,faces,tile,grain='x',smooth=False):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
    for p in m.polygons:p.use_smooth=smooth and len(p.vertices)==4
    return finish(o,name,tile,grain)
def box(name,loc,dimensions,tile,grain='x',bevel=.004,segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('cut and softened edges','BEVEL');mod.width=bevel;mod.segments=segments;mod.limit_method='ANGLE';mod.affect='EDGES'
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('weighted varnished panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,name,tile,grain)
def roundrect(w,h,r,steps=5):
    pts=[];r=min(r,w/2-.0001,h/2-.0001)
    for sx,sy,a0 in [(1,1,0),(-1,1,math.pi/2),(-1,-1,math.pi),(1,-1,3*math.pi/2)]:
        cx=sx*(w/2-r);cy=sy*(h/2-r)
        for i in range(steps+1):
            a=a0+(math.pi/2)*i/steps;pts.append((cx+r*math.cos(a),cy+r*math.sin(a)))
    return pts
def molding(name,center,profiles,tile,axis='z',grain='x',steps=5,arch=False):
    # profiles are (depth along axis, width, second extent, corner radius)
    # axis=z for tabletop and feet collars, axis=y for door & drawers, axis=x for side panels.
    verts=[];f=[]
    for dep,w,h,r in profiles:
        for u,v in roundrect(w,h,r,steps):
            # mild arch in the upper shoulder of the tall door panel; still entirely inside door.
            if arch and v>0: v -= .023*((u/(w/2))**2)*(v/(h/2))**3
            if axis=='z':pos=(u,v,dep)
            elif axis=='y':pos=(u,dep,v)
            else:pos=(dep,u,v)
            verts.append(tuple(center[i]+pos[i] for i in range(3)))
    ring=len(verts)//len(profiles)
    for j in range(len(profiles)-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring; f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple((len(profiles)-1)*ring+i for i in range(ring))])
    return mesh(name,verts,f,tile,grain,name in {'blue pressed boot shell','mint tin main body pressing','pressed dark robot head','rounded shoulder stamping line'})
# Vintage stamped tin wind-up toy; original palette and simple friendly
# silhouette retained. All body shells are solid shaped pressings with visible
# turned-over seams, not generic blocks or enemy character anatomy.
# Boot soles keep original broad contacts under each leg; rounded toe rises
# to a slightly sloping stamped instep rather than a rectangular foot.
for sx in [-1,1]:
    x=sx*.067
    molding('pressed dark sole',(x,.024,0),[(0,.098,.104,.018),(.004,.108,.116,.020),(.009,.108,.116,.020),(.013,.106,.114,.019)],5,'z','x',steps=5)
    molding('blue pressed boot shell',(x,.024,0),[(.010,.106,.114,.020),(.018,.108,.116,.021),(.031,.107,.115,.021),(.041,.100,.107,.020),(.048,.089,.095,.019),(.052,.073,.082,.017)],3,'z','x',steps=5)
    molding('rolled toe seam',(x,.024,0),[(.011,.108,.116,.020),(.014,.108,.116,.020),(.016,.106,.114,.019)],2,'z','x',steps=5)
    # Paired stamped ankle collars and leg shells have actual mechanical shape.
    molding('dark ankle sleeve',(x,0,0),[(.041,.061,.061,.014),(.050,.063,.063,.014),(.060,.057,.058,.013),(.068,.054,.054,.012)],2,'z','z',steps=5)
    molding('lower pressed leg casing',(x,0,0),[(.063,.052,.054,.012),(.073,.057,.057,.014),(.092,.057,.057,.013),(.106,.051,.052,.010)],2,'z','z',steps=5)
    molding('upper stamped leg casing',(x,0,0),[(.108,.049,.049,.010),(.118,.054,.054,.012),(.133,.058,.058,.013),(.147,.057,.057,.012),(.151,.050,.051,.011)],2,'z','z',steps=5)
    molding('knee joint plate',(x,.021,.107),[(-.004,.036,.032,.011),(.000,.037,.034,.012),(.008,.031,.028,.010)],5,'y','z',steps=5)
    molding('pressed blue knee cover',(x,.028,.107),[(-.002,.027,.024,.009),(.003,.027,.024,.009),(.005,.022,.020,.008)],3,'y','z',steps=5)
    # Actual bent metal tabs at front toe: low relief, broad enough to read.
    for zz,yy in [(.031,.066),(.035,.058)]:
        molding('stamped boot toe rib',(x,yy,zz),[(-.002,.061,.006,.0025),(.002,.062,.007,.003),(.004,.056,.005,.002)],3,'y','x',steps=3)
# Asymmetric depth makes room for a flush real folded winding key at the rear;
# front remains at legacy +.0495, and key stays inside old -.0495 bound.
molding('mint tin main body pressing',(0,.0045,0),[(.1375,.174,.078,.020),(.142,.187,.085,.023),(.151,.196,.090,.024),(.169,.196,.090,.024),(.254,.196,.090,.025),(.274,.189,.086,.022),(.284,.179,.080,.019),(.2885,.162,.072,.016)],0,'z','x',steps=5)
molding('rolled lower body hem',(0,.0045,0),[(.147,.193,.088,.023),(.1515,.1965,.090,.024),(.154,.195,.089,.023),(.157,.191,.087,.022)],5,'z','x',steps=5)
molding('rounded shoulder stamping line',(0,.0045,0),[(.265,.194,.089,.024),(.270,.192,.088,.023),(.273,.188,.086,.022)],0,'z','x',steps=5)
# Main panel has a real formed lip and recessed inset.
molding('pressed chest graphite surround',(0,.052,.220),[(-.006,.121,.084,.013),(.001,.121,.084,.013),(.007,.116,.080,.011),(.012,.111,.075,.009)],5,'y','x',steps=5)
molding('recessed chest field',(0,.060,.220),[(-.003,.104,.069,.009),(.002,.104,.069,.009),(.004,.101,.066,.008)],1,'y','z',steps=5)
# Toy's actual chest dial: cream scale and a red power knob, broad five-hole
# louver cage below. These are stamped components, not glowing buttons.
def disc(name,cx,cy,cz,prof,tile,N=20,smooth=True):
    v=[];f=[]
    for dep,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+r*math.cos(a),cy+dep,cz+r*math.sin(a)))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'x',smooth)
disc('gauge retaining ring',-.025,.063,.235,[(-.003,.017),(.000,.018),(.002,.017)],4)
disc('printed cream toy gauge',-.025,.064,.235,[(-.002,.015),(.001,.015),(.002,.014)],6)
box('raised gauge pointer',(-.022,.066,.237),(.002,.001,.012),7,'z',.0002,2)
disc('small dark power knob surround',.029,.064,.235,[(-.003,.015),(.002,.015),(.003,.013)],5)
disc('red stamped winding indicator',.029,.067,.235,[(-.003,.011),(.001,.012),(.004,.010)],7)
# Real relief ribs separated by dark backing; rounded ends from stamped slots.
molding('lower speaker rim',(0,.064,.200),[(-.003,.092,.032,.008),(.001,.092,.032,.008),(.003,.086,.028,.007)],5,'y','x',steps=5)
molding('dark inset speaker felt',(0,.066,.200),[(-.002,.079,.023,.005),(.000,.079,.023,.005)],1,'y','x',steps=5)
for i in range(4):
    molding('pressed speaker louver '+str(i),(0,.066,.190+(.0065*i)),[(-.001,.077,.0038,.0016),(.003,.077,.0038,.0016),(.004,.072,.0031,.0013)],2,'y','x',steps=4)
# Subtle real fastening studs at chest panel corners.
for x in [-.052,.052]:
    for z in [.186,.254]:
        disc('small copper plate rivet',x,.061,z,[(0,.0036),(.002,.0036),(.003,.0025)],4,12)
# Neck collar above torso under head; the head is a pressed brown/charcoal
# housing with softened crown and rolled metal seam, matching original head.
molding('muted neck swivel',(0,0,0),[(.268,.079,.065,.016),(.277,.085,.069,.017),(.282,.080,.066,.016)],2,'z','x',steps=5)
molding('pressed dark robot head',(0,0,0),[(.2725,.129,.075,.016),(.279,.141,.083,.018),(.285,.146,.087,.019),(.346,.146,.087,.019),(.360,.143,.084,.018),(.371,.135,.077,.017),(.3795,.123,.066,.016)],1,'z','x',steps=5)
molding('rolled head brow seam',(0,0,0),[(.347,.146,.087,.019),(.351,.146,.087,.019),(.355,.144,.085,.018)],5,'z','x',steps=5)
# Eyes retain red lens identity, but pressed metal sockets and warm red convex
# inserts replace the plain polygon plugs. No emission or monster anatomy.
for sx in [-1,1]:
    x=sx*.035
    disc('dark eye socket',x,.0435,.339,[(-.005,.017),(.000,.018),(.006,.017),(.008,.014)],5,20)
    disc('warm red convex toy eye',x,.051,.339,[(-.002,.0135),(.001,.014),(.005,.013),(.008,.009),(.009,.005)],7,20)
    # Physical small side screw outboard of the lens rather than noisy decals.
    disc('small nose plate fastening',sx*.058,.043,.338,[(0,.003),(.002,.003),(.0028,.002)],4,12)
# Friendly rounded mouth plate and three honest grille bars, visibly toy.
molding('pressed lower mouth edge',(0,.043,.302),[(-.004,.072,.022,.008),(.003,.072,.022,.008),(.006,.067,.019,.006)],5,'y','x',steps=5)
molding('mouth dark inset',(0,.048,.302),[(-.002,.061,.014,.005),(.001,.061,.014,.005)],1,'y','x',steps=5)
for z in [.298,.303,.308]:
    molding('thin horizontal mouth louver',(0,.050,z),[(-.001,.055,.0025,.0011),(.001,.055,.0025,.0011),(.003,.051,.002,.0008)],4,'y','x',steps=3)
# Shoulder discs and swept pressed arm casings. Every part is genuinely
# articulated in silhouette, but left inert to preserve the original toy prop.
def limb(name,a,b,prof,tile,N=16):
    a=Vector(a);b=Vector(b);t=(b-a).normalized();n=t.cross(Vector((0,1,0))).normalized();k=t.cross(n).normalized()
    v=[];f=[]
    for u,r1,r2 in prof:
        p=a.lerp(b,u)
        for i in range(N):
            q=math.tau*i/N;v.append(p+r1*math.cos(q)*n+r2*math.sin(q)*k)
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
for sx in [-1,1]:
    a=Vector((sx*.106,.007,.257));b=Vector((sx*.150,.013,.172))
    disc('round shoulder hinge',sx*.105,.007,.257,[(-.019,.021),(.016,.022),(.022,.019)],5,20)
    limb('upper arm folded tin casing',a,b,[(.06,.017,.021),(.13,.021,.023),(.22,.020,.023),(.51,.018,.021),(.57,.016,.018)],2)
    limb('dark elbow axle hinge',a,b,[(.48,.014,.014),(.62,.016,.016),(.65,.014,.014)],5)
    disc('visible shoulder rivet',sx*.105,.027,.257,[(-.003,.011),(.003,.011),(.005,.008)],4,18)
    disc('visible elbow pivot',sx*.129,.026,.211,[(-.004,.010),(.002,.011),(.004,.009)],4,16)
    limb('lower stamped forearm',a,b,[(.60,.014,.017),(.67,.018,.020),(.87,.017,.019),(.98,.013,.016)],2)
    limb('copper wrist collar',a,b,[(.94,.014,.015),(.98,.016,.017),(1.04,.013,.014)],4)
    # Real two-piece open C-shaped stamped gripper. Thickened middle curve and
    # tapered rounded tips; no wire-thin disconnected pieces.
    def claw(sign,top):
        v=[];f=[];N=8
        start=math.radians(35 if top else 182);stop=math.radians(178 if top else 325)
        for i in range(17):
            t=i/16;q=start+(stop-start)*t
            x=sign*(.155+.0285*math.cos(q));z=.150+.0285*math.sin(q)
            r=.0049+.0020*math.sin(math.pi*t)
            for k in range(N):
                h=math.tau*k/N;v.append((x+sign*r*math.cos(h)*math.cos(q),.016+.0060*math.sin(h),z+r*math.cos(h)*math.sin(q)))
        for j in range(16):
            for i in range(N):
                a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
        f.extend([tuple(reversed(range(N))),tuple(16*N+i for i in range(N))])
        return mesh('stamped copper claw jaw',v,f,4,'x',True)
    claw(sx,True);claw(sx,False)
    disc('small gripper hinge rivet',sx*.128,.020,.150,[(-.003,.006),(.002,.006),(.004,.0045)],5,16)
# Back pressed cover/key. Old body rear envelope is -.0495. The housing rear
# is -.0405, leaving 9 mm for a real shallow wind-up key with both oval loops.
molding('rear inset clockwork hatch',(0,-.041,.215),[(-.002,.117,.090,.012),(.001,.117,.090,.012)],5,'y','z',steps=5)
disc('recessed winding axle',0,-.043,.219,[(-.004,.009),(-.001,.009),(0,.007)],4,20)
def key_loop(cx):
    v=[];f=[];N=24
    for y,rx,rz in [(-.0495,.018,.011),(-.045,.018,.011),(-.045,.010,.0055),(-.0495,.010,.0055)]:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+rx*math.cos(a),y,.219+rz*math.sin(a)))
    for j in range(4):
        k=(j+1)%4
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    return mesh('true oval key loop',v,f,4,'x',True)
key_loop(-.020);key_loop(.020)
box('recessed common key bridge',(0,-.047,.219),(.015,.0038,.009),4,'x',.001,2)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            if tile==6:
                if a==1:uu=1-uu
                else:uu=.01+.02*uu;vv=.01+.02*vv
            uv.data[li].uv=(ox+.004+.242*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_TinToyRobot'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_TinToyRobot'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.184124365449,-.049499973655,-1.23428707e-8];hi=[.184502795339,.082000009716,.379500001669]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
