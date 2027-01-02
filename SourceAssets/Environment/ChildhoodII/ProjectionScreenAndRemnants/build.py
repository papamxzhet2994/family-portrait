"""Original model pass: freestanding folding projection screen and creased paper.
Coordinates used in modeling are metres: Blender +Y faces player, +Z is up.
The Unity bake restores original prefab-local TRS and the exact projected canvas target.
"""
import bpy, math, sys, json, random
import numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi
src=Path(__file__).parent
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(108)
N=1024; H=N//2
x,y=np.meshgrid(np.linspace(0,1,H),np.linspace(0,1,H))
atlas=np.zeros((N,N,4),dtype=np.float32);atlas[:,:,3]=1
# Fabric: sand/linen fibres, subtle edge discoloration, water tide marks and washed-out center.
edge=np.clip((np.maximum(abs(x-.5),abs(y-.5))-.31)*4.0,0,1)
dust=rng.normal(0,.015,(H,H))
weave=.011*np.sin(x*2*pi*126)+.009*np.cos(y*2*pi*159)
stain=.055*np.exp(-((x-.15)**2/.020+(y-.15)**2/.035))+.035*np.exp(-((x-.85)**2/.009+(y-.91)**2/.016))
cloth=(np.array([.78,.74,.62])[None,None,:]-(edge*.105+stain)[...,None]+(dust+weave)[...,None])
wood=np.array([.18,.115,.071])+(.018*np.sin(x*90+6*np.sin(y*12))+.025*np.cos(x*13+y*3)+dust)[...,None]
iron=np.array([.20,.22,.21])+(.023*np.sin(x*51+y*22)+dust*.75)[...,None]
rust=(np.sin(x*18+np.sin(y*12)*2)*np.cos(y*24+np.sin(x*7))>.77)*.115
iron+=rust[...,None]*np.array([1.0,.38,.12])
stars=(np.cos(x*2*pi*8)*np.cos(y*2*pi*10)>.88).astype(float)
paper=np.array([.53,.39,.27])+(dust+.018*np.sin(x*17+y*21))[...,None]-edge[...,None]*.08+stars[...,None]*np.array([.10,.08,.04])
for i,t in enumerate((cloth,wood,iron,paper)):
    atlas[(i//2)*H:(i//2+1)*H,(i%2)*H:(i%2+1)*H,:3]=np.clip(t,0,1)
im=bpy.data.images.new("Screen and remnants atlas",width=N,height=N,alpha=True)
im.colorspace_settings.name='sRGB'
im.pixels.foreach_set(atlas.ravel());im.filepath_raw=str(out/'ScreenRemnants_Albedo.png');im.file_format='PNG';im.save()
im.pack()
mat=bpy.data.materials.new("FP_CH2_ProjectionRemnants");mat.use_nodes=True
bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.74
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im
mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
def tileuv(u,v,t):return ((t%2+(.021+.958*u))*.5,(t//2+(.021+.958*v))*.5)
def add_mesh(name,vs,fs,tile,uvs=None,smooth=False):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.data.materials.append(mat)
    layer=me.uv_layers.new(name='UVMap')
    pts=np.array(vs);mn=pts.min(axis=0);size=np.maximum(pts.max(axis=0)-mn,1e-6)
    for face in me.polygons:
        face.use_smooth=smooth
        n=face.normal;major=max(range(3),key=lambda j:abs(n[j]));a,b=[j for j in range(3) if j!=major]
        for li in face.loop_indices:
            i=me.loops[li].vertex_index
            u,v=uvs[i] if uvs is not None else ((vs[i][a]-mn[a])/size[a],(vs[i][b]-mn[b])/size[b])
            layer.data[li].uv=tileuv(u,v,tile)
    return ob
def rod(name,points,radii,tile,sides=12):
    pts=[Vector(p) for p in points];vs=[];faces=[]
    if isinstance(radii,(float,int)):radii=[radii]*len(pts)
    for i,p in enumerate(pts):
        tangent=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        axis=Vector((0,0,1))
        if abs(axis.dot(tangent))>.97:axis=Vector((0,1,0))
        u=tangent.cross(axis).normalized();v=tangent.cross(u).normalized()
        for k in range(sides):
            ang=2*pi*k/sides;vs.append(tuple(p+radii[i]*(u*cos(ang)+v*sin(ang))))
    for i in range(len(pts)-1):
        for k in range(sides):
            j=(k+1)%sides;faces.append((i*sides+k,i*sides+j,(i+1)*sides+j,(i+1)*sides+k))
    faces.append(tuple(reversed(range(sides))));faces.append(tuple(range((len(pts)-1)*sides,len(pts)*sides)))
    return add_mesh(name,vs,faces,tile,smooth=True)
def box(name,center,dims,r,tile):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center);ob=bpy.context.object;ob.name=name;ob.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=ob.modifiers.new('Real rounded edge','BEVEL');b.width=r;b.segments=3
    bpy.ops.object.modifier_apply(modifier=b.name);ob.data.materials.append(mat)
    m=ob.data;layer=m.uv_layers.get('UVMap') or m.uv_layers.new(name='UVMap');pts=np.array([tuple(v.co) for v in m.vertices]);mn=pts.min(axis=0);size=np.maximum(pts.max(axis=0)-mn,1e-6)
    for poly in m.polygons:
        a,b=[j for j in range(3) if j!=max(range(3),key=lambda j:abs(poly.normal[j]))]
        for li in poly.loop_indices:
            p=m.vertices[m.loops[li].vertex_index].co;layer.data[li].uv=tileuv((p[a]-mn[a])/size[a],(p[b]-mn[b])/size[b],tile)
    return ob
def patch(name,w,h,depth,tile,wrap=False):
    # Closed, tapered cloth/paper with real wrinkled shape, not a flat plane.
    nx,ny=(36,22) if not wrap else (22,16);vs=[];uv=[]
    for side in (-1,1):
        for j in range(ny+1):
            v=j/ny;z=(v-.5)*h
            for i in range(nx+1):
                u=i/nx;xx=(u-.5)*w
                if wrap:
                    xx+=(.012*sin(v*13)+.014*sin(v*30))*(abs(u-.5)*2)**2
                    zz=z+(.013*sin(u*16)+.02*sin(u*27))*(abs(v-.5)*2)**2
                    height=.003+.015*sin(pi*u)*sin(pi*v)+.012*abs(sin(u*9+v*5))*sin(pi*u)*sin(pi*v)
                    height+=.011*(abs(u-.5)*2)**4*(.5+.5*sin(v*16))
                    vs.append((xx,zz,height-.020+side*.001))
                else:
                    # canvas central point is exactly front face +0.0075m
                    rip=(.005*sin(u*2*pi*6)+.0023*sin(v*2*pi*2+u*5))*(abs(u-.5)*1.5+abs(v-.5)*1.0)
                    plane=.0075+rip
                    vs.append((xx,plane+(side-1)*depth/2,z))
                uv.append((u,v))
    count=(nx+1)*(ny+1);fs=[]
    for side in range(2):
        for j in range(ny):
            for i in range(nx):
                a=side*count+j*(nx+1)+i;face=(a,a+1,a+nx+2,a+nx+1)
                fs.append(face if (side==1)==wrap else tuple(reversed(face)))
    perimeter=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+[ny*(nx+1)+i for i in range(nx-1,-1,-1)]+[j*(nx+1) for j in range(ny-1,0,-1)]
    for k,i in enumerate(perimeter):
        j=perimeter[(k+1)%len(perimeter)];fs.append((i,j,count+j,count+i))
    return add_mesh(name,vs,fs,tile,uv,smooth=True)
def finish(name,nominal):
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # Recalculate coherent outside normals of closed parts.
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    # All parts share a single original atlas.
    for p in o.data.polygons:p.material_index=0
    while len(o.data.materials)>1:o.data.materials.pop(index=len(o.data.materials)-1)
    o.data.calc_loop_triangles()
    v=np.array([tuple(q.co) for q in o.data.vertices])
    row=dict(name=name,nominal=nominal,verts=len(v),triangles=len(o.data.loop_triangles),minimum=v.min(axis=0).tolist(),maximum=v.max(axis=0).tolist(),uv_ok=len(o.data.uv_layers)>0)
    bpy.ops.wm.save_as_mainfile(filepath=str(src/(name+'.blend')))
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,add_leaf_bones=False,path_mode='RELATIVE',embed_textures=False)
    for o in list(bpy.context.scene.objects):bpy.data.objects.remove(o,do_unlink=True)
    return row
rows=[]
# Standing 1950s foldout home-movie screen: the original 2.85 x 1.62 optical surface remains.
patch('Tensioned yellowed canvas',2.85,1.62,.003,0)
rod('Upper roller shell',[(-1.47,-.005,.829),(-1.455,-.005,.829),(1.455,-.005,.829),(1.47,-.005,.829)],[.035,.059,.059,.035],1,20)
rod('Weighted lower hem',[(-1.45,.003,-.822),(1.45,.003,-.822)],.034,1,16)
for s in (-1,1):
    x=s*1.465
    rod('Tubular upright',[(x,-.045,-1.23),(x,-.045,-.80),(x,-.045,.76),(x,-.045,.83)],[.031,.031,.023,.023],2,14)
    # small but visible telescopic sleeve, capped feet and back-folding diagonal brace.
    rod('Adjustment sleeve',[(x,-.045,-.77),(x,-.045,-.56)],.040,2,14)
    rod('Foot',( (x,.14,-1.218),(x,-.29,-1.218)),.032,2,14)
    rod('Rear folding brace',[(x,-.25,-1.218),(x,-.045,-.74)],.019,2,12)
    box('Upper side bracket',(x,-.04,.829),(.11,.12,.105),.012,2)
    box('Worn rubber foot',(x,-.29,-1.226),(.09,.09,.048),.008,2)
    box('Front rubber foot',(x,.14,-1.226),(.085,.075,.048),.008,2)
# top/bottom stitched hem and slim dark cloth edge, physical as tubing
for s in (-1,1):
    rod('Canvas binding',[(s*1.421,.0105,-.807),(s*1.423,.0105,.807)],.010,1,10)
rows.append(finish('FadedProjectionScreen',[2.85,1.62,.015]))
# Folded wrapping scrap with a real irregular torn outer shape, wrinkles and curled corners.
patch('Wrinkled printed gift paper',.52,.38,.002,3,True)
rows.append(finish('CrumpledGiftWrap',[.52,.05,.38]))
(src/'model-audit.json').write_text(json.dumps(rows,indent=2))
print('FP_MODEL_GENERATED',rows)
