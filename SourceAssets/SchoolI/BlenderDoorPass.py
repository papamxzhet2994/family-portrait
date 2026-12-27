"""Build School I door/frames/infill in the original modules' local coordinate system.

blender -b --python SourceAssets/SchoolI/BlenderDoorPass.py -- /tmp/school-door-preview
Only new SchoolI Resources/SchoolI/Doors/ assets are written; never edit shared modules.
"""
import bpy, json, math, pathlib, re, sys, hashlib
from mathutils import Vector
ROOT=pathlib.Path(__file__).resolve().parents[2]
SCHOOL=ROOT/'Assets/_Game/Floors/SchoolI'
ORIGINAL=ROOT/'Assets/_Game/Art/Environment/Childhood/Models'
DEST=SCHOOL/'Resources/SchoolI/Doors'; DEST.mkdir(exist_ok=True)
PRE=pathlib.Path(sys.argv[sys.argv.index('--')+1]); PRE.mkdir(parents=True,exist_ok=True)
# Exact original FBX object-local vertex envelopes measured in Blender. Same FBX axes/units.
BOUNDS={
 'SchoolDoorLeaf':((-1.582,-.0415,.015),(.018,.175,2.521)),
 'SchoolDoorLeafCut':((-1.583,-.0425,.015),(-.005,.086,.467)),
 'SchoolDoorFrame':((-.94,-.165,-.001),(.94,.22,2.626)),
 'SchoolDoorFrameCut':((-.922,-.18,0),(.922,.18,.484)),
 'SchoolWallInfillPlinth':((-1,-.12,0),(1,.12,.431)),
 'SchoolWallInfillUpper':((-1,-.1185,.43),(1,.146,3.011)),
}
SOURCES=dict(zip(BOUNDS,['Door','DoorCut','DoorFrame','DoorFrameCut','WallPlinth','WallStraight']))
materials={};objects=[];models={}
def mat(name):
 if name in materials:return materials[name]
 source=(SCHOOL/'Materials'/f'{name}.mat').read_text();rgb=tuple(float(i) for i in re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+),',source).groups())
 m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True;nt=m.node_tree;pbs=nt.nodes.get('Principled BSDF');pbs.inputs['Base Color'].default_value=(*rgb,1);pbs.inputs['Roughness'].default_value=.77
 tex=SCHOOL/'Materials'/f'{name}.png'
 if tex.exists():
  img=nt.nodes.new('ShaderNodeTexImage');img.image=bpy.data.images.load(str(tex));img.image.pack();nt.links.new(img.outputs['Color'],pbs.inputs['Base Color'])
 materials[name]=m;return m

def box(name,x,y,z,w,d,h,material,bevel=.004):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.name=name;o.dimensions=(w,d,h);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  m=o.modifiers.new('Worn folded edge','BEVEL');m.width=min(bevel,min(w,d,h)*.26);m.segments=2;bpy.ops.object.modifier_apply(modifier=m.name)
 o.data.materials.append(mat(material));objects.append(o);return o

def cyl(name,loc,r,h,material,axis=(0,0,1),verts=12):
 bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=h,location=loc);o=bpy.context.object;o.name=name;o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler();bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 o.data.materials.append(mat(material));objects.append(o);return o

def beam(name,a,b,r,material):
 a,b=Vector(a),Vector(b);return cyl(name,(a+b)*.5,r,(b-a).length,material,b-a)

