import bpy,math,json,os
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent;base=Path(os.environ.get('FP_PROJECT_ROOT',str(p.parents[3])));art=base/'Assets/_Game/Art/Environment';crt=art/'VintageCRT';child=art/'Childhood/Textures'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,tex=None,normal=None,col=(.16,.16,.16,1),rough=.6,metal=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=next(x for x in n if x.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=col;b.inputs['Roughness'].default_value=rough;b.inputs['Metallic'].default_value=metal
 if tex:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(tex),check_existing=True);t.image.pack();l.new(t.outputs['Color'],b.inputs['Base Color'])
 if normal:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(normal),check_existing=True);t.image.colorspace_settings.name='Non-Color';t.image.pack();nm=n.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65;l.new(t.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],b.inputs['Normal'])
 return m
oldm=[mat('Old household actual texture',child/'Household.png'),mat('Old television actual texture',child/'Television.png',rough=.38)]
plastic=mat('FamilyCRT_CabinetPlastic',crt/'FamilyCRT_BaseColor.png',crt/'FamilyCRT_Normal.png',rough=.62,metal=.08)
details=mat('FamilyCRT_Details',crt/'FamilyCRT_BaseColor.png',crt/'FamilyCRT_Normal.png',rough=.48,metal=.22)
glass=mat('FamilyCRT_ScreenGlass',crt/'FamilyCRT_GlassTint.png',rough=.24,metal=.0)
# Actual old GPU-ready mesh, not a reconstruction; preserve its original UVs.
def import_mesh(path):
 before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(path));new=[o for o in bpy.data.objects if o not in before];res=[]
 for o in new:
  if o.type!='MESH':continue
  q=o.copy();q.data=o.data.copy();q.name=o.name+' copy';bpy.context.collection.objects.link(q);q.parent=None;mx=o.matrix_world.copy();q.matrix_world.identity();q.data.transform(mx);res.append(q)
 for o in new:bpy.data.objects.remove(o,do_unlink=True)
 return res
old=import_mesh(art/'Stage04/Electronics/PortableTelevision.fbx')
for o in old:
 for i,m in enumerate(oldm):o.data.materials[i]=m
new=import_mesh(crt/'FamilyCRT.fbx')
for o in new:
 for i,m in enumerate(o.data.materials):
  o.data.materials[i]=glass if 'Glass' in m.name else details if 'Details' in m.name else plastic
 for v in o.data.vertices:
  # Match exact old X/depth boundaries and front direction; actual old support root
  # is .966, real sideboard top .9655. Ground the new feet at local z=0.
  v.co.x*=.56/.569;v.co.y=(v.co.y+.2354)*(.447/.4974)-.19;v.co.z*=.425/.4565
# New portable U handle: molded grip with rounded rectangular section, genuine open gap.
def loft(name,points,radii,material,uvbox=(.05,.75,.19,.88),sides=12,rect=True):
 vs=[];faces=[];uvs=[];pts=[Vector(q) for q in points]
 for j,pt in enumerate(pts):
  prev=pts[max(0,j-1)];nxt=pts[min(len(pts)-1,j+1)];t=(nxt-prev).normalized();side=Vector((0,1,0));side=(side-t*side.dot(t)).normalized();up=t.cross(side).normalized();ry,rz=radii[j]
  for i in range(sides):
   a=2*math.pi*i/sides;ca=math.cos(a);sa=math.sin(a);power=.61 if rect else 1
   vs.append(pt+side*(ry*math.copysign(abs(ca)**power,ca))+up*(rz*math.copysign(abs(sa)**power,sa)))
 for j in range(len(pts)-1):
  for i in range(sides):
   k=(i+1)%sides;faces.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i));uvs.append([(i/sides,j/(len(pts)-1)),((i+1)/sides,j/(len(pts)-1)),((i+1)/sides,(j+1)/(len(pts)-1)),(i/sides,(j+1)/(len(pts)-1))])
 faces.append(tuple(reversed(range(sides))));uvs.append([(0,0)]*sides);faces.append(tuple((len(pts)-1)*sides+i for i in range(sides)));uvs.append([(1,1)]*sides)
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(vs,[],faces);mesh.update();ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(material);uv=mesh.uv_layers.new(name='SurfaceUV');u0,v0,u1,v1=uvbox
 for f,arr in zip(mesh.polygons,uvs):
  f.use_smooth=len(f.vertices)==4
  for l,(u,v) in zip(f.loop_indices,arr):uv.data[l].uv=(u0+(u1-u0)*u,v0+(v1-v0)*v)
 return ob
def rounded_box(name,loc,dimensions,material,uvbox=(.05,.75,.19,.88),bevel=.004):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=dimensions;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);b=o.modifiers.new('Molded edges','BEVEL');b.width=bevel;b.segments=3;bpy.ops.object.modifier_apply(modifier=b.name);o.data.materials.append(material)
 uv=o.data.uv_layers.active;u0,v0,u1,v1=uvbox
 for d in uv.data:d.uv=(u0+(u1-u0)*d.uv.x,v0+(v1-v0)*d.uv.y)
 return o
