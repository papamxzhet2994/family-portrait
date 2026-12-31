import bpy, math, random, os, sys
from mathutils import Vector
from math import radians
out=sys.argv[sys.argv.index('--')+1]
random.seed(72)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,c1,c2,rough=.8,metal=0,scale=7,grain=(1,1,1),bump=.12):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c1,1);m.use_nodes=True
 n=m.node_tree.nodes;l=m.node_tree.links;p=next(x for x in n if x.type=='BSDF_PRINCIPLED');p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 t=n.new('ShaderNodeTexCoord');v=n.new('ShaderNodeVectorMath');v.operation='MULTIPLY';v.inputs[1].default_value=grain;l.new(t.outputs['Generated'],v.inputs[0]);f=n.new('ShaderNodeTexNoise');f.inputs['Scale'].default_value=scale;f.inputs['Detail'].default_value=3;l.new(v.outputs[0],f.inputs['Vector']);r=n.new('ShaderNodeValToRGB');r.color_ramp.elements[0].position=.16;r.color_ramp.elements[0].color=(*c1,1);r.color_ramp.elements[1].position=.83;r.color_ramp.elements[1].color=(*c2,1);l.new(f.outputs['Fac'],r.inputs[0]);l.new(r.outputs['Color'],p.inputs['Base Color'])
 b=n.new('ShaderNodeBump');b.inputs['Strength'].default_value=bump;b.inputs['Distance'].default_value=.009;l.new(f.outputs['Fac'],b.inputs['Height']);l.new(b.outputs['Normal'],p.inputs['Normal']);return m
wood=mat('Weathered dark walnut',(.022,.012,.008),(.11,.055,.025),grain=(12,.45,1.3));edge=mat('Rubbed oak edge',(.048,.025,.013),(.22,.112,.049),grain=(16,.45,1));back=mat('Old blue-gray paint',(.055,.078,.081),(.19,.27,.25),grain=(2,2,2));paper=mat('Stained cream paper',(.19,.132,.075),(.58,.46,.28),scale=11);card=mat('Crushed kraft card',(.10,.062,.032),(.35,.22,.11),scale=8);cloth=mat('Faded teal parcel cloth',(.045,.088,.085),(.19,.31,.277),scale=45);brass=mat('Oxidized brass',(.12,.078,.032),(.48,.33,.13),.44,.72,18);ink=mat('Faded ink',(.039,.032,.019),(.12,.09,.055),.95);red=mat('Old sealing wax',(.18,.038,.025),(.37,.105,.065),.6)
def box(n,p,sz,m,b=.003,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=sz;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.z=rot;o.data.materials.append(m)
 if b:
  be=o.modifiers.new('Worn edges','BEVEL');be.width=b;be.segments=2
  no=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
 return o
def rod(n,p,r,depth,m,axis='z'):
 bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=depth,location=p);o=bpy.context.object;o.name=n;o.data.materials.append(m)
 if axis=='y':o.rotation_euler.x=math.pi/2
 return o
def text(n,word,p,size,m,face='front',angle=0):
 cu=bpy.data.curves.new(n,'FONT');cu.body=word;cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER';cu.extrude=.00015
 o=bpy.data.objects.new(n,cu);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(math.pi/2,0,angle) if face=='front' else (0,0,angle);o.data.materials.append(m);return o
def parcel(n,x,y,z,w,d,h,m,ang=0):
 o=box(n,(x,y,z+h/2),(w,d,h),m,.012,ang)
 def local(a,b,c):
  return (x+math.cos(ang)*a-math.sin(ang)*b,y+math.sin(ang)*a+math.cos(ang)*b,z+c)
 for k in [-.23,.23]:
  box(n+' twine',local(w*k,0,h+.002),(0.009,d+.004,.007),edge,.001,ang)
  box(n+' twine front',local(w*k,-d/2-.002,h/2),(.009,.007,h+.005),edge,.001,ang)
 box(n+' address label',local(0,-.015,h+.007),(w*.44,d*.31,.003),paper,.001,ang)
 for j in range(3):box(n+' faded writing',local(0,-.035+j*.019,h+.009),(w*.26-j*.012,.003,.001),ink,0,ang)
 return o
# Existing station is about 1.24 x .92 m placement footprint, 1.34 m high.
for x in [-.44,.44]:
 for y in [.10,.33]:box('Rounded support foot',(x,y,.17),(.075,.072,.34),wood,.011)
