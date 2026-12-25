"""Build exact legacy board footprint and three original pawn centers in Blender."""
import bpy,bmesh,math,sys
from pathlib import Path
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/BoardGame'
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_BoardGame');m.use_nodes=True;m.diffuse_color=(.4,.22,.11,1);bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.60;tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'BoardVeneer.png'));m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
parts=[]
# Atlas spaces: left 1024^2 board top; opposite quadrants frame grain, darker substrate, ivory, ebony.
def atlas(t,u,v):
 if t==0:return (.001+.498*u,.002+.996*v)
 x=.5+.25*((t-1)%2);y=.5 if t<3 else 0
 return (x+.007+.236*u,y+.014+.472*v)
def mesh(name,verts,faces,tiles,style='box',N=0,prof=None):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(m)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Veneer atlas');lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 if prof:
  arc=[0.]
  for i in range(1,len(prof)):arc.append(arc[-1]+math.hypot(prof[i][0]-prof[i-1][0],prof[i][1]-prof[i-1][1]))
 for p in d.polygons:
  p.use_smooth=len(p.vertices)==4 and style!='panel'
  t=tiles[p.index]if isinstance(tiles,list)else tiles
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  js=[d.loops[k].vertex_index%N for k in p.loop_indices]if N else [];seam=N and max(js)-min(js)>N/2
  for li in p.loop_indices:
   idx=d.loops[li].vertex_index;c=d.vertices[idx].co
   if style=='pawn' and len(p.vertices)==4:
    j=idx%N;u=(N if j==0 and seam else j)/N;v=arc[idx//N]/arc[-1]
   else:
    u=(c[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(c[b]-lo[b])/max(1e-8,hi[b]-lo[b])
   uv.data[li].uv=atlas(t,u,v)
 return o
def rounded(rx,ry,r,steps=6):
 v=[]
 for sx,sy,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(steps+1):
   a=math.radians(offset+j*90/steps)
   v.append((sx*(rx-r)+r*cos(a),sy*(ry-r)+r*sin(a)))
 return v
def board(name,prof,closed=False,steps=6,style='box',cap=1):
 N=4*(steps+1);v=[];f=[];ts=[]
 for z,rx,ry,r,t in prof:
  v.extend([(x,y,z)for x,y in rounded(rx,ry,r,steps)])
 for i in range(len(prof)if closed else len(prof)-1):
  k=(i+1)%len(prof)
  for j in range(N):f.append((i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j));ts.append(prof[i][4])
 if not closed:f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);ts.extend([prof[0][4],cap])
 return mesh(name,v,f,ts,style=style)
# Beech ply base + darker laminated box skirt, carved lip and narrow edge band.
# Exact old support and outer frame footprint retained.
board('Layered timber board base',[(.0005,.183,.148,.006,2),(.003,.187,.152,.008,2),(.007,.189,.154,.009,1),(.009,.189,.154,.009,2),(.010,.188,.153,.009,1),(.018,.189,.154,.010,2),(.022,.190,.155,.010,1),(.026,.189,.154,.010,1),(.030,.187,.152,.009,1),(.0315,.184,.149,.007,1)])
# True inlay recess. Closed shaped perimeter ring seats rectangular grid.
board('Molded walnut frame',[(.026,.184,.149,.007,2),(.028,.188,.153,.008,1),(.032,.189,.154,.009,1),(.035,.187,.152,.008,1),(.036,.184,.149,.006,1),(.036,.176,.140,.0008,1),(.034,.1755,.1395,.0008,2),(.030,.1755,.1395,.0008,2),(.030,.181,.146,.005,2)],True)
# Flat 8x8 continuous veneer. Exact old play surface elevation, no checker-tile z-fighting.
board('Eight by eight inlaid checker panel',[(.03155,.1755,.1395,.0006,2),(.033,.1759,.1399,.0006,1),(.036,.1755,.1395,.0006,1)],style='panel',cap=0)
# Traditional three individually lathed wooden chess-style pawns; original colors, centers, heights.
def pawn(label,x,y,tile):
 N=32
 prof=[(.010,.036),(.0128,.0364),(.0147,.0376),(.015,.0395),(.0147,.0417),(.0138,.043),(.0115,.0438),(.0105,.045),(.0102,.047),(.0082,.050),(.0065,.055),(.0058,.060),(.006,.064),(.0074,.067),(.0105,.0688),(.011,.0705),(.0104,.0723),(.0082,.0733),(.0067,.0740),(.008,.0755),(.009,.0785),(.0092,.0815),(.008,.085),(.0057,.0874),(.0038,.0885),(.0018,.089)]
 v=[];f=[]
 for r,z in prof:v.extend([(x+r*cos(j*2*pi/N),y+r*sin(j*2*pi/N),z)for j in range(N)])
 for i in range(len(prof)-1):f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
 f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))])
 mesh(label,v,f,tile,'pawn',N,prof)
pawn('Ivory pawn A',.126,-.08,3)
pawn('Ebony pawn',.036,.08,4)
pawn('Ivory pawn B',-.11,.056,3)
# Join one visible renderer; original room slot/physics untouched.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='BoardGame';o.data.name='FPR_BoardGame';o.data.update()
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
