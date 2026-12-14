"""Close-up of Elena's right hand. Run through BuildAlbumHeroProps.py in Blender.
The source is her own weighted skin and UVs. Coordinates used to fit the grasp
are millimetres, relative to the bow, with Y pointing towards the door.
"""
import math
import os
import bpy
import bmesh
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Vector as V, Matrix
from math import sin, cos, pi, exp, radians
rest={
 'Thumb':[(-23,28,-19),(-44,51,-29),(-59,74,-42),(-67,96,-55)],
 'Index':[(-25,94,-11),(-27,123,-17),(-30,145,-25),(-32,166,-36)],
 'Middle':[(0,94,-9),(3,130,-14),(6,153,-23),(7,176,-34)],
 'Ring':[(19,89,-8),(26,119,-12),(33,141,-20),(39,163,-31)],
 'Pinky':[(36,79,-9),(44,104,-12),(50,115,-20),(55,129,-29)]}
scale=.9
wrist=V((71,-114,-8))
ahead=V((-.13,.99,.06)).normalized()
away=V((.47,0,-.88)).cross(ahead).normalized()
palm=Matrix((ahead.cross(away),ahead,away)).transposed()
def hand(q):return wrist + palm@V(q)*scale

# Centre lines through the pads. Separate the fingers under the bow,
# with the bent index supporting the bottom and the thumb on the upper rim.
closed={
    "Thumb":[(25,-68,13),(16,-41,11),(17,-15,9.3)],
    "Index":[(43,-7,7),(30,-3,-11),(15,-18,-12)],
    "Middle":[(51,-1,-13),(33,-2,-27),(21,-21,-32)],
    "Ring":[(57,-8,-28),(40,-10,-42),(25,-26,-46)],
    "Pinky":[(61,-21,-42),(49,-21,-50),(34,-28,-53)]}
opened={
    "Thumb":[(27,-70,18),(15,-47,27),(8,-24,31)],
    "Index":[(45,-8,6),(40,11,0),(26,26,-4)],
    "Middle":[(56,-2,-14),(45,14,-25),(26,16,-35)],
    "Ring":[(63,-7,-29),(52,5,-43),(35,1,-54)],
    "Pinky":[(67,-19,-44),(59,-12,-53),(46,-15,-60)]}
squeeze={
    "Thumb":[(1,1,-1),(2,0,-1),(1,0,-2)],
    "Index":[(-1,-1,0),(-2,-1,.7),(-1,-1,1.1)],
    "Middle":[(-1,-2,0),(-2,-4,1),(0,-5,2)],
    "Ring":[(0,-1,1),(-1,-3,1),(1,-5,2)],
    "Pinky":[(0,0,1),(0,-2,1),(1,-4,2)]}
names=list(rest)

def export_point(p):
    # Same XY drawing plane and axis convention as DoorKey.
    return V((-p.x,-p.y,p.z))*.001

def ease(a,b,x):
    t=min(1.,max(0.,(x-a)/(b-a)))
    return t*t*(3-2*t)

def joint_frames(pose):
    transforms={}
    distal={}
    for name in names:
        line=list(map(V,rest[name]))
        free=name not in ('Thumb','Index')
        extend=(pose=='Reach' and free) or pose==name+'Off'
        bends=list(map(V,opened[name] if extend else closed[name]))
        if pose=='Pressure':
            bends=[a+V(b) for a,b in zip(bends,squeeze[name])]
        goals=[hand(line[0])]+bends
        # Parallel transport the section at each joint. No Euler angle flips
        # when the distal phalanx curls back towards the wrist.
        rot=palm.copy()
        for i in range(3):
            initial=line[i+1]-line[i]
            target=goals[i+1]-goals[i]
            rot=(rot@initial).rotation_difference(target).to_matrix()@rot
            if name=='Thumb':
                rot=Matrix.Rotation(radians(7),3,target.normalized())@rot
            transforms[name+str(i+1)]=(line[i],goals[i],rot.copy(),initial.normalized(),
                target.normalized(),target.length/initial.length)
        along=(goals[-1]-goals[-2]).normalized()
        normal=rot@V((-1,0,0) if name=='Thumb' else (0,0,1))
        normal=(normal-normal.dot(along)*along).normalized()
        distal[name]=(goals[-1],along,normal)
    return transforms,distal

