"""Generate the detailed, grounded IronChildBed in the Stage04 coordinate system.
Blender 4.3: blender -b --python build.py -- <output dir>
All upholstery is a closed custom mesh with shaped padding and seam piping.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector, Matrix
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[]; F=[]; uv=[]; smooth=[]
# Original divan bounds from reimport, XY floor with +Y as front.
old_min=(-.48,-.9576,0.0); old_max=(.48,.9576,.925)
def rounded_loop(w,d,r,detail=3,along=4):
    hx,hy=w/2,d/2;r=min(r,hx*.8,hy*.8)
    centers=[(hx-r,hy-r),(-hx+r,hy-r),(-hx+r,-hy+r),(hx-r,-hy+r)]
    out=[]
    for i,(cx,cy) in enumerate(centers):
        a0=i*pi/2
        for k in range(detail+1):
            a=a0+pi/2*k/detail
            out.append((cx+r*cos(a),cy+r*sin(a)))
        ncx,ncy=centers[(i+1)%4]
        ex,ey=out[-1]; nx,ny=ncx+r*cos(a0+pi/2),ncy+r*sin(a0+pi/2)
        for k in range(1,along):
            t=k/along;out.append((ex*(1-t)+nx*t,ey*(1-t)+ny*t))
    return out
def transform(p,center,lean):
    x,y,z=p; a=math.radians(lean)
    return (center[0]+x,center[1]+y*cos(a)-z*sin(a),center[2]+y*sin(a)+z*cos(a))
def uvatlas(vals, tile):
    # 7px gutter ensures mip filtering does not sample the neighbouring tile.
    return [((tile%2+(.02+.96*u))*.5,(tile//2+(.02+.96*v))*.5) for u,v in vals]
def append_mesh(vertices, faces, tile, do_smooth=True, texspace=None):
    """UV islands per dominant planar face on the component in local coordinates."""
    start=len(V);V.extend(vertices)
    coords=texspace if texspace is not None else vertices
    mn=[min(p[i] for p in coords) for i in range(3)];mx=[max(p[i] for p in coords) for i in range(3)]
    sz=[max(.001,mx[i]-mn[i]) for i in range(3)]
    for face in faces:
        F.append(tuple(start+i for i in face));smooth.append(do_smooth)
        pts=[Vector(coords[i]) for i in face]
        norm=(pts[1]-pts[0]).cross(pts[2]-pts[0])
        k=max(range(3),key=lambda j:abs(norm[j]))
        if k==2:a,b=0,1
        elif k==1:a,b=0,2
        else:a,b=1,2
        if tile in (2,3) and sz[b]>sz[a]*1.15: a,b=b,a
        uv.append(uvatlas([((coords[i][a]-mn[a])/sz[a],(coords[i][b]-mn[b])/sz[b]) for i in face],tile))
def tube(points,radius,tile=2,sides=6,center=(0,0,0),lean=0):
    """Continuous closed piping stitched along the cushion's perimeter."""
    p=[Vector(x) for x in points];n=len(p);verts=[]
    for i,pt in enumerate(p):
        tangent=(p[(i+1)%n]-p[(i-1)%n]).normalized()
        up=Vector((0,0,1));side=tangent.cross(up).normalized()
        for k in range(sides):
            a=2*pi*k/sides;v=pt+radius*(cos(a)*side+sin(a)*up)
            verts.append(tuple(v))
    faces=[]
    for i in range(n):
        for k in range(sides):
            a=i*sides+k;b=((i+1)%n)*sides+k;c=((i+1)%n)*sides+(k+1)%sides;d=i*sides+(k+1)%sides
            faces.append((a,b,c,d))
    append_mesh([transform(v,center,lean) for v in verts],faces,tile,True,verts)
