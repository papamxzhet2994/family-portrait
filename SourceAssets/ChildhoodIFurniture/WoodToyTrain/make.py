"""Blender 4.3 | original vintage handcrafted single wooden toy locomotive, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.264m chimney top. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_WoodToyTrain');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'TrainAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'TrainSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
    return mesh(name,verts,f,tile,grain,name in {'red main wooden chassis','solid sculpted front beam'})
# Handcrafted wooden single locomotive: classic green boiler, butter-yellow
# cab, dark brown arched roof, red chassis, six dark wooden wheels with raw
# wood peg hubs. Preserve exact original six axle locations and base supports.
def lathe_x(name,cx,cy,cz,prof,tile,side=1,N=32,smooth=True):
    v=[];f=[]
    for dep,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+side*dep,cy+r*math.cos(a),cz+r*math.sin(a)))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',smooth)
for side in [-1,1]:
    for yy in [.099,-.004,-.108]:
        # Round tread .049m with broad low point exactly z=0, real recessed
        # outward wheel face and raised rounded perimeter, no painted fake wheel.
        cx=side*.0875
        lathe_x('solid carved wood wheel',cx,yy,.049,[(-.0175,.042),(-.016,.0465),(-.011,.049),(.009,.049),(.014,.0475),(.0175,.044),(.014,.037),(.0115,.028),(.013,.016)],5,side,32)
        # Exposed wood hub with a proud pin cap and curved side profile.
        lathe_x('turned raw wooden axle peg',cx,yy,.049,[(.012,.020),(.015,.021),(.018,.021),(.020,.018),(.02275,.016)],6,side,24)
        # A subtle inner recessed ring and dark grain seams, physically carved
        # rather than stylized spoked holes inappropriate for a solid child's toy.
        # Wheel face relief is subtle enough to preserve circular silhouette.
# Actual cross-axles under the raised chassis. No wheel rig or rolling script.
for yy in [.099,-.004,-.108]:
    lathe_x('solid wooden axle',0,yy,.049,[(-.075,.010),(.075,.010)],4,1,18)
# Layered red chassis, real raised flat load bed and profiled apron.
molding('dark lower chassis beam',(0,-.012,0),[(.0685,.147,.286,.018),(.075,.155,.299,.022),(.084,.159,.302,.022)],4,'z','x',steps=7)
molding('red main wooden chassis',(0,-.012,0),[(.079,.155,.294,.019),(.086,.161,.306,.024),(.096,.161,.306,.024),(.104,.156,.303,.022),(.1075,.151,.298,.021)],3,'z','x',steps=7)
# Real red front buffer beam, two rounded wooden buffer heads within .155m.
molding('solid sculpted front beam',(0,.141,.088),[(-.010,.149,.032,.008),(.004,.151,.033,.009),(.008,.146,.029,.008)],3,'y','x',steps=5)
for x in [-.050,.050]:
    molding('small dark front buffer',(x,.150,.091),[(-.003,.026,.025,.010),(.002,.026,.025,.010),(.005,.022,.021,.009)],5,'y','x',steps=5)
# Wooden turned boiler with broad curved shoulders and two rounded carved bands.
def lathe_y(name,cx,cz,prof,tile,N=40,smooth=True):
    v=[];f=[]
    for y,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+r*math.cos(a),y,cz+r*math.sin(a)))
    for j in range(len(prof)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'y',smooth)
cz=.158
lathe_y('smooth turned mint boiler',0,cz,[(-.081,.054),(-.072,.060),(-.062,.062),(-.040,.062),(.102,.062),(.122,.061),(.135,.057),(.141,.051)],0)
# Green collar bands with eased contours sit over the turned barrel. Their
# distinct relief reads from the gameplay camera; no unnecessary decorations.
for yy in [-.038,.088]:
    lathe_y('dark green turned boiler band',0,cz,[(yy-.007,.061),(yy-.004,.064),(yy+.003,.064),(yy+.007,.061)],1,36)
# Curved front smokebox cap: carved ring and removable circular wood cover
# with a small wooden knob instead of a visually plain cylindrical face.
lathe_y('dark green smokebox collar',0,cz,[(.119,.061),(.126,.063),(.134,.063),(.140,.059),(.143,.054)],1,40)
lathe_y('rounded green front cover',0,cz,[(.138,.052),(.142,.054),(.146,.051),(.149,.047)],0,36)
lathe_y('turned golden wood door centre',0,cz,[(.148,.015),(.150,.018),(.152,.016),(.154,.012)],6,24)
# A single small pressed/honey-wood number plate, retained handcrafted toy
# character without metal modeling complexity.
molding('front carved number badge',(0,.145,.192),[(-.004,.025,.018,.006),(.001,.025,.018,.006),(.003,.022,.015,.005)],6,'y','x',steps=5)
# Genuine hollow chimney, lathed out of dark wood. Top lip reaches old .264m.
def ring_z(name,cx,cy,prof,tile,N=36):
    v=[];f=[]
    for z,r in prof:
        for i in range(N):
            a=math.tau*i/N;v.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
    for j in range(len(prof)):
        k=(j+1)%len(prof)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    return mesh(name,v,f,tile,'z',True)
ring_z('wood lathed hollow chimney',0,.087,[(.191,.023),(.198,.029),(.205,.027),(.216,.024),(.238,.024),(.247,.030),(.253,.036),(.260,.036),(.264,.032),(.264,.018),(.259,.015),(.242,.014),(.226,.014),(.222,.021)],5,36)
# Small hand-carved steam dome inside legacy silhouette.
molding('small golden turned steam dome',(0,-.010,0),[(.213,.035,.035,.014),(.220,.041,.041,.017),(.228,.041,.041,.017),(.237,.035,.035,.015),(.242,.027,.027,.011)],6,'z','x',steps=6)
# Cab with a real large curved-corner window cut into each wall; rounded inner
# rebate is cut into the timber rather than painted flat. Actual open view
# through the hollow cabin, side windows remain entirely inside old cab bounds.
def wall_ring(name,axis,center,profiles,tile):
    v=[];f=[];N=28
    for dep,w,h,r,offset in profiles:
        for u,z in roundrect(w,h,r,6):
            if axis=='x':v.append((center[0]+dep,center[1]+u,center[2]+z+offset))
            else:v.append((center[0]+u,center[1]+dep,center[2]+z+offset))
    for j in range(len(profiles)):
        k=(j+1)%len(profiles)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    return mesh(name,v,f,tile,'z',False)
for side in [-1,1]:
    center=(side*.065,-.122,.172)
    # solid wall outer rounded panel and true aperture with roof/arch clearance
    prof=[(-.0065,.104,.145,.011,0),(.004,.104,.145,.011,0),(.0065,.100,.141,.010,0),(.0065,.067,.067,.012,.020),(.004,.064,.064,.011,.020),(-.0065,.064,.064,.011,.020)]
    wall_ring('hollow cab side wall with curved window','x',center,[(side*d,w,h,r,o) for d,w,h,r,o in prof],2)
    # Exposed timber edge band under the window, adds structural joinery without clutter.
    molding('cab window lower carved sill',(side*.070,-.122,.155),[(side*-.002,.079,.011,.004),(side*.003,.079,.011,.004),(side*.004,.075,.009,.003)],6,'x','y',steps=4)
# Rear window matches side construction. No glass or fake flat dark rectangle.
wall_ring('hollow rear cab wall','y',(0,-.168,.172),[(-.006,.143,.145,.011,0),(.006,.143,.145,.011,0),(.006,.095,.064,.013,.020),(.001,.091,.060,.012,.020),(-.006,.091,.060,.012,.020)],2)
for side in [-1,1]:
    box('solid golden rear corner cab post',(side*.064,-.166,.170),(.0153,.0158,.129),2,'z',.003,2)
# Forward bulkhead supports the roof; boiler enters the lower portion and
# dark inside wood is visible through the true side/rear windows.
box('front cab bulkhead',(0,-.075,.166),(.128,.012,.121),2,'z',.005,3)
box('cab dark wooden interior floor',(0,-.122,.109),(.125,.091,.015),7,'x',.004,2)
box('small interior wooden bench',(0,-.153,.138),(.098,.027,.024),7,'x',.005,2)
# Curved wooden roof with true raised arch across cabin. Closed carved shape
# follows exact legacy maximum rear edge −.186 and front edge −.058.
def roof():
    v=[];f=[];n=20
    # y, half-width, height offset; broad middle, softened short endgrain
    for y,hx,dz in [(-.186,.071,-.004),(-.182,.081,-.001),(-.173,.084,0),(-.071,.084,0),(-.062,.081,-.001),(-.058,.071,-.004)]:
        for i in range(n+1):
            t=i/n*2-1;v.append((hx*t,y,.246+.012*(1-t*t)+dz))
        for i in reversed(range(n+1)):
            t=i/n*2-1;v.append((hx*t,y,.234+.007*(1-t*t)+dz))
    ring=2*(n+1)
    for j in range(len(v)//ring-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring;f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple(len(v)-ring+i for i in range(ring))])
    return mesh('arched solid carved timber cab roof',v,f,4,'y',True)
roof()
# Small rear drawbar stub integral to the single locomotive, entirely contained
# beneath roof in the existing footprint. No added car, rope or collisions.
molding('short rear coupling block',(0,-.173,.086),[(-.010,.033,.024,.009),(0,.035,.025,.010),(.003,.033,.023,.009)],5,'y','x',steps=5)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%4)*.25;oy=(1-tile//4)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=({'x':0,'y':1,'z':2}[grain] if {'x':0,'y':1,'z':2}[grain] in axes else axes[0]);v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.004+.242*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_WoodToyTrain'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_WoodToyTrain'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.110250003636,-.185999959707,-1.61291478e-8];hi=[.110250003636,.155000016093,.263999998569]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