def copy_hand(path):
    existing=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
    imported=set(bpy.data.objects)-existing
    rig=next(o for o in imported if o.type=='ARMATURE')
    obj=next(o for o in imported if o.name.startswith("Anatomical"))
    origin=rig.matrix_world@rig.data.bones['RightHand'].head_local
    def joint(name):
        return rig.matrix_world@rig.data.bones['RightHand'+name+'1'].head_local-origin
    forward=joint('Middle').normalized()
    dorsal=(joint('Pinky')-joint('Index')).cross(forward).normalized()
    frame=Matrix((forward.cross(dorsal),forward,dorsal))
    world=obj.matrix_world.copy()
    obj.modifiers.clear()
    obj.parent=None
    obj.matrix_world=Matrix.Identity(4)
    if obj.data.shape_keys:obj.shape_key_clear()
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    # Isolate a connected component, retaining the actual wrist boundary,
    # deform weights and UV seams of the actress.
    first=min(bm.verts,key=lambda v:(world@v.co-origin).length)
    found={first}
    todo=[first]
    while todo:
        for edge in todo.pop().link_edges:
            for v in edge.verts:
                if v not in found:
                    found.add(v)
                    todo.append(v)
    assert len(found)>1400
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in found],context='VERTS')
    for v in bm.verts:v.co=frame@(world@v.co-origin)*1000
    bm.to_mesh(obj.data)
    bm.free()
    for other in imported-{obj}:bpy.data.objects.remove(other,do_unlink=True)
    obj.data.materials.clear()
    bpy.context.view_layer.objects.active=obj
    if obj.data.has_custom_normals:bpy.ops.mesh.customdata_custom_splitnormals_clear()
    smooth=obj.modifiers.new("Portrait resolution","SUBSURF")
    smooth.levels=2
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    return obj

def field(obj):
    indices={g.index:g.name[len('RightHand'):] for g in obj.vertex_groups
             if g.name.startswith('RightHand') and g.name!='RightHand'}
    for v in obj.data.vertices:
        q=v.co.copy()
        weights=[(indices[g.group],g.weight) for g in v.groups if g.group in indices and g.weight>.0001]
        # Extensor tendons, knuckles and the hollows between the metacarpals.
        x,y,z=q
        if -18<y<100 and z>-6:
            h=0.
            for u,base in ((-25,92),(-1,94),(19,89),(35,79)):
                a=x-u*(.42+.58*ease(0,90,y))
                h+=1.65*exp(-(a/8)**2-((y-base)/10)**2)
                h+=.46*exp(-(a/3)**2-((y-53)/35)**2)
                h-=.22*exp(-((a+8)/4)**2-((y-64)/27)**2)
            q.z+=h*ease(-6,2,z)
        yield q,weights

def bend(points,transforms):
    result=[]
    for q,weights in points:
        p=hand(q)*(1-sum(w for _,w in weights))
        for bone,weight in weights:
            src,dst,rot,d,t,k=transforms[bone]
            delta=q-src
            p+=(dst+(rot@delta)*scale+t*(delta.dot(d)*(k-scale)))*weight
        result.append(p)
    return result

def shape(obj,poses):
    for v,p in zip(obj.data.vertices,poses['Basis']):v.co=export_point(p)
    obj.data.update()
    for f in obj.data.polygons:f.use_smooth=True
    obj.shape_key_add(name="Basis")
    for title,coords in poses.items():
        if title=='Basis':continue
        key=obj.shape_key_add(name=title)
        for k,p in zip(key.data,coords):k.co=export_point(p)
    obj.data.update()