def cushion(w,d,h,center,r,style=0,sag=0,lean=0,seam=False,pucker=0,topflat=False):
    """A sewn rectangular foam pad: rounded sidewall, nested top rings and weight depression.
    style: atlas tile index; wood uses the same continuous bevelled topology with sag=0.
    """
    loop=rounded_loop(w,d,r,detail=2 if style==2 else 3,along=1 if style==2 else 4); n=len(loop)
    # Ring profile is a tailored bulging silhouette, not a Unity primitive.
    profile=[(.79,-.49),(.93,-.46),(.985,-.34),(1.0,-.08),(1.,.11),(.985,.31),(.94,.43),(.82,.485),(.57,.50),(.28,.50),(.075,.50)]
    if style==2:
        profile=[(.87,-.5),(1.,-.24),(1.,.24),(.87,.5)]
    elif not seam:
        profile=[(.86,-.50),(.97,-.45),(1,-.28),(1,.28),(.97,.45),(.87,.5),(.55,.50),(.18,.50)]
    verts=[]; faces=[]; rings=[]
    for idx,(s,zf) in enumerate(profile):
        ring=[]
        for i,(x,y) in enumerate(loop):
            # Smooth deformable top: real cushion depression; asymmetry is small enough to preserve fit.
            z=h*zf
            if zf>.32 and sag:
                depression=sag*(1-s*s)
                wrinkles=pucker*(sin(i*2*pi/7)+.33*sin(i*.91))*max(0,(s-.25))*max(0,(1.-abs(zf-.4)*6))
                z-=depression+wrinkles
                if style==0 and sag>.02: z-=.010*sin(i*1.41)*s*.75
            xx=x*s;yy=y*s
            ring.append((xx,yy,z))
            verts.append((xx,yy,z))
        rings.append(ring)
    for k in range(len(rings)-1):
        for i in range(n):
            j=(i+1)%n;faces.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    lo=len(verts);verts.append((0,0,-h*.5))
    hi=len(verts);verts.append((0,0,h*.5-sag))
    for i in range(n):
        j=(i+1)%n;faces.append((lo,j,i));faces.append(((len(rings)-1)*n+i,(len(rings)-1)*n+j,hi))
    append_mesh([transform(v,center,lean) for v in verts],faces,style,True,verts)
    if seam:
        # Piping follows the actual bulged edge just above midpoint.
        ring=rings[5]
        pts=[(x*1.014,y*1.014,z-.001) for x,y,z in ring]
        tube(pts,.0048,0,6,center,lean)
# Tube along a free open centerline; capped, no non-manifold cross-sections.
def rail(points, radii, tile=2, sides=12):
    pts=[Vector(p) for p in points]; verts=[]; faces=[]; n=len(pts)
    if isinstance(radii,(float,int)): radii=[radii]*n
    for i,p in enumerate(pts):
        tangent=(pts[min(n-1,i+1)]-pts[max(0,i-1)]).normalized()
        axis=Vector((0,1,0))
        if abs(axis.dot(tangent))>.97: axis=Vector((0,0,1))
        side=tangent.cross(axis).normalized(); up=side.cross(tangent).normalized()
        for k in range(sides):
            a=2*pi*k/sides; verts.append(tuple(p+radii[i]*(cos(a)*side+sin(a)*up)))
    for i in range(n-1):
        for k in range(sides):
            j=(k+1)%sides;faces.append((i*sides+k,i*sides+j,(i+1)*sides+j,(i+1)*sides+k))
    faces.append(tuple(reversed(range(sides))));faces.append(tuple(range((n-1)*sides,n*sides)))
    append_mesh(verts,faces,tile,True)
def post(x,y,top):
    # Old enamel iron posts: feet, sleeve at mattress rail, shoulder and brass turned finial.
    rail([(x,y,z) for z in (.0,.015,.045,.075,.29,.315,.35,.375,top-.10,top-.07)], [.027,.032,.030,.021,.022,.031,.031,.021,.021,.025])
    rail([(x,y,top+t) for t in (-.087,-.071,-.06,-.05,-.042,-.03,-.014,-.006,-.003,0)],
         [.026,.036,.035,.025,.018,.025,.034,.027,.014,.005],3)
# Tall head at negative Y; lower foot at positive Y. Maintain original 0.925m/0.61m relative shape.
for y,top,arch in [(-.9176,.925,.815),(.9176,.615,.512)]:
    for x in (-.444,.444):post(x,y,top)
    pts=[(x,y,arch+.066*cos(x/.444*pi/2)) for x in [(-.444+.888*k/16) for k in range(17)]]
    rail(pts,.019,2,12)
    rail([(-.444,y,.327),(.444,y,.327)],.018,2,12)
    # slender balusters with shaped shoulder sleeves and central swollen collars.
    for j in range(7):
        x=(j-3)*.108
        ztop=arch+.066*cos(x/.444*pi/2)
        rail([(x,y,.345),(x,y,.365),(x,y,.391),(x,y,(.391+ztop)/2-.025),(x,y,(.391+ztop)/2),(x,y,(.391+ztop)/2+.025),(x,y,ztop-.023),(x,y,ztop)],
             [.012,.014,.009,.009,.014,.009,.010,.012],2,10)
    # delicate weld tabs tie the curved rail into the four posts.
    for x in (-.444,.444):rail([(x,y,arch-.018),(x,y,arch+.018)],.027,3,10)
