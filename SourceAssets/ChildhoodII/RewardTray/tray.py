import bpy, math, os, sys, struct, zlib
import numpy as np
from mathutils import Vector
from pathlib import Path
p=Path(sys.argv[sys.argv.index('--')+1])
res=p/'Assets/_Game/Resources/ChildhoodII/RewardTray'
src=p/'SourceAssets/ChildhoodII/RewardTray'
res.mkdir(parents=True,exist_ok=True); src.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for mat in list(bpy.data.materials): bpy.data.materials.remove(mat)
rng=np.random.default_rng(18027)
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/N
def grain(x,y):
    return np.sin((y*52+2*np.sin(x*5)+.6*np.sin(x*23))*math.tau)+.35*np.sin((y*151+np.sin(x*9))*math.tau)
def noise(): return rng.normal(0,1,(N,N))
def tone(rgb,n):
    return np.clip(np.asarray(rgb)[None,None,:]+n[:,:,None],0,255).astype(np.uint8)
wood=tone([105,69,42],grain(X,Y)*9+np.sin(Y*7*math.tau)*8+noise()*3+np.sin(X*2.7*math.tau)*3)
cloth=tone([127,108,80],noise()*4+3*np.cos(X*128*math.tau)+3*np.sin(Y*128*math.tau)+11*np.sin(X*2.5+Y*4)+6*np.sin(X*19)*np.sin(Y*14))
brass=tone([136,101,50],noise()*6+12*np.sin(X*11)*np.sin(Y*9)+7*np.sin(X*85*math.tau))
dark=tone([85,57,38],grain(X,Y)*7+noise()*3)
atlas=np.empty((N*2,N*2,3),dtype=np.uint8)
# PNG row order top -> bottom. UV coordinates bottom -> top.
atlas[:N,:N]=wood; atlas[:N,N:]=cloth; atlas[N:,:N]=brass; atlas[N:,N:]=dark
def chunk(tag, data): return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
def png(path,arr):
    h,w,_=arr.shape
    data=b''.join(b'\0'+row.tobytes() for row in arr)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(data,9))+chunk(b'IEND',b''))
png(res/'TrayAtlas.png',atlas)
im=bpy.data.images.load(str(res/'TrayAtlas.png')); im.pack()
def material(name,color,metallic,rough):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    nd=m.node_tree.nodes; bs=next((x for x in nd if x.type=='BSDF_PRINCIPLED'),None) or nd.new('ShaderNodeBsdfPrincipled'); out=next((x for x in nd if x.type=='OUTPUT_MATERIAL'),None) or nd.new('ShaderNodeOutputMaterial'); m.node_tree.links.new(bs.outputs[0],out.inputs[0]); bs.inputs['Metallic'].default_value=metallic;bs.inputs['Roughness'].default_value=rough
    t=nd.new('ShaderNodeTexImage'); t.image=im
    m.node_tree.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    return m
mats=[material('FP_TrayWood',(0.49,.32,.19),.0,.73),material('FP_TrayLinen',(.58,.51,.40),.0,.94),material('FP_TrayBrass',(.56,.44,.25),.68,.56)]
# x,y horizontal, z up; export Unity Y up.
def uv_region(o,tile):
    ox,oy=[(0,.5),(.5,.5),(0,0),(.5,0)][tile]
    if not o.data.uv_layers: o.data.uv_layers.new()
    for loop in o.data.uv_layers.active.data:
        loop.uv=(ox+.012+loop.uv.x*.476,oy+.012+loop.uv.y*.476)
def box(name,loc,dimensions,mat,tile,bevel=.004,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc,rotation=(0,0,rot))
    o=bpy.context.object;o.name=name;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    # Cube UV island projections individually use full patch, preserving horizontal grain on rails.
    uv=o.data.uv_layers.active.data
    for poly in o.data.polygons:
        n=poly.normal
        for li in poly.loop_indices:
            v=o.data.vertices[o.data.loops[li].vertex_index].co
            if abs(n.z)>.5: u=v.x/dimensions[0]+.5;w=v.y/dimensions[1]+.5
            elif abs(n.x)>.5: u=v.y/dimensions[1]+.5;w=v.z/dimensions[2]+.5
            else: u=v.x/dimensions[0]+.5;w=v.z/dimensions[2]+.5
            uv[li].uv=(u,w)
    uv_region(o,tile);o.data.materials.append(mats[mat])
    mod=o.modifiers.new('Worn bevels','BEVEL');mod.width=bevel;mod.segments=1 if bevel<.002 else 3
    bpy.ops.object.modifier_apply(modifier=mod.name)
    mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return o
