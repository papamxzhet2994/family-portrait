"""Original woven living-room rug. Actual legacy three-height pile/support profile retained."""
import bpy,bmesh,math,sys,random
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ma=bpy.data.materials.new('FPR_LivingRoomRug');ma.use_nodes=True
nodes=ma.node_tree.nodes;links=ma.node_tree.links;p=nodes.get('Principled BSDF')
for name,color in [('RugAlbedo.png',True),('RugSurface.png',False),('RugNormal.png',False)]:
    t=nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(out/name))
    if not color:t.image.colorspace_settings.name='Non-Color'
    if color:links.new(t.outputs['Color'],p.inputs['Base Color'])
    elif name=='RugSurface.png':
        r=nodes.new('ShaderNodeMath');r.operation='SUBTRACT';r.inputs[0].default_value=1;links.new(t.outputs['Alpha'],r.inputs[1]);links.new(r.outputs[0],p.inputs['Roughness'])
    else:
        n=nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.55;links.new(t.outputs['Color'],n.inputs['Color']);links.new(n.outputs['Normal'],p.inputs['Normal'])
parts=[]
def mesh(name,verts,faces,fringe=False,smooth=False):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
    o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(ma)
    for f in me.polygons:f.use_smooth=smooth
    parts.append((o,fringe));return o
# Actual legacy clipped/octagonal bevel outline, with more points only on long edges.
def outline(x,y,c,segments=8,wave=0):
    corners=[(-x+c,-y),(x-c,-y),(x,-y+c),(x,y-c),(x-c,y),(-x+c,y),(-x,y-c),(-x,-y+c)]
    pts=[]
    for i,a in enumerate(corners):
        b=corners[(i+1)%8]
        count=segments if i%2==0 else 1
        for j in range(count):
            t=j/count;xx=a[0]+(b[0]-a[0])*t;yy=a[1]+(b[1]-a[1])*t
            # Deliberately subtle irregularity on sidewall only; original support flats untouched.
            f=wave*(.5+.5*math.sin(math.tau*t*2+i))*math.sin(math.pi*t)
            if i in (0,4):yy*=1-f/max(abs(yy),.001)
            if i in (2,6):xx*=1-f/max(abs(xx),.001)
            pts.append((xx,yy))
    return pts
# Unified continuous cloth backing and successive woven pile bands, not overlapping plates.
# All three legacy top levels .018/.0245/.026 are represented by genuine flat annuli/surface.
profiles=[
 (1.60784,1.13784,.00162,0.0,0),
 (1.610,1.140,.0036,.0036,.0038),
 (1.610,1.140,.0036,.0144,.0020),
 (1.60784,1.13784,.00162,.018,0),
 (1.449,.9918,.00105,.018,0),
 (1.449,.9918,.00105,.02345,0),
 (1.4484,.9912,.00045,.0245,0),
 (1.155,.775,.00084,.0245,0),
 (1.15452,.77452,.00036,.026,0),
]
verts=[];faces=[]
for xx,yy,c,z,w in profiles:
    verts.extend([(x,y,z) for x,y in outline(xx,yy,c,8,w)])
n=len(verts)//len(profiles)
for i in range(len(profiles)-1):
    for j in range(n):
        a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
faces.extend([tuple(reversed(range(n))),tuple((len(profiles)-1)*n+i for i in range(n))])
mesh('one continuous layered woven rug body',verts,faces)
# Fine tassel bunches sewn along the same legacy short edges. Individual tapering strands
# look like aged cotton, not cylinders laid on a floor. No strand exceeds original AABB.
rng=random.Random(316814)
for sign in [-1,1]:
    ylimit=1.23141002655 if sign<0 else 1.23138523102
    for i in range(34):
        cx=-1.45+2.90*i/33
        for j in range(2):
            off=(j-.5)*.010
            x0=cx+off+rng.uniform(-.002,.002)
            x1=x0+rng.uniform(-.007,.007)
            x2=x1+rng.uniform(-.009,.009)
            yend=ylimit-rng.uniform(.000,.024)
            # At least one exact legacy endpoint per edge.
            if i==0 and j==0:yend=ylimit
            z0=.008;z1=rng.uniform(.005,.007);z2=rng.uniform(.003,.005)
            rz1=.003
            if sign<0 and i==0 and j==0:z1=.005;rz1=.00560834305/math.sin(math.pi/3)
            rows=[(x0,sign*1.120,z0,.0036,.0032),(x1,sign*1.155,z1,.0045,rz1),
                  ((x1+x2)/2,sign*1.195,z2,.0038,.0023),(x2,sign*yend,z2,.0012,.0011)]
            vv=[];ff=[];ss=6
            for x,y,z,rx,rz in rows:
                for k in range(ss):
                    a=math.tau*k/ss;vv.append((x+rx*math.cos(a),y,z+rz*math.sin(a)))
            for k in range(len(rows)-1):
                for m in range(ss):
                    a=k*ss+m;b=k*ss+(m+1)%ss;ff.append((a,b,b+ss,a+ss))
            ff.extend([tuple(reversed(range(ss))),tuple((len(rows)-1)*ss+m for m in range(ss))])
            mesh('individual cotton tassel',vv,ff,True,True)
# Main pattern uses continuous planar coordinates across all pile levels, no per-part repeated UV.
# Fringe samples dedicated aged cotton swatch at bottom of atlas. Top atlas region 1984x1408.
for o,fringe in parts:
    m=o.data;uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    lo=[min(v[k] for v in world) for k in range(3)];hi=[max(v[k] for v in world) for k in range(3)]
    for f in m.polygons:
        for li in f.loop_indices:
            x,y,z=world[m.loops[li].vertex_index]
            if fringe:
                u=.04+.25*((abs(y)-1.12)/.12);v=.08+.15*((x-lo[0])/max(.0001,hi[0]-lo[0]))
            else:
                u=(32+(x+1.61)/3.22*1984)/2048
                v=1-(32+(1.14-y)/2.28*1408)/2048
            uv.data[li].uv=(u,v)
bpy.ops.object.select_all(action='DESELECT')
for o,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_LivingRoomRug';o.data.name='FP_LivingRoomRug'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Match x/y extent exactly; preserve independently authored support elevations.
m=o.data;mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-1.6100000143,-1.23141002655,-.00060834305];hi=[1.6100000143,1.23138523102,.026]
for v in m.vertices:
    for k in range(2):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished rug','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name);m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