# Full-length iron sides with a rounded narrow rolled lip; load-bearing slats below mattress
for s in (-1,1):
    x=s*.427
    rail([(x,-.905,.335),(x,.905,.335)],.029,2)
    rail([(x,-.905,.377),(x,.905,.377)],.012,2)
for i in range(7):
    y=-.74+i*.245
    cushion(.851,.055,.033,(0,y,.344),.012,style=2)
# ticking mattress pad; recessed at the seams with soft rounded edges and fine stitch piping.
# mattress top 0.493m, quilt extends to at most 0.571m at centre of blanket.
cushion(.89,1.76,.144,(0,0,.421),.065,style=0,sag=.004,seam=False,pucker=.001)
# mattress piping is continuous, contrasting darker blue-grey ticking.
for z in (.367,.481):
    loop=rounded_loop(.875,1.745,.061,detail=4,along=5)
    tube([(x,y,z) for x,y in loop],.0032,1,6)
# Comforter sewn shell. Longitudinal shallow drapes, corner compression and ripples.
# A shaped shell with a near-flat central upper surface (hairbow and other legacy props rest here).
def quilt():
    nx=20; ny=25
    vs=[]; fs=[]
    def xyz(i,j,bottom=False):
        u=i/nx*2-1;v=j/ny*2-1
        # edge rolls gently taper blanket to mattress shape; slight asymmetry retains footprint.
        x=.448*u*(1-.025*abs(v)**10) + .006*sin(v*13)*abs(u)**8
        y=.233+.618*v + .014*sin(3*pi*u+.3)*(abs(v)**8) + .007*cos(6*pi*u)*abs(v)**9
        border=max(abs(u),abs(v));q=max(0,(border-.72)/.28)
        folds=(.012*sin(u*22+v*3)+.005*cos(u*39-v*7))*abs(u)**4
        puff=.007*cos(pi*u*4)**2*cos(pi*v*5)**2
        z=.565+puff*(1-q)-.052*q*q+folds+.003*sin(v*8)*abs(u)**2
        # Fold-back at the head-side seam: fabric doubles over into a soft diagonal roll.
        roll_center=-.82+.045*u+.018*sin(u*6)
        z+=.018*math.exp(-((v-roll_center)/.070)**2)*(1-.18*u)
        z+=.007*sin(v*18+u*5)*(abs(u)**7)*(1-abs(v)**3)
        # A legacy hairbow sits at central Y = +/- .17. Flat support under its exact footprint.
        support=max(0,min(1,(.34-abs(u))/.10))*max(0,min(1,(.76-abs(v))/.12))
        support=support*support*(3-2*support)
        z=z*(1-support)+.571*support
        return (x,y,.489-.007*q if bottom else z)
    for j in range(ny+1):
        for i in range(nx+1):vs.append(xyz(i,j,False))
    stride=nx+1; offset=(ny+1)*stride
    for j in range(ny):
      for i in range(nx):
        a=j*stride+i;b=a+1;c=b+stride;d=a+stride
        fs.append((a,b,c,d))
    edge=list(range(stride))+[j*stride+nx for j in range(1,ny+1)]+[ny*stride+i for i in range(nx-1,-1,-1)]+[j*stride for j in range(ny-1,0,-1)]
    for k in edge:vs.append(xyz(k%stride,k//stride,True))
    for i,a in enumerate(edge):
        j=(i+1)%len(edge);b=edge[j];fs.append((b,a,offset+i,offset+j))
    center=len(vs); vs.append((0,.233,.489))
    for i in range(len(edge)):fs.append((offset+(i+1)%len(edge),offset+i,center))
    append_mesh(vs,fs,1)
    # fine seam rolls along the quilt hem; sit at the real fabric silhouette on the edges.
    points=[(vs[k][0],vs[k][1],vs[k][2]-.009) for k in edge]
    tube(points,.0025,1,6)
quilt()
# Pillow is visibly used, not a stiff beveled cube, with a lightly dished centre.
cushion(.65,.326,.132,(-.018,-.628,.552),.073,style=0,sag=.040,seam=True,pucker=.004)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredIronChildBed_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredIronChildBed',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_IronChildBed');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'BedMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'BedAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'BedNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.65;mat.node_tree.links.new(ntex.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
mesh.materials.append(mat)
mesh.calc_loop_triangles()
assert all(t.area>=1e-12 for t in mesh.loop_triangles)
print('mesh',len(mesh.vertices),len(mesh.loop_triangles),'min area',min(t.area for t in mesh.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False, add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE',embed_textures=False)
