"""Original models for Childhood II: fractured mirror, photo slide, worn oilcloth and stripped plywood.
Blender coordinates are metres; floor XY, +Z up. Native Unity fit keeps the authored footprint.
The slide uses the game's own existing V4 Family Print.jpg.
"""
import bpy, math, sys, json
from pathlib import Path
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
src=Path(__file__).parent
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
project=src.parents[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(411)
H=512; W=H*4; N=H*2
x,y=np.meshgrid(np.linspace(0,1,H),np.linspace(0,1,H))
dust=rng.normal(0,.012,(H,H));edge=np.clip((np.maximum(abs(x-.5),abs(y-.5))-.31)*4.5,0,1)
atlas=np.ones((N,W,4),dtype=np.float32)
# Aged silvered glass: subtle silver oxidation at edges and soft polishing swirls, no fake scene reflections.
silver=np.array([.59,.66,.68])+(.025*np.sin(23*x+5*y)+dust-edge*.09)[...,None]
back=np.array([.18,.225,.23])+(.025*np.sin(x*77+y*17)+dust)[...,None]
card=np.array([.67,.57,.44])+(dust+.018*np.sin(x*98)-edge*.075)[...,None]
# The existing game-family portrait is used only inside the tiny slide opening.
photo=bpy.data.images.load(str(project/'Assets/_Game/Art/Textures/V4 Family Print.jpg'),check_existing=False)
# Preserve the actual wide family photo without stretching or cutting out family members.
# The slide's portrait-shaped opening is filled with a centered landscape transparency.
photo_h=round(H*(.128/.168)/(photo.size[0]/photo.size[1]))
photo.scale(H,photo_h);pix=np.array(photo.pixels[:],dtype=np.float32).reshape(photo_h,H,4)[:,:,:3]
lum=(pix[:,:,0]*.299+pix[:,:,1]*.587+pix[:,:,2]*.114)
color=.06+.48*(.62*pix+.38*lum[...,None])
color*=np.array([.88,.96,1.0])
film=np.broadcast_to(np.array([.075,.087,.10]),(H,H,3)).copy()
row=(H-photo_h)//2;film[row:row+photo_h,:,:]=color
film+=(dust*.35-edge*.018)[...,None]
# Dark teal checks, exposed pale fibres along the tear and dirty damp marks.
grid=.018*np.cos(x*2*pi*9)+.018*np.cos(y*2*pi*6)
weave=.009*np.cos(x*2*pi*149)+.009*np.sin(y*2*pi*156)
wet=.06*np.exp(-((x-.19)**2/.020+(y-.7)**2/.041))+.04*np.exp(-((x-.76)**2/.02+(y-.18)**2/.03))
cloth=np.array([.29,.40,.39])+(dust+grid+weave-wet-edge*.045)[...,None]
grain=.022*np.sin(x*230+3*np.sin(pi*y))+ .038*np.sin(x*17+2*np.sin(y*17))+dust
wood=np.array([.44,.32,.21])+grain[...,None]-edge[...,None]*.06
ply=np.array([.28,.19,.12])+(.035*np.cos(y*2*pi*14)+dust)[...,None]
metal=np.array([.31,.29,.26])+(dust+.02*np.sin(x*120+y*4))[...,None]
for i,t in enumerate((silver,back,card,film,cloth,wood,ply,metal)):
    atlas[(i//4)*H:(i//4+1)*H,(i%4)*H:(i%4+1)*H,:3]=np.clip(t,0,1)
im=bpy.data.images.new('Remnants atlas',width=W,height=N,alpha=True)
im.colorspace_settings.name='sRGB';im.pixels.foreach_set(atlas.ravel());im.filepath_raw=str(out/'Remnants_Albedo.png');im.file_format='PNG';im.save();im.pack()
def material(name,metal,rough):
    m=bpy.data.materials.new(name);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
    tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im;m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
materials={'Glass':material('FP_RemnantGlass',.57,.21),'Slide':material('FP_RemnantSlide',.06,.53),'Cloth':material('FP_RemnantOilcloth',0,.71),'Wood':material('FP_RemnantWood',.03,.76)}
def uv_tile(u,v,t):return ((t%4+(.025+.95*u))/4,(t//4+(.025+.95*v))/2)
def mesh(name,vs,fs,tiles,mat,uvs=None,smooth=False):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update()
    o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(materials[mat])
    uv=me.uv_layers.new(name='UVMap');points=np.array(vs);mn=points.min(axis=0);size=np.maximum(points.max(axis=0)-mn,1e-7)
    if isinstance(tiles,int):tiles=[tiles]*len(fs)
    for p in me.polygons:
        p.use_smooth=smooth
        a,b=[j for j in range(3) if j!=max(range(3),key=lambda j:abs(p.normal[j]))]
        for li in p.loop_indices:
            i=me.loops[li].vertex_index
            u,v=uvs[i] if uvs is not None else ((vs[i][a]-mn[a])/size[a],(vs[i][b]-mn[b])/size[b])
            uv.data[li].uv=uv_tile(u,v,tiles[p.index])
    return o
def prism(name,poly,lo,hi,top,side,mat,vertical=False):
    # Flat true cut edges; the top and the silvered backing are distinct surfaces.
    n=len(poly);vs=[]
    for z in (lo,hi):
        for x,y in poly:vs.append((x,z,y) if vertical else (x,y,z))
    fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    return mesh(name,vs,fs,[side,top]+[side]*n,mat)
def rod(name,pts,r,tile,mat,sides=8):
    pts=[Vector(p) for p in pts];vs=[];faces=[]
    for i,p in enumerate(pts):
        tangent=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        axis=Vector((0,0,1)) if abs(tangent.z)<.96 else Vector((0,1,0))
        u=tangent.cross(axis).normalized();v=tangent.cross(u).normalized()
        for k in range(sides):
            ang=2*pi*k/sides;vs.append(tuple(p+r*(u*cos(ang)+v*sin(ang))))
    for i in range(len(pts)-1):
        for k in range(sides):
            j=(k+1)%sides;faces.append((i*sides+k,i*sides+j,(i+1)*sides+j,(i+1)*sides+k))
    faces.append(tuple(reversed(range(sides))));faces.append(tuple(range((len(pts)-1)*sides,len(pts)*sides)))
    return mesh(name,vs,faces,tile,mat,smooth=True)
def finish(name,nominal,kind):
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1:bpy.ops.object.join()
    o=bpy.context.object;o.name=name;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    for p in o.data.polygons:p.material_index=0
    while len(o.data.materials)>1:o.data.materials.pop(index=len(o.data.materials)-1)
    o.data.calc_loop_triangles();V=np.array([tuple(v.co) for v in o.data.vertices])
    row=dict(name=name,kind=kind,nominal=nominal,verts=len(V),triangles=len(o.data.loop_triangles),minimum=V.min(axis=0).tolist(),maximum=V.max(axis=0).tolist(),uv_ok=len(o.data.uv_layers)==1)
    bpy.ops.wm.save_as_mainfile(filepath=str(src/(name+'.blend')))
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,add_leaf_bones=False,path_mode='RELATIVE',embed_textures=False)
    for o in list(bpy.context.scene.objects):bpy.data.objects.remove(o,do_unlink=True)
    return row
rows=[]
# Two genuinely distinct razor-cut mirror fragments. Low to ground with a thin backing and beveled glass lip.
for name,poly in [('MirrorShardA',[(-.215,.024),(-.132,-.165),(.025,-.104),(.205,-.158),(.106,.021),(.178,.128),(-.045,.165),(-.084,.078)]),('MirrorShardB',[(-.20,-.126),(-.037,-.162),(.092,-.088),(.215,-.04),(.106,.161),(-.020,.103),(-.132,.165),(-.085,.024)])]:
    prism('Dark silver backing',poly,-.010,-.005,1,1,'Glass')
    center=np.array(poly).mean(axis=0);inner=[tuple(center+(np.array(p)-center)*.973) for p in poly]
    n=len(poly);vs=[(x,y,-.005) for x,y in poly]+[(x,y,.006) for x,y in poly]+[(x,y,.009) for x,y in inner]
    fs=[tuple(reversed(range(n))),tuple(range(2*n,3*n))]
    fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    fs.extend((i+n,(i+1)%n+n,(i+1)%n+2*n,i+2*n) for i in range(n))
    mesh('Fractured silvered glass',vs,fs,[1,0]+[1]*n+[0]*n,'Glass')
    # One very fine anchored hairline crack, not a stand-in for the actual fragment edges.
    a=Vector((*poly[1],.0096));b=Vector((*poly[2],.0096));c=Vector((0.5*(a.x+b.x),0.5*(a.y+b.y),.0096))
    rod('Fine fracture',[(*c,),(.010,-.012,.0096),(.042,.025,.0096)],.0010,1,'Glass',5)
    rows.append(finish(name,[.43,.04,.33],'Glass'))
# A battered 35mm mount, real open ring and dark family-image transparency.
outer=[(-.095,-.112),(-.086,-.125),(.072,-.125),(.095,-.101),(.095,.111),(.081,.125),(-.077,.125),(-.095,.108)]
inner=[(-.064,-.074),(-.052,-.084),(.052,-.084),(.064,-.074),(.064,.074),(.052,.084),(-.052,.084),(-.064,.074)]
n=8;vs=[];f=[];tiles=[]
for z in (-.006,.005):
    vs.extend((x,y,z) for x,y in outer+inner)
for i in range(n):
    j=(i+1)%n
    f.extend([(i,j,j+n,i+n),(i+2*n,i+n+2*n,j+n+2*n,j+2*n),(i,j,j+2*n,i+2*n),(i+n,j+n,j+n+2*n,i+n+2*n)])
    tiles.extend([2,2,2,2])
mesh('Paper photo mount with chipped corners',vs,f,tiles,'Slide')
prism('Actual family-photo negative',inner,-.003,.003,3,3,'Slide')
rod('Torn edge of mount',[(-.072,.125,.005),(-.063,.115,.005),(-.053,.125,.005)],.0018,6,'Slide',6)
rod('Hairline film crease',[(-.053,-.08,.0033),(-.013,-.009,.0033),(.04,.04,.0033)],.0008,1,'Slide',5)
rows.append(finish('BrokenFamilySlide',[.19,.03,.25],'Slide'))
# Torn oilcloth, broad waves, drooping corners, frayed real geometry.
nx,ny=32,22;vs=[];uv=[]
for side in (-1,1):
    for j in range(ny+1):
        v=j/ny
        for i in range(nx+1):
            u=i/nx
            xx=(u-.5)*.98+(.022*sin(v*13)+.012*sin(v*31))*(abs(u-.5)*2)**2
            yy=(v-.5)*.57+(.021*sin(u*13)+.012*sin(u*28))*(abs(v-.5)*2)**2
            z=-.021+.006*sin(pi*u)*sin(pi*v)+.013*abs(sin(u*9+v*5))*sin(pi*u)*sin(pi*v)
            z+=.049*np.exp(-((u-.92)**2/.012+(v-.93)**2/.016))+.024*np.exp(-((u-.05)**2/.018+(v-.08)**2/.018))
            vs.append((xx,yy,z+side*.0012));uv.append((u,v))
count=(nx+1)*(ny+1);fs=[]
for side in range(2):
    for j in range(ny):
        for i in range(nx):
            a=side*count+j*(nx+1)+i;face=(a,a+1,a+nx+2,a+nx+1);fs.append(face if side else tuple(reversed(face)))
edgeidx=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+[ny*(nx+1)+i for i in range(nx-1,-1,-1)]+[j*(nx+1) for j in range(ny-1,0,-1)]
for k,i in enumerate(edgeidx):
    j=edgeidx[(k+1)%len(edgeidx)];fs.append((i,j,count+j,count+i))
mesh('Worn blue-green oilcloth',vs,fs,4,'Cloth',uv,smooth=True)
for k,i in enumerate(edgeidx[::4]):
    if k%3==0:continue
    pt=Vector(vs[count+i]);direction=Vector((pt.x,pt.y,0)).normalized();end=pt+direction*(.012+.006*sin(k*1.6));end.z=max(-.022,end.z-.003)
    rod('Exposed torn thread',[tuple(pt),tuple((pt+end)*.5+Vector((0,0,.002))),tuple(end)],.0009,4,'Cloth',5)
rows.append(finish('TornOilcloth',[.98,.017,.57],'Cloth'))
# Two stripped mirror-back boards with layered damaged wood grain, split ends and edge splinters.
for idx in (0,1):
    sign=(-1 if idx else 1);p=[(-.16,-.90),(.14,-.90),(.16,-.67),(.133,-.35),(.16,-.09),(.15,.55),(.12,.85),(.08,.825),(.035,.875),(-.025,.84),(-.082,.88),(-.137,.84),(-.16,.60),(-.145,.24),(-.16,-.20)]
    p=[(x*sign,z) for x,z in p]
    # board leans slightly toward wall, keeping the lowest edge exactly at floor.
    n=len(p);vs=[(x,depth+.045*(z+.90)/1.78,z) for depth in (-.052,.049) for x,z in p]
    fs=[tuple(reversed(range(n))),tuple(range(n,2*n))];fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    mesh('Delaminated mirror backing',vs,fs,[6,5]+[6]*n,'Wood')
    # Sparse splinters attached to real grain break, narrow triangular strips.
    for i in range(4):
        x=sign*(-.12+i*.07);z=.70+.027*sin(i+idx);prism('Riven top veneer',[(x-.012,z-.02),(x+.012,z-.03),(x+.006,z+.14+.025*sin(i+idx))],.075,.088,5,6,'Wood',True)
    for x,z in [(-.075,.63),(.079,-.56)]:
        rod('Old brad head',[(x,.080+.045*(z+.9)/1.78,z),(x,.086+.045*(z+.9)/1.78,z)],.007,7,'Wood',9)
    rows.append(finish('StrippedMirrorBackboard'+('A' if idx==0 else 'B'),[.32,1.73,.12],'Wood'))
(src/'model-audit.json').write_text(json.dumps(rows,indent=2)+'\n')
print('FP_REMNANTS_GENERATED',rows)