box('Lower stretcher',(0,.30,.21),(.90,.06,.080),edge,.007)
box('Cabinet back',(0,.337,.84),(.97,.057,.96),back,.008)
for x in [-.482,.482]:box('Carcass upright',(x,.205,.835),(.060,.278,.96),wood,.013)
for z in [.385,.686,.986,1.28]:
 box('Recessed shelf',(0,.20,z),(1.016,.30,.045),wood,.009)
 box('Rounded worn shelf lip',(0,.048,z+.004),(1.01,.028,.040),edge,.004)
for x in [-.165,.165]:
 box('Dividers',(x,.211,.827),(.032,.246,.86),wood,.004)
box('Top moulding',(0,.198,1.324),(1.073,.328,.067),edge,.012)
box('Crown recessed stripe',(0,.030,1.321),(.89,.018,.022),wood,.003)
for i,(x,z) in enumerate([(x,z) for z in [.39,.69,.99] for x in [-.326,0,.326]]):
 # occupied and empty compartments, different depth, imperfect geometry
 if i not in [2,6]:
  w=random.uniform(.19,.25);h=random.uniform(.105,.18);d=random.uniform(.13,.21)
  parcel('Stored parcel %02d'%i,x,.209,z+.025,w,d,h,[cloth,card,paper][i%3],random.uniform(-.10,.10))
 # folio enamel tags on shelf lip
 box('Brass label holder',(x,.028,z+.008),(.111,.008,.041),brass,.003)
 box('Yellowed number slip',(x,.022,z+.008),(.088,.003,.027),paper,.001)
 text('Shelf number',str([13,15,12,16,19,17,21,24,22][i]),(x,.019,z+.008),.022,ink)
for x in [-.48,.48]:
 for z in [.445,1.23]:rod('Brass fastening',(x,.058,z),.008,.01,brass,'y')
parcel('Large misplaced parcel',-.29,-.19,0,.43,.42,.245,cloth,-.055)
parcel('Crushed carton',.235,-.18,0,.345,.35,.192,card,.10)
# Crossed twine with knot and folded seam on main packages.
for x,y,w,d,h,angle in [(-.29,-.19,.43,.42,.245,-.055),(.235,-.18,.345,.35,.192,.10)]:
 def lp(a,b,c):return(x+a*math.cos(angle)-b*math.sin(angle),y+a*math.sin(angle)+b*math.cos(angle),c)
 box('Cross twine',lp(0,-.045,h+.008),(w+.008,.010,.008),edge,.001,angle)
 box('Folded seam',lp(0,.068,h+.003),(w*.95,.014,.004),card,.001,angle)
 rod('Twisted twine knot',lp(w*.23,-.045,h+.014),.012,.013,edge)
# Weathered top: narrow seams between three old boards and exposed nailheads.
for x in [-.171,.177]:
 box('Deep top plank seam',(x,.197,1.358),(.005,.306,.0015),ink,.0005)
for x in [-.43,.43]:
 for y in [.08,.32]:rod('Recessed top fastening',(x,y,1.359),.008,.003,brass)
