"""Blender 4.3 | original vintage domestic stamped tin toy robot, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.3795m crown. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_Satchel');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'SatchelAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'SatchelSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,name,tile,grain='x'):
    o.name=name;o.data.materials.clear();o.data.materials.append(mat);parts.append((o,tile,grain));return o
def mesh(name,verts,faces,tile,grain='x',smooth=False):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
    for p in m.polygons:p.use_smooth=smooth and len(p.vertices)==4
    return finish(o,name,tile,grain)
def box(name,loc,dimensions,tile,grain='x',bevel=.004,segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('cut and softened edges','BEVEL');mod.width=bevel;mod.segments=segments;mod.limit_method='ANGLE';mod.affect='EDGES'
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('weighted varnished panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,name,tile,grain)
def roundrect(w,h,r,steps=5):
    pts=[];r=min(r,w/2-.0001,h/2-.0001)
    for sx,sy,a0 in [(1,1,0),(-1,1,math.pi/2),(-1,-1,math.pi),(1,-1,3*math.pi/2)]:
        cx=sx*(w/2-r);cy=sy*(h/2-r)
        for i in range(steps+1):
            a=a0+(math.pi/2)*i/steps;pts.append((cx+r*math.cos(a),cy+r*math.sin(a)))
    return pts
def molding(name,center,profiles,tile,axis='z',grain='x',steps=5,arch=False):
    # profiles are (depth along axis, width, second extent, corner radius)
    # axis=z for tabletop and feet collars, axis=y for door & drawers, axis=x for side panels.
    verts=[];f=[]
    for dep,w,h,r in profiles:
        for u,v in roundrect(w,h,r,steps):
            # mild arch in the upper shoulder of the tall door panel; still entirely inside door.
            if arch and v>0: v -= .023*((u/(w/2))**2)*(v/(h/2))**3
            if axis=='z':pos=(u,v,dep)
            elif axis=='y':pos=(u,dep,v)
            else:pos=(dep,u,v)
            verts.append(tuple(center[i]+pos[i] for i in range(3)))
    ring=len(verts)//len(profiles)
    for j in range(len(profiles)-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring; f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple((len(profiles)-1)*ring+i for i in range(ring))])
    return mesh(name,verts,f,tile,grain,True)
# Full-grain leather main case: generously rounded bottom, bulged gusset,
# pinched upper shoulder and separately cut overfold flap.
molding('flat stitched leather sole',(0,-.001,0),[(0,.287,.102,.018),(.004,.309,.116,.021),(.009,.322,.124,.022),(.016,.327,.127,.024)],1,'z','x',steps=8)
molding('supple loaded satchel body',(0,-.002,0),[(.012,.326,.127,.027),(.024,.331,.132,.029),(.05,.330,.132,.030),(.09,.328,.130,.029),(.16,.322,.126,.027),(.205,.318,.119,.024),(.232,.309,.110,.023),(.25,.292,.098,.021),(.26,.26,.074,.019)],0,'z','z',steps=8)
# Folded side gussets, low relief creases and rounded scarf seams.
for s in [-1,1]:
    molding('recessed side gusset',(s*.151,-.002,.126),[(-.010,.087,.194,.020),(.004*s,.100,.208,.022),(.010*s,.089,.200,.019)],2,'x','z',steps=7)
# Stitch/draw seam from sampled smooth profiles. Sweep a rectangular
# cross section in any plane, giving real rolled edge and folded leather.
def tube(name,points,r,tile,N=8,depth=None):
    v=[];f=[];pts=[Vector(p) for p in points];depth=depth or r
    for i,p in enumerate(pts):
        tangent=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        n=tangent.cross(Vector((0,1,0)))
        if n.length<.05:n=tangent.cross(Vector((0,0,1)))
        n.normalize();k=tangent.cross(n)
        for j in range(N):
            a=math.tau*j/N;v.append(p+n*r*math.cos(a)+k*depth*math.sin(a))
    for j in range(len(pts)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(pts)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
# Front lower leather panel: rounded bottom corners, independently curved surface.
molding('lower front stitched panel',(0,.058,.116),[(-.008,.290,.192,.023),(.005,.305,.199,.027),(.012,.300,.195,.026),(.015,.291,.186,.025)],0,'y','z',steps=8)
# Continuous fold: a broad broad rectangle sampled across both x sides,
# bends around the top/back to front lower edge with a natural asymmetric sag.
def flap():
    rows=[(-.053,.246,.270),(-.044,.268,.286),(-.022,.272,.302),(.008,.271,.306),(.035,.262,.312),(.063,.251,.316),(.081,.229,.316),(.087,.207,.316),(.092,.174,.307),(.091,.136,.303),(.089,.087,.293),(.087,.071,.276)]
    v=[];f=[];N=17
    for layer in [0,1]:
        for y,z,w in rows:
            for i in range(N):
                t=2*i/(N-1)-1
                edge=abs(t)**3
                v.append((t*w/2,y-.003*edge-.002*layer,z-.003*edge+.0015*math.sin(t*5)+.002*layer))
    M=len(rows)*N
    for layer in [0,1]:
        for j in range(len(rows)-1):
            for i in range(N-1):
                a=layer*M+j*N+i;f.append((a,a+1,a+1+N,a+N))
    border=list(range(N))+[j*N+N-1 for j in range(1,len(rows))]+list(range(M-2,M-N-1,-1))+[j*N for j in range(len(rows)-2,0,-1)]
    for i,a in enumerate(border):
        b=border[(i+1)%len(border)];f.append((a,b,b+M,a+M))
    mesh('broad curved fold-over flap',v,f,3,'z',True)
    # Continuous hand-stitched welt along flap sides and hem.
    for sign in [-1,1]:
        pts=[(sign*w/2,y-.003,z-.003+.0015*math.sin(sign*5)) for y,z,w in rows]
        tube('rolled flap side binding',pts,.0019,1)
    y,z,w=rows[-1]
    tube('rolled front flap hem',[(w/2*(i/16*2-1),y-.003*abs(i/8-1)**3,z-.003*abs(i/8-1)**3+.0015*math.sin((i/8-1)*5)) for i in range(17)],.0024,1)
flap()
# Strong carrying grip following the original rear-offset arch; true hole
# under padded curved leather handle and separate sewn mounting tabs.
for s in [-1,1]:
    molding('stitched handle mounting tab',(s*.068,-.025,.271),[(-.004,.033,.036,.008),(.004,.033,.036,.008),(.007,.027,.030,.007)],7,'z','x',steps=5)
pts=[(.072*math.cos(math.pi*i/32),-.0275,.273+.039*math.sin(math.pi*i/32)) for i in range(33)]
tube('thick arched leather carry handle',pts,.0095,7,N=12,depth=.009)
# Two straps run down the visible front. Each has a solid brass open
# frame, tongue and keeper. No floating trim.
for s in [-1,1]:
    x=s*.080
    molding('soft hanging leather strap',(x,.092,.146),[(-.006,.030,.148,.005),(.003,.030,.148,.005),(.008,.028,.147,.005)],1,'y','z',steps=5)
    molding('strap fastening keeper',(x,.099,.122),[(-.002,.035,.012,.003),(.004,.035,.012,.003)],2,'y','x',steps=4)
    # Real metal frame: four connected bars with rounded corners.
    for dx in [-.016,.016]:
        box('brass buckle vertical bar',(x+dx,.108,.090),(.005,.009,.028),4,'z',.0014,3)
    for dz in [-.012,.012]:
        box('brass buckle bridge',(x,.108,.090+dz),(.029,.009,.005),4,'x',.0014,3)
    box('brass buckle tongue',(x,.110,.092),(.003,.004,.021),4,'z',.001,2)
    for z in [.142,.158,.174,.190]:
        molding('dark punched adjustment hole',(x,.100,z),[(0,.004,.004,.0018),(.0008,.004,.004,.0018)],5,'y','z',steps=4)
# Restrained seams and stitching on the lower face and perimeter.  Stitches
# are unevenly spaced physical cord segments, not bright embossed decoration.
for j in range(30):
    x=-.133+j*.0092
    z=.030+.008*(abs(x)/.135)**4
    box('lower front seam stitch',(x,.071,z),(.0045,.0018,.0018),6,'x',.0005,1)
for s in [-1,1]:
    for j in range(17):
        z=.045+j*.0085
        box('vertical front seam stitch',(s*.140,.068,z),(.0017,.0018,.0042),6,'z',.0005,1)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.004+.242*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_Satchel'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_Satchel'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.1655,-.068,-8.41974046e-9];hi=[.1655,.1125,.32124099135]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
