"""Blender 4.3 | original vintage domestic pleated floor lamp, legacy bounds preserved.
+Y is the cabinet front; top is level at z=1.780m shade top. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_PleatedFloorLamp');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'LampAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'LampSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
def roundrect(w,h,r,steps=6):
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
    return mesh(name,verts,f,tile,grain,False)
# Vintage domestic floor lamp. Original cream shade, aged brass stem and
# dark walnut foot, real pleated cloth silhouette and actual open shade.
# Layered, carved turned base with broad flat support at z=0.
def spun(name,profile,tile,center=(0,0),N=48,closed=False):
    v=[];f=[]
    for z,r in profile:
        for i in range(N):
            a=math.tau*i/N;v.append((center[0]+r*math.cos(a),center[1]+r*math.sin(a),z))
    for j in range(len(profile) if closed else len(profile)-1):
        k=(j+1)%len(profile)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    if not closed:f.extend([tuple(reversed(range(N))),tuple((len(profile)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
spun('felt-lined solid walnut foot',[(0,.207),(.003,.222),(.009,.232),(.015,.235),(.025,.235),(.030,.233)],6,N=40)
spun('turned walnut base shaping',[(.025,.232),(.029,.235),(.038,.235),(.044,.231),(.050,.224),(.057,.215),(.066,.193),(.073,.166),(.080,.136),(.087,.108),(.093,.084)],4,N=48)
# Real fine aged-brass beaded band and carved dark wooden reveal at edge.
spun('thin brass edge bead',[(.030,.233),(.032,.235),(.035,.235),(.037,.233),(.036,.230),(.031,.230)],3,N=48,closed=True)
spun('carved foot shoulder reveal',[(.052,.222),(.055,.218),(.057,.212),(.058,.209),(.057,.207),(.053,.215)],4,N=40,closed=True)
# Stamped center socket turns the slim stem cleanly out of the base.
spun('turned bottom brass stem socket',[(.086,.027),(.091,.030),(.097,.030),(.104,.028),(.111,.026),(.119,.029),(.126,.027),(.136,.023)],3,N=24)
# One continuous pole with shaped transitions, retaining the old .029m
# maximum radius along the visible upright. The restrained lathe detail
# improves silhouette without adding ornaments or altering the light.
spun('long aged brass turned upright',[(.122,.023),(.140,.025),(.156,.026),(.172,.023),(.230,.022),(.400,.022),(.415,.026),(.422,.028),(.429,.026),(.440,.022),(.605,.0215),(.850,.0215),(.995,.0215),(1.010,.026),(1.018,.028),(1.026,.026),(1.038,.023),(1.173,.023),(1.290,.024),(1.315,.026),(1.330,.029),(1.342,.028),(1.361,.024),(1.410,.024),(1.485,.025),(1.502,.027),(1.520,.027)],3,N=24)
# Two fine dark collars at the actual turned joints, no excessive repetitive rings.
for zz in [.421,1.017]:
    spun('patinated turned collar '+str(zz),[(zz-.005,.026),(zz-.002,.0287),(zz+.002,.0287),(zz+.005,.026),(zz+.003,.025),(zz-.003,.025)],5,N=24,closed=True)
# Socket and a softly shaped frosted glass bulb, visual-only. Existing room
# point lights stay as authored siblings; this is not a new emitter or light.
spun('dark ceramic lamp socket',[(1.475,.028),(1.486,.031),(1.499,.031),(1.510,.029),(1.523,.026),(1.530,.024)],5,N=24)
spun('subtle frosted warm bulb',[(1.521,.020),(1.537,.021),(1.554,.027),(1.570,.034),(1.592,.038),(1.615,.035),(1.631,.025),(1.639,.011),(1.641,.003)],7,N=28)
# Genuine pleated cloth wrapping with thin inner lining and attached rolled hems,
# both completely open at top and bottom. Radial crest never protrudes beyond
# the old 14-sided shade envelope; its original radius at each height is
# preserved at corresponding old vertices while soft fold valleys sit inside.
def tailored_shade():
    N=112;outer=[(1.370,.326,.008),(1.373,.330,.008),(1.381,.3318,.011),(1.388,.331,.013),(1.411,.337,.014),(1.480,.305,.012),(1.566,.266,.010),(1.650,.228,.008),(1.727,.192,.006),(1.760,.179,.0057),(1.772,.175,.0047),(1.780,.172,.0036)]
    v=[];f=[];nprof=len(outer)
    for inner in [False,True]:
        for z,r,depth in outer:
            for i in range(N):
                a=math.tau*i/N
                # 28 individually shaped folds, two per legacy side. Fold
                # crests align with old polygon vertices and valley depth
                # gently varies by panel, keeping fabric tactile.
                oldfacet=math.cos(math.pi/14)/math.cos((a%(math.tau/14))-math.pi/14)
                phi=(a*28)%math.tau
                pleat=(.5*(1-math.cos(phi)))**.70
                vary=1+.09*math.sin(a*7+.5)+.07*math.sin(a*11+(z-1.37)*8)
                rr=r*oldfacet-depth*pleat*vary-(.0032 if inner else 0)
                v.append((rr*math.cos(a),rr*math.sin(a),z))
    R=N*nprof
    for inner in [0,1]:
        base=inner*R
        for j in range(nprof-1):
            for i in range(N):
                a=base+j*N+i;b=base+j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    for j in [0,nprof-1]:
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,R+b,R+a))
    return mesh('tailored hollow pleated cloth shade',v,f,0,'z',True)
tailored_shade()
# Visible small upper ring within cloth, made of rolled aged brass wire.
spun('shade upper rolled support hoop',[(1.765,.164),(1.767,.167),(1.770,.167),(1.773,.164),(1.773,.161),(1.767,.161)],3,N=42,closed=True)
# Original bottom diffuser disc r=.28 at z1.372. Recreate it as real shaped
# warm lining with central aperture for stem, not a fully solid cap.
spun('shade lower inner diffuser annulus',[(1.372,.033),(1.372,.276),(1.374,.280),(1.379,.280),(1.381,.277),(1.381,.033)],2,N=48,closed=True)
spun('diffuser narrow brass retaining ring',[(1.376,.278),(1.378,.282),(1.381,.282),(1.385,.279),(1.382,.276),(1.378,.276)],3,N=48,closed=True)
# Real wire stays between shade hoop and socket. Static geometry only, with
# no emission, renderer/light changes, movement, or scripted switches.
def slim_rod(name,a,b,r,tile,N=8):
    a=Vector(a);b=Vector(b);t=(b-a).normalized();n=t.cross(Vector((0,0,1))).normalized();k=t.cross(n).normalized()
    v=[];f=[]
    for p,rr in [(a,r*.9),(a.lerp(b,.015),r),(a.lerp(b,.985),r),(b,r*.9)]:
        for i in range(N):
            q=math.tau*i/N;v.append(p+rr*(n*math.cos(q)+k*math.sin(q)))
    for j in range(3):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple(3*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
for i in range(3):
    a=math.tau*i/3+.26
    slim_rod('upper lampshade wire stay',(0,0,1.546),(.162*math.cos(a),.162*math.sin(a),1.770),.003,3)
    slim_rod('lower diffuser wire stay',(0,0,1.460),(.275*math.cos(a),.275*math.sin(a),1.381),.0025,3)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        if o.name=='tailored hollow pleated cloth shade':
            coords=[world[m.loops[k].vertex_index] for k in p.loop_indices]
            z=sum(q.z for q in coords)/len(coords);rad=Vector((sum(q.x for q in coords),sum(q.y for q in coords),0));rad.normalize()
            tt=1 if z<1.390 or z>1.760 else (0 if p.normal.dot(rad)>0 else 2)
            ax=(tt%4)*.25;ay=(1-tt//4)*.5
            angles=[(math.atan2(q.y,q.x)%math.tau)/math.tau for q in coords]
            if max(angles)-min(angles)>.5:angles=[1.0 if u<.5 else u for u in angles]
            for li,u,q in zip(p.loop_indices,angles,coords):uv.data[li].uv=(ax+.004+.242*u,ay+.008+.484*(q.z-1.37)/.41)
            continue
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_PleatedFloorLamp'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_PleatedFloorLamp'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.337000012398,-.328550457954,-3.82863625e-8];hi=[.337000012398,.328550934792,1.779999971390]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