def portrait_texture(obj,folder,points,material):
    """Expand the existing hand islands and bake detail in rest-space millimetres."""
    import numpy as np
    uv=obj.data.uv_layers.active.data
    coords=np.array([list(item.uv) for item in uv])
    wrist_uv=coords[:,0]<.35
    coords[~wrist_uv]=(coords[~wrist_uv]-[.356,.005])*[4.42,5.]
    coords[wrist_uv]=(coords[wrist_uv]-[.009,.79])*[2.45,5.]+[.903,.025]
    for item,q in zip(uv,coords):item.uv=q
    n=1024
    src=folder.parents[1]/'FamilyV42/Textures/Elena_Skin.jpg'
    old=bpy.data.images.load(str(src),check_existing=True)
    pixels=np.empty(old.size[0]*old.size[1]*4,dtype=np.float32)
    old.pixels.foreach_get(pixels)
    pixels=pixels.reshape(old.size[1],old.size[0],4)
    # Interpolate the rest position at each texel, including both sides of UV seams.
    obj.data.calc_loop_triangles()
    loops=np.array([tuple(f.loops) for f in obj.data.loop_triangles])
    corners=coords[loops]*n-.5
    indices=np.array([l.vertex_index for l in obj.data.loops])
    world=np.array([tuple(q) for q,w in points])
    result=np.zeros((n,n,3),np.float32)
    valid=np.zeros((n,n),bool)
    for begin in range(0,len(loops),1500):
        tri=corners[begin:begin+1500]
        lo=np.floor(tri.min(1)).astype(int)
        size=np.ceil(tri.max(1)).astype(int)-lo+1
        counts=size[:,0]*size[:,1]
        rows=np.repeat(np.arange(len(tri)),counts)
        offsets=np.arange(len(rows))-(np.cumsum(counts)-counts)[rows]
        pos=lo[rows]+np.column_stack((offsets%size[rows,0],offsets//size[rows,0]))
        a,b,c=tri.transpose(1,0,2)
        def cross(u,v):return u[:,0]*v[:,1]-u[:,1]*v[:,0]
        area=cross(b-a,c-a)[rows]
        delta=pos-a[rows]
        u=cross(delta,(c-a)[rows])/(area+1e-14)
        v=cross((b-a)[rows],delta)/(area+1e-14)
        mask=(u>=0)&(v>=0)&(u+v<=1)&(abs(area)>1e-7)
        px,py=pos[mask].T
        weights=np.column_stack((1-u-v,u,v))[mask]
        result[py,px]=np.einsum("ni,nij->nj",weights,world[indices[loops[begin+rows[mask]]]])
        valid[py,px]=True
    # Sample the original diffuse colour from Elena's UV map.
    iy,ix=np.nonzero(valid)
    uv_src=(np.stack((ix,iy),axis=1)+.5)/n
    arm=uv_src[:,0]>.89
    uv_src[arm]=(uv_src[arm]-[.903,.025])/[2.45,5.]+[.009,.79]
    uv_src[~arm]=uv_src[~arm]/[4.42,5.]+[.356,.005]
    ix_src,iy_src=(uv_src*old.size[:]).astype(int).T
    rgb=pixels[iy_src,ix_src,:3].copy()
    x,y,z=result[valid].T
    grain=np.random.default_rng(2160)
    def bell(x,a):return np.exp(-np.square(x/a))
    def smooth(x):return np.clip(x,0,1)
    back=smooth((z+15)*.084)
    # Flush on joints, shallow flexion lines, fine oblique skin folds.
    fold=np.zeros_like(x)
    rose=fold.copy()
    vein=fold.copy()
    for finger,line in rest.items():
        for j,(cx,cy,cz) in enumerate(line):
            dx=x-cx
            dy=y-cy
            radius=12 if j==0 else 8
            attenuation=bell(dx,radius)*bell(z-cz,14)
            rose+=attenuation*bell(dy,11)
            if j==3:continue
            for index in (-1,0,1):
                line_y=dy-1.6*index+.028*dx*dx+.39*np.sin(dx*.8+j)+.13*dx
                fold+=bell(line_y,.39)*attenuation*(.54 if index else 1)
        if finger!='Thumb':
            cx,cy,_=line[0]
            line_x=x-cx*(.43+.58*smooth(y/90))+.6*np.sin(.07*y)
            vein+=bell(line_x+4,2.1)*bell(y-51,33)*back
    for i in range(2):
        line=x-13+16*np.sin(y*.036+i*.35)+1.4*np.sin(y*.12)+i*14
        vein+=bell(line,1.4)*bell(y-37,34)*back
    for offset in (1,4,8):
        fold+=bell(y-offset-1.9*np.sin(x*.09),.55)*bell(x,17)*.72
    rgb*=1-.174*fold[:,None]
    rgb*=1+np.minimum(rose,1.2)[:,None]*np.array([.032,-.114,-.106])
    rgb*=1+vein[:,None]*np.array([-.090,-.014,.016])
    rgb*=1+grain.normal(0,.026,(len(x),1))+.023*np.sin(x*.59+y*.31+1.6*np.sin(z))[:,None]
    for _ in range(17):
        fx,fy=grain.uniform(-31,34),grain.uniform(-10,99)
        rgb*=1-(.115*bell(x-fx,grain.uniform(.33,.85))*bell(y-fy,.65)*back)[:,None]
    buf=np.ones((n,n,4),np.float32)
    buf[:,:,:3]=[.60,.35,.245]
    buf[valid,:3]=np.clip(rgb,0,1)
    for _ in range(9):
        for axis in (0,1):
            for d in (-1,1):
                m=np.roll(valid,d,axis)&~valid
                buf[m]=np.roll(buf,d,axis)[m]
                valid|=m
    image=bpy.data.images.new("Elena hand colour",width=n,height=n,alpha=False)
    image.pixels.foreach_set(buf.ravel())
    image.filepath_raw=str(folder/'ElenaHand.jpg')
    image.file_format='JPEG'
    image.save(quality=96)
    image.filepath="//"+Path(os.path.relpath(image.filepath,Path(__file__).parent)).as_posix()
    tex=material.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image=image
    bsdf=next(n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    material.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])

def soften_folds(mesh):
    # Relax only the concave creases that would fold over on themselves.
    # Preserve the nail beds and the volume on the outside of each knuckle.
    polys=[tuple(f.vertices) for f in mesh.polygons]
    graph=[set() for _ in mesh.vertices]
    for e in mesh.edges:
        i,j=e.vertices
        graph[i].add(j)
        graph[j].add(i)
    def smooth(coords):
        for step in range(19):
            tree=BVHTree.FromPolygons(coords,polys)
            collisions=[(i,j) for i,j in tree.overlap(tree)
                        if i<j and not set(polys[i]).intersection(polys[j])]
            if not collisions:break
            patch={k for pair in collisions for i in pair for k in polys[i]}
            weights={k:.84 for k in patch}
            for factor in [.74,.52,.33,.15]:
                patch={n for k in patch for n in graph[k]}-weights.keys()
                weights.update({k:factor for k in patch})
            for _ in range(4):
                next_points={i:coords[i].lerp(sum((coords[j] for j in graph[i]),V())/len(graph[i]),a)
                             for i,a in weights.items()}
                for i,p in next_points.items():coords[i]=p
        return coords
    return smooth

def build(env):
    add=env["rename"]
    assets=Path(env["asset_dir"]).resolve()
    obj=copy_hand(assets.parents[1]/'FamilyV42/Elena.fbx')
    points=list(field(obj))
    obj.vertex_groups.clear()
    add(obj,"Elena right hand","Skin")
    obj.data.name="Elena wrist and fingers"
    portrait_texture(obj,assets,points,obj.data.materials[0])
    poses={}
    ends={}
    smooth=soften_folds(obj.data)
    for title in ['Basis','Reach','Pressure','ThumbOff','IndexOff']:
        bones,tips=joint_frames(title)
        poses[title]=smooth(bend(points,bones))
        # Flatten the pads against the section of the brass rim.
        for p in poses[title]:
            if abs(p.z)>9 or p.x>34 or p.y<-37:continue
            a=math.atan2((p.y-1)*24,p.x*28)
            r=V((24*cos(a),1+28*sin(a),0))
            gap=p-r
            if gap.length<4.7:
                p+=gap.normalized()*(4.7-gap.length)
        ends[title]=tips
    shape(obj,poses)
    nails(obj,poses,ends,add)
    cuff(env)

def surface(label,material,verts,faces,uv,add):
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata([export_point(p) for p in verts],[],faces)
    mesh.update()
    tex=mesh.uv_layers.new(name="Tailoring")
    for l in mesh.loops:tex.data[l.index].uv=uv[l.vertex_index]
    for f in mesh.polygons:f.use_smooth=True
    o=bpy.data.objects.new(label,mesh)
    bpy.context.scene.collection.objects.link(o)
    add(o,label,material)
    return o

def nails(obj,poses,ends,add):
    # Project each arched plate on the distal phalanx. Bury its sidewalls
    # slightly under the skin so that the cuticle stays closed during flexion.
    polys=[list(f.vertices) for f in obj.data.polygons]
    trees={title:BVHTree.FromPolygons(coords,polys) for title,coords in poses.items()}
    for name,length,width in zip(names,[13,11.8,11.8,11,8.5],[5.3,4.0,4.1,3.8,3.0]):
        layers={}
        for title in poses:
            tip,t,n=ends[title][name]
            side=t.cross(n).normalized()
            vs=[];fs=[];uv=[]
            for j in range(13):
                a=j/12
                for i in range(11):
                    x=i/5-1
                    u=x*width*(.72+.28*ease(0,.27,a)-.12*ease(.76,1,a))
                    distance=2.2+length*(1-a)+1.2*x*x*(2*a-1)
                    center=tip-t*distance+side*u
                    hit=trees[title].ray_cast(center+n*13,-n,22)[0]
                    if hit is None:hit=center+n*(5-x*x)
                    lift=.35+.26*(1-x*x)-.59*abs(x)**5-.56*(1-a)**6
                    vs.append(hit+n*lift)
                    uv.append((i/10,a))
                    if j and i:
                        k=len(vs)-1
                        fs.append((k-12,k-11,k,k-1))
            layers[title]=vs
        nail=surface(name+" nail","Nail",layers['Basis'],fs,uv,add)
        shape(nail,layers)

def cuff(env):
    add=env["rename"]
    # Fitted poplin, rolled seams, fabric gathering behind the band, button.
    def ring(a,y,offset=0):
        billow=ease(47,73,y)
        crease=sin(7*a+.033*y)+.35*sin(11*a-.05*y)
        rx=28+billow*(7.4+.047*y+2.7*crease)+offset
        rz=24+billow*(5+.045*y+2.3*crease)+offset
        return hand((rx*cos(a)+.045*y, -y-2.7*sin(a),rz*sin(a)-3+.02*y))
    def fabric(label,mat,rows):
        vs=[];fs=[];uv=[]
        for j,(y,h) in enumerate(rows):
            for i in range(65):
                vs.append(ring(i*pi/32,y,h))
                uv.append((i/32,y*.012))
                if i and j:
                    k=len(vs)-1
                    fs.append((k-66,k-65,k,k-1))
        surface(label,mat,vs,fs,uv,add)
    fabric("Elena gathered sleeve","Bordeaux",[(43,-1),(46,0),(50,1),(57,2),(65,2),(75,1),(88,-1),(109,2),(140,0),(180,1),(225,0),(285,0),(350,0)])
    fabric("Turned cuff","Bordeaux",[(15,-5),(13,-1),(13.2,0),(14,1.3),(16,1.6),(43,2),(46,2),(47,1),(47,-1)])
    for i,y in enumerate((16,44)):
        fabric("Felled edge "+str(i),"Seam",[(y-.5,1.55+i*.4),(y,2.1+i*.4),(y+.5,1.55+i*.4)])
    ang=1.22
    p=ring(ang,30,3)
    normal=palm@V((cos(ang),0,sin(ang)))
    def disc(name,mat,c,r,h):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12)
        part=bpy.context.object
        rot=V((0,0,1)).rotation_difference(normal)
        for v in part.data.vertices:
            x,y,z=v.co
            v.co=export_point(c+rot@V((x*r,y*r,z*h)))
        for f in part.data.polygons:f.use_smooth=True
        add(part,name,mat)
    disc("Cuff button","Horn",p,4.6,1.6)
    for i,sign in enumerate([-1,1]):
        disc("Button stitch "+str(i),"Seam",p+normal*1.52+ahead*sign*1.12,.52,.33)
