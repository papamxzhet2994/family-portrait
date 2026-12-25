"""Blender 4.3 | original mid-century apartment sideboard, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.9655m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_Sideboard');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WalnutAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'WalnutSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Main structure: real visible rails and joints, shaded cavity behind separately modeled fronts.
box('sideboard left upright',(-.684,-.010,.560),(.080,.50,.720),1,'z',.007,3)
box('sideboard right upright',(.684,-.010,.560),(.080,.50,.720),1,'z',.007,3)
box('rear board',(0,-.238,.557),(1.30,.060,.708),1,'z',.004)
box('lower horizontal panel',(0,0,.220),(1.33,.468,.052),1,'x',.005)
box('upper horizontal panel',(0,0,.902),(1.33,.468,.032),1,'x',.005)
box('inner partition',(.041,-.015,.562),(.036,.466,.666),1,'z',.003)
box('shadow between drawers and door',(0,.203,.565),(1.285,.034,.635),1,'x',.004)
# layered plinth with slow eased transitions and a true rounded edge
molding('scalloped lower edge',(0,0,0),[(.176,1.406,.493,.027),(.185,1.44,.515,.034),(.194,1.468,.536,.037),(.205,1.468,.536,.037),(.217,1.452,.519,.031),(.233,1.432,.505,.025)],1)
molding('lower varnished trim',(0,0,0),[(.219,1.444,.517,.029),(.226,1.471,.538,.033),(.235,1.465,.534,.032),(.241,1.438,.507,.026)],0)
# Front face stiles and rails (slim, readable around the inset door/drawer faces).
for x in [-.696,.704]:
    molding('carved front stile',(x,.229,.559),[(-.013,.071,.644,.008),(.004,.071,.644,.008),(.019,.065,.636,.008),(.024,.053,.626,.008)],1,axis='y',grain='z',steps=4)
molding('middle divider',(.040,.229,.559),[(-.012,.045,.644,.007),(.014,.042,.630,.007),(.020,.030,.620,.006)],1,axis='y',grain='z',steps=4)
for z in [.243,.890]:
    box('front connecting rail',(0,.225,z),(1.37,.043,.033),1,'x',.005)
# Tall cabinet section: recessed dark seam, bevelled door and separate crowned veneer field.
molding('tall door inset',(.378,.240,.560),
    [(-.009,.633,.620,.016),(.013,.633,.620,.016),(.020,.618,.606,.015),(.023,.602,.592,.013)],1,'y','z')
molding('rounded door perimeter',(.378,.254,.560),
    [(-.006,.589,.580,.014),(.003,.589,.580,.014),(.009,.579,.566,.014),(.012,.563,.550,.012)],0,'y','z')
# Routed reveal: thinner darker field below actual raised panel; asymmetry of the top shoulders is physical.
molding('dark router recess',(.378,.263,.560),
    [(-.004,.473,.477,.042),(.004,.473,.477,.042),(.008,.464,.467,.040)],1,'y','z',arch=True)
molding('arched figured door panel',(.378,.271,.560),
    [(-.004,.454,.456,.040),(-.001,.454,.456,.040),(.006,.427,.429,.035),(.009,.396,.398,.030),(.010,.384,.386,.024)],0,'y','z',arch=True)
# 3 closed left drawers. Keep old individual center heights, broad entire cabinet face.
for i,zz in enumerate([.360,.560,.774]):
    h=.176 if i<2 else .174
    cx=-.320+(0,.001,-.002)[i]
    molding('drawer substrate '+str(i),(cx,.242,zz),
        [(-.013,.673,h,.014),(.011,.673,h,.014),(.018,.656,h-.014,.012)],1,'y','x')
    molding('drawer routed edging '+str(i),(cx,.255,zz),
        [(-.006,.650,h-.020,.013),(.002,.650,h-.020,.013),(.008,.630,h-.036,.012)],1,'y','x')
    molding('lifted drawer front '+str(i),(cx,.266,zz),
        [(-.007,.620,h-.038,.011),(.000,.620,h-.038,.011),(.006,.598,h-.054,.010),(.009,.581,h-.068,.008)],0,'y','x')
# The side plates frame a broad veneer panel (genuine joinery, no tiny fragments).
for s in [-1,1]:
    def mirrored(pr):
        return [(s*d,w,h,r) for d,w,h,r in (pr if s>0 else reversed(pr))]
    molding('left side stile assembly' if s<0 else 'right side stile assembly',(s*.723,-.005,.56),
        mirrored([(-.002,.418,.615,.023),(.004,.418,.615,.023),(.008,.401,.592,.022)]),0,'x','z')
    molding('side recessed board',(s*.725,-.005,.56),
        mirrored([(-.002,.335,.518,.017),(.007,.335,.518,.017),(.011,.321,.504,.017)]),1,'x','z')
    molding('side veneer relief',(s*.733,-.005,.56),
        mirrored([(-.003,.308,.491,.017),(.003,.302,.487,.014),(.006,.284,.469,.012)]),0,'x','z')
# Tapered splayed solid feet, with genuine turned collar and soft carved transitions.
def leg(name,cx,cy,dx,dy):
    profile=[(0,.034),(.009,.038),(.018,.039),(.029,.031),(.080,.034),(.125,.042),(.157,.047),(.169,.047),(.176,.054),(.188,.055),(.203,.051),(.217,.045)]
    verts=[];f=[];sides=14
    for z,r in profile:
        frac=(1-z/.217)**1.4
        for i in range(sides):
            a=math.tau*i/sides; verts.append((cx+dx*frac+r*math.cos(a),cy+dy*frac+r*math.sin(a),z))
    for j in range(len(profile)-1):
        for i in range(sides):
            a=j*sides+i;b=j*sides+(i+1)%sides;f.append((a,b,b+sides,a+sides))
    f.extend([tuple(reversed(range(sides))),tuple((len(profile)-1)*sides+i for i in range(sides))])
    return mesh(name,verts,f,1,'z',True)
for sx in [-1,1]:
    for sy in [-1,1]:
        leg('solid angled turned foot',sx*.628,sy*.184,sx*.019,sy*.012)
# Elegant profiled top slab; full level face, no recesses where props can sink.
molding('crown underside',(0,0,0),[(.903,1.438,.507,.025),(.913,1.467,.524,.028),(.925,1.520,.537,.033)],1)
molding('top roll and edge',(0,0,0),[(.921,1.505,.536,.026),(.931,1.526,.540,.032),(.941,1.540,.540,.036),(.948,1.540,.540,.036),(.958,1.527,.536,.033)],1)
molding('flat full figured tabletop',(0,0,0),[(.950,1.526,.536,.031),(.958,1.540,.540,.035),(.963,1.534,.536,.033),(.9655,1.520,.524,.028)],2)
# Handcast, softly tarnished backplates at the exact legacy positions.
def ellip_plate(name,x,z,w,h,depth):
    molding(name,(x,.275,z),[(-.003,w,h,.006),(.002,w,h,.006),(.006,w*.89,h*.90,.005),(.008,w*.72,h*.73,.004)],3,'y','x',steps=4)
def tube(name,coords,radii,sides=10):
    verts=[];faces=[]
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((0,0,1))); n=(n if n.length>.01 else t.cross(Vector((1,0,0)))).normalized();b=t.cross(n).normalized()
        for j in range(sides):
            a=math.tau*j/sides;verts.append(pt+radii[i]*(n*math.cos(a)+b*math.sin(a)))
    for i in range(len(coords)-1):
        for j in range(sides):
            a=i*sides+j;c=i*sides+(j+1)%sides;faces.append((a,c,c+sides,a+sides))
    faces.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
    return mesh(name,verts,faces,3,'x',True)
def handle(x,z,width,door=False):
    # subtle curved handle actual opening, not solid bar. Posts attach to oval metal escutcheons.
    for sign in [-1,1]:
        xx=x+sign*width/2
        ellip_plate('oval brass escutcheon',xx,z,.028,.040 if door else .031,.008)
        # inset screw head and very fine dark slot (using darker brass via sides)
        molding('slotted brass fastening',(xx,.281,z),[(0,.009,.009,.004),(.002,.009,.009,.004),(.003,.007,.007,.003)],3,'y','x',steps=3)
    coords=[];r=[]
    for i in range(23):
        t=i/22;f=math.sin(math.pi*t)
        coords.append((x+width*(t-.5),.279+.0237*(f**.8),z-(.011 if not door else .003)*f))
        r.append(.0062+.0018*math.sin(math.pi*t))
    tube('aged cast curved pull',coords,r,12)
for zz in [.360,.560,.774]:handle(-.320,zz,.218)
handle(.150,.560,.112,True)
# Narrow visible hinge barrels on the door's right edge, tucked inside the existing footprint.
for zz in [.385,.735]:
    # Small irregular brass leaf integrated in the door-side reveal.
    molding('aged hinge leaf',(.681,.268,zz),[(-.003,.022,.035,.005),(.002,.022,.035,.005),(.005,.017,.031,.004)],3,'y','z',steps=3)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_Sideboard'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_Sideboard'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.770,-.270,0.0];hi=[.770,.3102812767,.9655]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