def leaf(cut=False):
 if cut:
  box('Plywood cutaway slab',-.79,0,.24,1.58,.075,.452,'varnish',.009)
  for side in (-1,1):
   box('Dented school kick plate',-.79,side*.039,.19,1.47,.014,.31,'blue',.005)
   box('Rubbed kick edge',-.79,side*.048,.34,1.44,.010,.022,'metal',.002)
   for x in (-1.48,-.10):cyl('Rivet',(x,side*.049,.09),.008,.007,'chrome',(0,1,0),8)
  for x in (-1.55,-.03):box('Metal leaf edge',x,0,.24,.046,.078,.452,'metal')
  return
 # Real rectangular glazing aperture rather than a painted rectangle over the door.
 lo,hi=-1.582,.018;bottom,top=.015,2.521;ap_l,ap_r=-1.060,-.522;ap_b,ap_t=1.48,2.115
 for label,x0,x1,z0,z1 in [('Hinge-side plywood',lo,ap_l,bottom,top),('Latch-side plywood',ap_r,hi,bottom,top),('Lower plywood',ap_l,ap_r,bottom,ap_b),('Upper plywood',ap_l,ap_r,ap_t,top)]:
  box(label,(x0+x1)/2,0,(z0+z1)/2,x1-x0,.077,z1-z0,'varnish',.006)
 # Weathered enamel wrap and glazing retainers on both faces.
 for x in (lo+.014,hi-.014):box('Steel edge fold',x,0,1.27,.028,.083,2.50,'blue',.003)
 for side in (-1,1):
  # The old leaf is asymmetric: front hardware protrudes into the room,
  # while the rear face stays within the physical slab's depth.
  face=.043 if side>0 else -.0315
  for x in (ap_l-.003,ap_r+.003):box('Folded window upright',x,face,(ap_b+ap_t)/2,.035,.017,ap_t-ap_b+.04,'blue',.004)
  for z in (ap_b-.002,ap_t+.002):box('Folded glazing rail',(ap_l+ap_r)/2,face,z,ap_r-ap_l+.04,.017,.035,'blue',.004)
  face=.044 if side>0 else -.032
  box('Scuffed kick protection',-.783,face,.21,1.46,.013,.32,'blue',.006)
  box('Worn kicked upper edge',-.783,.052 if side>0 else -.035,.365,1.44,.009,.021,'metal',.002)
  for x in (-1.48,-.1):cyl('Kick plate rivet',(x,.053 if side>0 else -.037,.09),.008,.008,'chrome',(0,1,0),8)
  box('Inset blank enamel classroom plate',-.79,.044 if side>0 else -.0315,2.302,.35,.017,.125,'enamel',.007)
  box('Latch backing',-1.355,.044 if side>0 else -.0315,1.078,.10,.018,.23,'metal',.006)
  if side>0:
   cyl('Cylinder escutcheon',(-1.355,.057,1.02),.023,.014,'chrome',(0,1,0),12)
   for z in (1.055,1.158):beam('Bent steel handle post',(-1.355,.058,z),(-1.355,.155,z),.015,'metal')
   beam('Worn rounded pull grip',(-1.355,.155,1.055),(-1.355,.155,1.158),.020,'chrome')
 box('Recessed frosted grey-green glazing',(ap_l+ap_r)/2,0,(ap_b+ap_t)/2,ap_r-ap_l,.021,ap_t-ap_b,'glassGreen',.004)
 # Embedded safety-wire appearance, subdued and separated from the slab.
 for x in range(1,6):box('Wire glass vertical',ap_l+x*(ap_r-ap_l)/6,.012,(ap_b+ap_t)/2,.004,.004,ap_t-ap_b-.025,'metal',0)
 for z in range(1,7):box('Wire glass horizontal',(ap_l+ap_r)/2,.012,ap_b+z*(ap_t-ap_b)/7,ap_r-ap_l-.018,.004,.004,'metal',0)
 for z in (.35,1.28,2.18):cyl('Rolled hinge knuckle',(-.012,0,z),.014,.115,'metal')

def frame(cut=False):
 height=.484 if cut else 2.626;outer=.922 if cut else .94;inner=.81 if cut else .806;depth=.36 if cut else .385
 for sign in (-1,1):
  x=sign*(inner+outer)/2;w=outer-inner
  box('Painted institutional steel jamb',x,0,height/2,w,depth*.84,height,'blue',.005)
  for y in (-depth*.44,depth*.44):box('Folded steel architrave',x,y,height/2,w+.014,.021,height,'mint',.003)
  box('Recessed rubber stop',sign*(inner+.02),0,height/2,.016,.047,height,'ink',.002)
  for z in ([.12,.34] if cut else [.17,.93,1.77,2.43]):cyl('Dark jamb fastener',(x,depth*.47,z),.007,.008,'metal',(0,1,0),8)
 if not cut:
  box('Steel header',0,0,height-.055,outer*2,depth*.84,.11,'blue',.005)
  for y in (-depth*.44,depth*.44):box('Folded head casing',0,y,height-.055,outer*2,.021,.11,'mint',.003)
  box('Rubber stop across head',0,0,height-.112,inner*2,.047,.016,'ink',.002)

def infill(upper=False):
 if upper:
  box('Continuous plaster panel',0,.008,1.721,2,.2645,2.581,'wash',0)
 else:
  box('Continuous plaster wall base',0,0,.2155,2,.24,.431,'wash',0)
  for side in (-1,1):
   box('Institutional painted skirting',0,side*.116,.065,2,.012,.13,'mint',.002)
   box('Worn metallic base cap',0,side*.12,.135,2,.008,.015,'metal',.001)