def rivet(name,x,y):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=1,location=(x,y,.109))
    o=bpy.context.object;o.name=name;o.scale=(.012,.012,.004)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(mats[2]);uv_region(o,2)
    for f in o.data.polygons: f.use_smooth=True
# Shallow recessed display tray: footprint <= .84 x .64m, height about .105m.
box('Dark split-grain plinth',(0,0,.026),(.84,.64,.052),0,3,.018)
box('Inset wooden tray bottom',(0,0,.048),(.772,.58,.035),0,0,.012)
# Hand-cut mitred rail ends, no unbounded overhang.
for s in (-1,1):
    box('Long rubbed oak rail',(0,s*.286,.074),(.774,.058,.054),0,0,.011)
    box('Short rubbed oak rail',(s*.392,0,.074),(.056,.514,.054),0,0,.011)
# Tactile inset with slightly irregular compressed linen surface. UV is continuous.
verts=[]; faces=[]; U=22; V=16
for j in range(V+1):
    v=j/V
    for i in range(U+1):
        u=i/U
        x=(u-.5)*.732; y=(v-.5)*.504
        z=.079+.003*math.sin(13*u+5*v)*math.sin(8*v+4*u)+.002*math.sin(29*u+9*v)*math.sin(9*v)
        z+=.0025*(abs(2*u-1)**8+abs(2*v-1)**8)
        verts.append((x,y,z))
for j in range(V):
    for i in range(U):
        a=j*(U+1)+i;faces.append((a,a+1,a+U+2,a+U+1))
mesh=bpy.data.meshes.new('Woven linen inset');mesh.from_pydata(verts,[],faces);mesh.update()
o=bpy.data.objects.new('Compressed linen cushion',mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mats[1])
uv=o.data.uv_layers.new()
for poly in mesh.polygons:
    poly.use_smooth=True
    for li in poly.loop_indices:
        v=mesh.vertices[mesh.loops[li].vertex_index].co
        uv.data[li].uv=(.512+.476*(v.x/.732+.5),.512+.476*(v.y/.504+.5))
# Raised, short antique-brass L straps and rivets. No glowing parts.
for sx in (-1,1):
    for sy in (-1,1):
        box('Brass L corner a',(sx*.342,sy*.286,.103),(.095,.047,.014),2,2,.005)
        box('Brass L corner b',(sx*.392,sy*.246,.103),(.045,.080,.014),2,2,.005)
        rivet('Peened corner rivet',sx*.328,sy*.286)
        rivet('Peened side rivet',sx*.392,sy*.231)
# subtle compressed seam in the cloth, actual small stitches rather than overlay bars.
for s in (-1,1):
    for k in range(13):
        box('Repaired linen stitch',(-.31+k*.0517,s*.222,.084),(.023,.006,.003),1,1,.001,rot=.09*(-1)**k)
    for k in range(9):
        box('Repaired linen side stitch',(s*.335,-.18+k*.045,.084),(.006,.019,.003),1,1,.001)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'RewardTray.blend'))
# Join for one MeshRenderer, three material slots. Keep local origin on floor.
objs=list(bpy.context.selected_objects);bpy.context.view_layer.objects.active=objs[0]
bpy.ops.object.join();o=bpy.context.object;o.name='RewardTray';bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.export_scene.fbx(filepath=str(res/'RewardTray.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,mesh_smooth_type='FACE',path_mode='RELATIVE',embed_textures=False)
print('FP_TRAY',len(o.data.vertices),len(o.data.polygons),tuple(o.dimensions))
