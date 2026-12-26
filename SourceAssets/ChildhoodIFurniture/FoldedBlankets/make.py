"""Blender 4.3 | original soft layered folded blankets, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.225m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_FoldedBlankets');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'BlanketAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'BlanketSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
nt=n.new('ShaderNodeTexImage');nt.image=bpy.data.images.load(str(out/'BlanketNormal.png'));nt.image.colorspace_settings.name='Non-Color'
nm=n.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.55;l.new(nt.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],p.inputs['Normal'])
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
# Each original folded blanket keeps its exact asymmetric placement envelope and broad flat
# compressed bottom/top. Curved side profiles make actual soft two-fold bedding with a pinched seam.
def cloth(name,cx,cy,w,h,z0,tile):
    top=z0+.078
    # (height,width,depth,corner radius,soft crumple amount) with exact old support extents.
    prof=[(z0,w-.01872,h-.01872,.015,.0),
          (z0+.004,w-.012,h-.013,.018,.0007),
          (z0+.011,w-.003,h-.004,.022,.0014),
          (z0+.022,w,h,.025,.0020),
          (z0+.032,w-.004,h-.004,.024,.0025),
          (z0+.038,w-.009,h-.007,.023,.0023),
          (z0+.045,w-.004,h-.002,.026,.0020),
          (z0+.054,w,h,.026,.0018),
          (z0+.063,w-.004,h-.004,.025,.0012),
          (z0+.071,w-.010,h-.012,.021,.0007),
          (top,w-.01872,h-.01872,.015,0)]
    verts=[];f=[]
    for j,(z,ww,hh,r,wr) in enumerate(prof):
        # Subdivide four long rail spans to shape actual folded fabric along the front.
        raw=roundrect(ww,hh,r,10);pts=[]
        for i,a0 in enumerate(raw):
            a=Vector(a0);b=Vector(raw[(i+1)%len(raw)])
            count=12 if (b-a).length>.10 else 1
            for k in range(count):
                v=a+(b-a)*k/count;pts.append(tuple(v))
        for i,(x,y) in enumerate(pts):
            a=math.tau*i/len(pts)
            # shallow cloth puckers along folded sides, neither protruding nor raising support.
            dx=wr*(.5+.5*math.sin(5*a+j*.8))*math.sin(2*a+.5)
            dy=wr*(.5+.5*math.cos(7*a+j*.7))*math.cos(3*a)
            # retain envelope maximum at axes; use only inward shape displacement
            xx=x-math.copysign(abs(dx),x) if abs(x)>.01 else x
            yy=y-math.copysign(abs(dy),y) if abs(y)>.01 else y
            zz=z+wr*.40*math.sin(4*a+j*.7)
            gx=cx+xx;gy=cy+yy
            # The old protruding hem is part of the continuous blanket profile, folded outwards
            # at the front rather than a separate narrow rod. Its tucked ends taper naturally.
            targets={4:.1575,5:.163,6:.168,7:.163,8:.157}
            if j in targets and gy>.132:
                taper=max(0,min(1,(gx+.161)/.022,(.156-gx)/.022))
                taper=taper*taper*(3-2*taper)
                front=max(0,min(1,(gy-.132)/.017))
                gy+=max(0,targets[j]-gy)*taper*front
                zz+=.0014*taper*front*math.sin((gx+.161)*20)
            verts.append((gx,gy,zz))
    n=len(verts)//len(prof)
    for k in range(len(prof)-1):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n;f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple((len(prof)-1)*n+i for i in range(n))])
    return mesh(name,verts,f,tile,'x',True)
# All three continuous folded cloth pieces keep original stack shifts and heights.
layers=[(0,0,.421,.311,.001),(-.014,.011,.395,.289,.074),(-.028,.022,.369,.267,.147)]
for i,(cx,cy,w,h,z) in enumerate(layers):
    cloth('soft folded blanket '+str(i),cx,cy,w,h,z,i)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_FoldedBlankets'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_FoldedBlankets'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.2125,-.1555,.001];hi=[.2105,.168,.225]
for v in m.vertices:
    for k in range(2):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