# Slightly recessed pivot mounts on the top shell; no floating ends.
for sign in (-1,1):
 x=sign*.134;new.append(rounded_box('Handle pivot base '+str(sign),(x,-.008,.417),(.059,.080,.023),details,bevel=.008))
pts=[(-.134,-.008,.421),(-.134,-.008,.458),(-.127,-.008,.484),(-.110,-.008,.503),(-.085,-.008,.517),(-.055,-.008,.523),(.055,-.008,.523),(.085,-.008,.517),(.110,-.008,.503),(.127,-.008,.484),(.134,-.008,.458),(.134,-.008,.421)]
rs=[(.025,.013),(.023,.014),(.023,.014),(.024,.015),(.026,.015),(.028,.016),(.028,.016),(.026,.015),(.024,.015),(.023,.014),(.023,.014),(.025,.013)]
new.append(loft('Portable carry grip — actual molded volume',pts,rs,details,sides=12))
# Collapsed/slightly raised telescoping antenna, tucked behind carry grip and inside old envelope.
new.append(rounded_box('Aerial pivot',(-.195,-.103,.419),(.040,.034,.021),details,bevel=.005))
new.append(loft('Telescopic outer aerial',[(-.195,-.103,.429),(-.106,-.112,.465),(.025,-.126,.506)],[(.006,.006),(.0058,.0058),(.0045,.0045)],details,uvbox=(.25,.990,.29,.998),sides=10,rect=False))
new.append(loft('Telescopic inner aerial',[(.025,-.126,.506),(.165,-.139,.538)],[(.0034,.0034),(.0028,.0028)],details,uvbox=(.25,.990,.29,.998),sides=10,rect=False))
new.append(loft('Rounded aerial tip',[(.165,-.139,.538),(.171,-.140,.540)],[(.0035,.0035),(.0025,.0025)],details,uvbox=(.05,.75,.19,.88),sides=10,rect=False))
# Grip rib insert, restrained real tactile molded geometry, not ornamental clutter.
for i in range(7):
 x=-.048+i*.016;new.append(rounded_box('Grip rib '+str(i),(x,-.007,.538),(.009,.046,.006),details,bevel=.002))
# Join all production pieces into one mesh while preserving source UVs/materials.
bpy.ops.object.select_all(action='DESELECT')
for o in new:o.select_set(True)
bpy.context.view_layer.objects.active=new[0];bpy.ops.object.join();model=bpy.context.object;model.name='PortableTelevision';model.data.name='PortableTelevision';new=[model]
model.data.calc_loop_triangles();vv=[model.matrix_world@v.co for v in model.data.vertices];bounds=[[min(v[i] for v in vv),max(v[i] for v in vv)] for i in range(3)]
assert bounds[0][0]>=-.28001 and bounds[0][1]<=.28001 and bounds[1][0]>=-.19001 and bounds[1][1]<=.25701 and bounds[2][0]>=-.0001 and bounds[2][1]<=.5469,bounds
bpy.ops.object.select_all(action='DESELECT');model.select_set(True);bpy.context.view_layer.objects.active=model;bpy.ops.export_scene.fbx(filepath=str(p/'PortableTelevision.fbx'),use_selection=True,object_types={'MESH'},axis_up='Y',axis_forward='-Z',apply_unit_scale=True,bake_anim=False)
(p/'model_audit.json').write_text(json.dumps({'source':'actual approved FamilyCRT and its original textures; original portable comparison imported unchanged','scene':'televisions-single root x=-5.34 y=.966 z=-4.22 yaw162; approved Sideboard tabletop .9655','support_gap_m':.0005,'old_support_gap_m':.0225,'blender_bounds':bounds,'triangles':len(model.data.loop_triangles),'materials':[m.name for m in model.data.materials],'front':'Blender positive Y same as original, native fit Unity -Z'},indent=2))
# Two genuine Blender renders at matching neutral light and pose.
for o in old:o.location.x-=.475
model.location.x+=.475
floor=mat('Review neutral floor',col=(.16,.14,.12,1),rough=.88);bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0006));bpy.context.object.data.materials.append(floor)
scene=bpy.context.scene;scene.world.color=(.32,.32,.32)
def area(n,pos,power,sz,col):
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=n;o.data.energy=power;o.data.shape='DISK';o.data.size=sz;o.data.color=col;o.rotation_euler=(Vector((0,0,.24))-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(0,2.4,2.6),165,2.1,(1,.86,.72));area('Fill',(-2.2,1.4,1.3),80,2,(.76,.86,1));area('Rim',(1,-2,2.0),110,1.8,(.8,.85,1))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';scene.render.engine='CYCLES';scene.cycles.samples=18;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1100;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
def view(n,az,el):
 a=math.radians(az);e=math.radians(el);target=Vector((0,0,.25));cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*3.2;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=1.95;scene.render.filepath=str(p/(n+'.png'));bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'PortableTelevision.blend'));view('PortableCRT_Original_New_ThreeQuarter',72,23);view('PortableCRT_Original_New_Game52',76,52)
print('PORTABLE CRT',bounds,len(model.data.loop_triangles))