def finish(name,build):
 objects.clear();build();bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 oldlo=Vector(tuple(min(v.co[i] for v in o.data.vertices) for i in range(3)));oldhi=Vector(tuple(max(v.co[i] for v in o.data.vertices) for i in range(3)))
 lo,hi=map(Vector,BOUNDS[name]);scale=Vector(tuple((hi[i]-lo[i])/(oldhi[i]-oldlo[i]) for i in range(3)))
 for v in o.data.vertices:v.co=Vector(tuple(lo[i]+(v.co[i]-oldlo[i])*scale[i] for i in range(3)))
 o.data.update();uv=o.data.uv_layers.active or o.data.uv_layers.new(name='UVMap')
 for poly in o.data.polygons:
  axis=max(range(3),key=lambda a:abs(poly.normal[a]));axes=[i for i in range(3) if i!=axis]
  for li in poly.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(v[axes[0]],v[axes[1]])
 # Exact vertex envelope, normals and material slots retained by the same FBX import convention.
 actual=[tuple(min(v.co[i] for v in o.data.vertices) for i in range(3)),tuple(max(v.co[i] for v in o.data.vertices) for i in range(3))]
 assert max(abs(a-b) for A,B in zip(actual,BOUNDS[name]) for a,b in zip(A,B))<2e-6,name
 mats=[m.name for m in o.data.materials];path=DEST/(name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',use_space_transform=True,bake_space_transform=False,mesh_smooth_type='FACE',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,path_mode='AUTO',embed_textures=False)
 template=(ORIGINAL/(SOURCES[name]+'.fbx.meta')).read_text();g=hashlib.md5(('FamilyPortrait.SchoolI:Doors/'+path.name).encode()).hexdigest()
 template=re.sub(r'^guid: \w+','guid: '+g,template,flags=re.M)
 entries=[]
 for mn in mats:
  mg=re.search(r'^guid: (\w+)',(SCHOOL/'Materials'/f'{mn}.mat.meta').read_text(),re.M)[1]
  entries.append(f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {mn}\n    second: {{fileID: 2100000, guid: {mg}, type: 2}}\n')
 template=re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n'+''.join(entries),template,flags=re.S)
 path.with_suffix('.fbx.meta').write_text('\n'.join(line.rstrip() for line in template.splitlines())+'\n')
 models[name]=o
 print('BUILT',name,len(o.data.vertices),len(o.data.polygons),mats,actual)

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for name,build in [('SchoolDoorLeaf',lambda:leaf()),('SchoolDoorLeafCut',lambda:leaf(True)),('SchoolDoorFrame',lambda:frame()),('SchoolDoorFrameCut',lambda:frame(True)),('SchoolWallInfillPlinth',lambda:infill()),('SchoolWallInfillUpper',lambda:infill(True))]:finish(name,build)
folder_meta=DEST.with_suffix('.meta');folder_meta.write_text('fileFormatVersion: 2\nguid: '+hashlib.md5(b'FamilyPortrait.SchoolI:Doors').hexdigest()+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
# Preview the same geometry in a small standalone scene; Blender source stays editable.
for name,o in models.items():o.location=(0,0,0)
models['SchoolDoorLeaf'].location=(-.78,0,0);models['SchoolDoorFrame'].location=(-1.56,0,0)
models['SchoolDoorLeafCut'].location=(1.74,0,0);models['SchoolDoorFrameCut'].location=(.96,0,0)
models['SchoolWallInfillPlinth'].location=(3.35,0,0);models['SchoolWallInfillUpper'].location=(3.35,0,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(pathlib.Path(__file__).with_name('BlenderDoorPass.blend')))
# Render front gameplay-like 3/4 view with no environment claim.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015));floor=bpy.context.object;floor.data.materials.append(mat('lino'))
scene=bpy.context.scene
scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=1280;scene.render.resolution_y=820;scene.render.resolution_percentage=100;scene.eevee.taa_render_samples=24
scene.world.color=(.19,.19,.19);scene.view_settings.view_transform='AgX'
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size,col in [((0,5,7),1100,5,(.88,.94,1)),((-4,2,4),850,4,(1,.82,.59)),((5,-3,3),900,5,(.72,.87,1))]:
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=col;aim(o,(0,0,1))
bpy.ops.object.camera_add(location=(4.8,9.4,6.1));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=8.5;aim(cam,(.55,0,1.05));scene.camera=cam
scene.render.filepath=str(PRE/'school-door-overview.jpg');scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=94;bpy.ops.render.render(write_still=True)