# Blue-green peeling paint fragment on the back of empty cells.
box('Abandoned folded letter',(-.327,.171,1.024),(.20,.15,.029),paper,.003,-.17)
box('Envelope triangular flap',(-.327,.171,1.041),(.142,.017,.003),card,.001,-.17)
box('Crumpled receipt in empty cell',(.326,.176,.43),(.16,.12,.012),paper,.002,.25)
# handwritten shipping labels on cartons
station=[o for o in bpy.context.scene.objects if o.type in {'MESH','FONT'}]
def label_sheet(n,x,y,z,ang,k):
 # Rectangular archival slips with torn perforations, asymmetric creases and raised corners.
 w=[.22,.19,.243,.215,.194,.23,.184][k];d=[.151,.139,.174,.148,.156,.159,.133][k]
 rng=random.Random(921+k)
 outline=[(-.5,-.5),(-.28,-.5),(-.05,-.5),(.17,-.5),(.34,-.5),(.5,-.5),(.5,-.23),(.5,0),(.5,.23),(.5,.5),(.27,.5),(.05,.5),(-.19,.5),(-.39,.5),(-.5,.5),(-.5,.24),(-.5,.02),(-.5,-.25)]
 verts=[]
 for i,(a,b) in enumerate(outline):
  ax=a+(rng.uniform(-.027,.023) if abs(a)==.5 else 0);by=b+(rng.uniform(-.035,.029) if abs(b)==.5 else 0)
  lift=.0007 + .021*max(0.,ax+.13)*max(0.,by+.27) + .008*abs(ax)*abs(by)
  if i in (0,1,13,14):lift+=.006+(k%3)*.002
  verts.append((ax*w,by*d,lift))
 verts.extend([(0,0,.001),(w*.23,0,.003),(-w*.24,0,.001)])
 faces=[(i,(i+1)%18,18) for i in range(18)]
 me=bpy.data.meshes.new(n);me.from_pydata(verts,[],faces);me.update()
 ob=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(ob);ob.location=(x,y,z);ob.rotation_euler.z=ang
 uv=me.uv_layers.new(name='UVMap')
 for loop in me.loops:
  v=me.vertices[loop.vertex_index].co;uv.data[loop.index].uv=(v.x/w+.5,v.y/d+.5)
 m=bpy.data.materials.new('ClaimForm_%02d'%k);m.use_nodes=True;m.diffuse_color=(.55,.4,.235,1)
 nodes=m.node_tree.nodes;links=m.node_tree.links;pr=next(a for a in nodes if a.type=='BSDF_PRINCIPLED');pr.inputs['Roughness'].default_value=.92
 tex=nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(os.path.join(out,'claim-v2-%d.png'%k));tex.image.pack();links.new(tex.outputs['Color'],pr.inputs['Base Color'])
 noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=125;noise.inputs['Detail'].default_value=2
 bump=nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.13;bump.inputs['Distance'].default_value=.0015;links.new(noise.outputs['Fac'],bump.inputs['Height']);links.new(bump.outputs['Normal'],pr.inputs['Normal'])
 ob.data.materials.append(m);solid=ob.modifiers.new('Paper thickness','SOLIDIFY');solid.thickness=.0011
# A few scattered receipts and two small overlaps: all sit against the floor.
for k,(x,y,z,a) in enumerate([(-.38,-.046,.0004,-.23),(-.225,.074,.0018,.19),(-.10,-.103,.0005,-.32),(.03,.065,.0004,.29),(.173,-.084,.0016,-.19),(.316,.06,.0005,.24),(.398,-.091,.0025,-.11)]):
 label_sheet('Claim slip %02d'%k,x,y,z,a,k)

slips=[o for o in bpy.context.scene.objects if o not in station]
# Save actual model source, no preview floor/light in export.
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'LostAndFound_ReviewV2.blend'))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.resolution_x=860;scene.render.resolution_y=730;scene.render.resolution_percentage=100
scene.world.color=(.10,.10,.10)
floor=mat('Neutral preview ground',(.08,.075,.07),(.16,.15,.13),.97,scale=3,bump=.02)
plane=box('Preview ground',(0,0,-.025),(200,200,.035),floor,0)
def light(n,pos,color,power,size):
 d=bpy.data.lights.new(n,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location+Vector((0,0,.55))).to_track_quat('-Z','Y').to_euler()
light('Warm key',(-2,-3,4), (1,.79,.57),260,2.4);light('Cool fill',(2,-.4,2.5),(.56,.73,1),170,2.1);light('Rim',(0,2,3),(1,.84,.68),180,1.8)
d=bpy.data.cameras.new('Preview camera');d.type='ORTHO';c=bpy.data.objects.new('Preview camera',d);scene.collection.objects.link(c);scene.camera=c
def shot(name,target,offset,scale):
 c.location=Vector(target)+Vector(offset);c.rotation_euler=(Vector(target)-c.location).to_track_quat('-Z','Y').to_euler();d.ortho_scale=scale;scene.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
for o in slips:o.hide_render=True
if not os.environ.get('FP_SLIPS_ONLY'):
 shot('Parcels-game-angle',(0,.09,.66),(0,-2.2,2.816),2.02)
 shot('Parcels-detail',(0,.08,.67),(1.15,-2.5,1.25),2.12)
for o in station:o.hide_render=True
for o in slips:o.hide_render=False
shot('Claim-slips-v2',(0,0,.04),(0,-1.2,1.54),1.15)
shot('Claim-slips-v2-detail',(-.10,-.008,.022),(.08,-.9,1.6),.61)
print('PREVIEW_COMPLETE',flush=True)
