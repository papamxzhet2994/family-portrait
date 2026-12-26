"""Blender 4.3: tactile braided household rag rug; integral low-profile shell.
Geometry provides rounded joined braids, slight compression/waviness, and
a thinner overcast border. Fine fiber pattern lives in a painted atlas."""
import bpy,bmesh,math,sys
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ma=bpy.data.materials.new('FPR_BraidedRoundMat');ma.use_nodes=True
n=ma.node_tree.nodes;l=ma.node_tree.links;p=n.get('Principled BSDF')
tex=n.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'MatAlbedo.png'));l.new(tex.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'MatSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs[0],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
normal=n.new('ShaderNodeTexImage');normal.image=bpy.data.images.load(str(out/'MatNormal.png'));normal.image.colorspace_settings.name='Non-Color'
norm=n.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=1;l.new(normal.outputs['Color'],norm.inputs['Color']);l.new(norm.outputs['Normal'],p.inputs['Normal'])
# Original outer disk is 22-sided. Preserve its exact envelope including
# cardinal bounds; the denser shell follows a softened internal contour.
N=88;ROWS=15;R=.645
def edge(a):
    w=math.tau/22; q=(a+w/2)%w-w/2
    # radial ray / polygon boundary (vertices at multiples of w)
    q=abs(q)
    return R*math.cos(w/2)/math.cos(w/2-q)
def radius(t,a):
    # Slight tension variation inside the braid seam, fades away at outer rim.
    return t*(R+(edge(a)-R)*t**10)+.0023*math.sin(5*a+.8)*math.sin(math.pi*t)+.0018*math.sin(9*a-.5)*math.sin(math.pi*t)**2
v=[];f=[];uv_coords=[]
def ring(t,zfun):
    for k in range(N):
        a=math.tau*k/N;r=radius(t,a);x=r*math.cos(a);y=r*math.sin(a);z=zfun(a)
        v.append((x,y,z));uv_coords.append((.5+.486*x/R,.5+.486*y/R))
# Top: broad coils, densely sewn into one textile instead of separate polygon blocks.
# Groove, shoulder, broad crown, shoulder; outer bound remains low.
for j in range(ROWS*4+1):
    t=j/(ROWS*4) if j else .004
    band=t*ROWS;phase=band%1
    ridge=math.sin(math.pi*phase)**.72
    def top(a, t=t,ridge=ridge,band=band):
        row=int(band);reps=max(6,int(math.tau*R*max(t,.025)/.037))
        bend=.0009*math.sin(3*a+row*.7)*math.sin(math.pi*t)
        zipr=.00013*math.cos(min(reps,36)*a+row*.8)*ridge
        # The central first braid is curled over at its woven start, retaining
        # the 42.07 mm old peak; main textile is kept below 25mm toy support.
        start=.0191*math.exp(-((t-.033333)/.019)**2)*(.72+.28*math.cos(a))**2
        # Broad localized thick fold from braided cloth compressed unevenly.
        # Existing toy variant slot: local support cluster x=-.54..-.28,
        # y=-.33..-.09. Keep nearby rabbit & blocks low and edge level.
        r=radius(t,a);x=r*math.cos(a);y=r*math.sin(a)
        edge_fall=max(0,min(1,(.645-r)/.045))
        edge_fall=edge_fall*edge_fall*(3-2*edge_fall)
        fold=.0135*math.exp(-((x+.425)/.172)**4-((y+.207)/.155)**4)*edge_fall
        return .0073 + .0161*ridge + bend+zipr+start+fold
    ring(t,top)
# Low overcast rolled outer lip, bevelled underside, continuous flat support.
ring(1.0,lambda a:.006)
ring(.996,lambda a:0)
toprings=ROWS*4+1
for j in range(toprings+1):
    for k in range(N):
        a=j*N+k;b=j*N+(k+1)%N;f.append((a,b,b+N,a+N))
# Tiny top-centre and underside fans; no zero-area coincident points.
c=len(v);v.append((0,0,.013));uv_coords.append((.5,.5))
for k in range(N):f.append((c,k,(k+1)%N))
d=len(v);v.append((0,0,0));uv_coords.append((.5,.5))
for k in range(N):f.append((d,(toprings+1)*N+(k+1)%N,(toprings+1)*N+k))
lo=[-.6449999809265137,-.6384348273277283,-9.998267813671191e-08];hi=[.6449999809265137,.6384348273277283,.0420701690018177]
# Fit extrema exactly without moving the base/centre. Top maximum differs
# only around the curled start; scaling z conserves the original envelope.
mins=[min(p[k] for p in v) for k in range(3)];maxs=[max(p[k] for p in v) for k in range(3)]
v=[tuple(lo[k]+(p[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k]) for k in range(3)) for p in v]
m=bpy.data.meshes.new('FP_BraidedRoundMat');m.from_pydata(v,[],f);m.update()
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
o=bpy.data.objects.new('FP_BraidedRoundMat',m);bpy.context.collection.objects.link(o);o.data.materials.append(ma)
uv=m.uv_layers.new(name='SurfaceUV')
for poly in m.polygons:
    poly.use_smooth=True
    for ix in poly.loop_indices:
        vertex=m.vertices[m.loops[ix].vertex_index]
        uv.data[ix].uv=(.5+.486*vertex.co.x/R,.5+.486*vertex.co.y/R)
bpy.context.view_layer.objects.active=o;o.select_set(True)
mod=o.modifiers.new('render ready triangulation','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=mod.name)
m.calc_loop_triangles();print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles));assert min(t.area for t in m.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
