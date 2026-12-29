import bpy,math,random,sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);random.seed(671)
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[];F=[];UV=[]
def add(v,faces,tile,tex):
    start=len(V);V.extend(v)
    for f in faces:
        F.append(tuple(start+i for i in f))
        UV.append([((tile%4+.025+.95*tex[i][0])/4,(tile//4+.025+.95*tex[i][1])/2) for i in f])
def ring_point(a,r):
    # Old hexagonal silhouette; corners softly rounded via a 92% hex, 8% circle blend.
    delta=(a+pi/6)%(pi/3)-pi/6
    scale=.92*cos(pi/6)/cos(delta)+.08
    return (r*scale*sin(a+pi/6)*.98738,r*scale*cos(a+pi/6))
def pot(profile,tile,sides=48):
    v=[];uv=[];f=[]
    for j,(r,z) in enumerate(profile):
        for i in range(sides):
            a=2*pi*i/sides; x,y=ring_point(a,r)
            v.append((x,y,z));uv.append((i/sides,j/(len(profile)-1)))
    # seamless wrap UV, per face
    start=len(V);V.extend(v)
    for j in range(len(profile)):
        k=(j+1)%len(profile)
        for i in range(sides):
            l=(i+1)%sides
            F.append(tuple(start+n for n in (j*sides+i,j*sides+l,k*sides+l,k*sides+i)))
            UV.append([((tile%4+.025+.95*u)/4,(tile//4+.025+.95*w)/2) for u,w in [(i/sides,j/(len(profile)-1)),((i+1)/sides,j/(len(profile)-1)),((i+1)/sides,k/(len(profile)-1)),(i/sides,k/(len(profile)-1))]])
# ceramic pot has an open inner wall and heavy rolled lip; its closed cross section
# and separate soil preserve the old pot silhouette and footprint exactly.
pot([(.124,0),(.127,.004),(.1288,.012),(.124,.035),(.118,.22),(.123,.350),(.157,.364),(.1636,.376),(.1636,.392),(.155,.4013),(.131,.4013),(.123,.390),(.121,.367),(.103,.057),(.098,.034),(.030,.034),(.029,.006)],0)
# coordinate correction for pot actual bounds: old hex vertices at +/- .1417,.1636
for i,(x,y,z) in enumerate(V):
    V[i]=(x,y,z)
# soil mound with subdued surface
def disk(radius,z,tile):
    v=[(0,0,z+.007)];tex=[(.5,.5)]
    for i in range(40):
        a=2*pi*i/40;x,y=ring_point(a,radius)
        v.append((x,y,z+.003*sin(5*a)));tex.append((.5+.49*cos(a),.5+.49*sin(a)))
    f=[(0,i+1,(i+1)%40+1) for i in range(40)]
    f.append(tuple(range(40,0,-1)))
    add(v,f,tile,tex)
disk(.120,.367,1)
plant_start=len(V)
def branch(points,radii,tile=2,sides=8):
    pts=[Vector(p) for p in points];v=[];f=[];tex=[]
    for j,p in enumerate(pts):
        tangent=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized()
        axis=Vector((0,0,1))
        if abs(axis.dot(tangent))>.97: axis=Vector((0,1,0))
        side=tangent.cross(axis).normalized();up=side.cross(tangent).normalized()
        for i in range(sides):
            a=2*pi*i/sides
            v.append(tuple(p+radii[j]*(side*cos(a)+up*sin(a))));tex.append((i/sides,j/(len(pts)-1)))
    for j in range(len(pts)-1):
        for i in range(sides):
            k=(i+1)%sides;f.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i))
    f.append(tuple(reversed(range(sides))));f.append(tuple(range((len(pts)-1)*sides,len(pts)*sides)))
    add(v,f,tile,tex)
def leaf(base,direction,length,width,bend,tile):
    a=Vector(base);d=Vector(direction).normalized()
    side=d.cross(Vector((0,0,1))).normalized()
    if side.length<.05:side=Vector((1,0,0))
    n=side.cross(d).normalized()
    # a single closed leaf: elliptical organic outline, raised midrib,
    # convex half-shell and narrow downward-curled margins.
    v=[];tex=[];f=[];rings=9;around=10
    v.append(tuple(a));tex.append((.5,0))
    for j in range(1,rings):
        t=j/rings
        center=a+d*(length*t)+Vector((0,0,bend*t*t))
        w=width*(sin(pi*t)**.77)*(.96+.10*t)
        for k in range(around):
            ang=2*pi*k/around;s=cos(ang)
            p=center+side*(s*w)+n*(.009*(1-s*s)*sin(pi*t)+.0023*sin(ang)*sin(pi*t)-.012*s*s*sin(pi*t))
            v.append(tuple(p));tex.append((.5+.49*s,t))
    tip=len(v);v.append(tuple(a+d*length+Vector((0,0,bend))));tex.append((.5,1))
    for k in range(around):f.append((0,1+k,1+(k+1)%around))
    for j in range(rings-2):
        for k in range(around):
            q=1+j*around+k;r=1+j*around+(k+1)%around
            f.append((q,r,r+around,q+around))
    for k in range(around):f.append((tip,1+(rings-2)*around+(k+1)%around,1+(rings-2)*around+k))
    add(v,f,tile,tex)
# two woody stems, 13 alternating branch nodes, 35 leathery leaves
branch([(0,0,.365),(-.012,.003,.48),(-.024,.012,.63),(.004,.006,.79),(.021,-.013,.92),(.012,-.01,1.015)],[.017,.015,.013,.010,.006,.0025])
branch([(-.006,0,.44),(.027,-.015,.54),(.047,-.019,.65),(.021,.007,.76),(-.02,.024,.91)],[.011,.010,.008,.005,.002])
for idx in range(15):
    z=.50+idx*.035
    az=idx*2.399963+random.uniform(-.3,.3)
    p=Vector((.018*sin(z*13),.010*cos(z*12),z))
    rr=.075 if idx<10 else .045
    q=p+Vector((cos(az)*rr*.68,sin(az)*rr*.68,.024))
    end=p+Vector((cos(az)*rr,sin(az)*rr,.048))
    branch([p,q,end],[.0045,.003,.0017])
    for k in range(4 if idx<11 else 3):
        b=q.lerp(end,min(1,(k+1)/4))
        angle=az+(-.78 if k==0 else .78 if k==1 else -.25 if k==2 else .25)+random.uniform(-.16,.16)
        length=random.uniform(.115,.151) if idx<10 else random.uniform(.078,.110)
        d=Vector((cos(angle),sin(angle),random.uniform(.05,.70)))
        pet=b+d.normalized()*.014
        branch([b,pet],[.0018,.0012],2,6)
        leaf(pet,d,length,random.uniform(.029,.039),random.uniform(-.040,-.017),3+random.randrange(5))
# separate canopy fit so pot retains old measured footprint. Remap canopy XY and upper Z only;
# trunk base follows fixed soil height.
forest=V[plant_start:];mins=[min(p[i] for p in forest) for i in range(3)];maxs=[max(p[i] for p in forest) for i in range(3)]
for i in range(plant_start,len(V)):
    x,y,z=V[i]
    V[i]=(-.175090298+(x-mins[0])*.350180596/(maxs[0]-mins[0]),
          -.199367017+(y-mins[1])*.398734301/(maxs[1]-mins[1]),
          .365+(z-mins[2])*(1.08-.365)/(maxs[2]-mins[2]))
mesh=bpy.data.meshes.new('KenneyFicus_Authored');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredKenneyFicus',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords in zip(mesh.polygons,UV):
    poly.use_smooth=True
    for loop_i,c in zip(poly.loop_indices,coords):layer.data[loop_i].uv=c
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_KenneyFicus');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.65
for name,slot in [('FicusAlbedo','Base Color'),('FicusMetallic','Metallic'),('FicusNormal','Normal')]:
    t=mat.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(out/(name+'.png')))
    if slot!='Base Color':t.image.colorspace_settings.name='Non-Color'
    if slot=='Normal':
        n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.55;mat.node_tree.links.new(t.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
    else:mat.node_tree.links.new(t.outputs['Color'],p.inputs[slot])
    if slot=='Metallic':
        rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(t.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
mesh.materials.append(mat)
mesh.calc_loop_triangles();print('mesh',len(mesh.vertices),len(mesh.loop_triangles),'min area',min(t.area for t in mesh.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE')
# Studio previews, deliberately separate from asset export. No game/Unity claim.
import math
from mathutils import Vector
scene=bpy.context.scene
scene.render.engine='CYCLES'; scene.cycles.device='CPU';scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Preview World");scene.world.color=(.10,.10,.10)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(n,pos,power,color,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,.7))
area('Warm window', (3,-4,5),500,(1,.82,.62),3)
area('Cool fill',(-3,1,4),380,(.58,.80,1),3)
area('Rear edge',(1,4,3),400,(.90,.94,1),2)
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.002))
floor=bpy.context.object;floor.name='Studio floor'
fmat=bpy.data.materials.new('Studio slate');fmat.diffuse_color=(.073,.089,.092,1);floor.data.materials.append(fmat)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam
camdata.type='ORTHO';camdata.ortho_scale=3.0
preview=out.parent.parent/'Previews'
for name,pos,target,scale in [
  ('KenneyFicus_Studio',(3.4,4.4,2.3),(0,0,.54),1.30),
  ('KenneyFicus_Gameplay',(1.1,4.2,.54+math.tan(math.radians(52))*math.hypot(1.1,4.2)),(0,0,.54),1.30)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
