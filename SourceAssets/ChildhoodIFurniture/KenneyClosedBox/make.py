"""Blender 4.3 | original old folded cardboard carton, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.38m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_KenneyClosedBox');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'CardboardAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'CardboardSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Legacy actual carton is asymmetrically folded, not a flat cube.
# Preserve the two measured roof planes and vertical stepped closure.
W=.14368326962
Z=.298861
def roof(x,left):
    center=.38 if left else .339431
    return center+(Z-center)*abs(x)/W
# Physically compressed paper side walls: pressed-in lower corner and subtle diagonal buckling,
# while the bottom and shoulder remain exactly in the original support plane.
def body_outline(z):
    pts=[];N=20
    # square four face samples, with tiny bevel on edge. Edges remain inside legacy footprint.
    for side in range(4):
        for i in range(N):
            t=i/N;u=-W+2*W*t
            fade=math.sin(math.pi*z/Z)**.7
            # Several broad crease depressions, deliberately not arbitrary dents on the top.
            dent=fade*(.0072*math.exp(-((u+.105+(z-.10)*.32)/.035)**2)*math.exp(-((z-.11)/.11)**2)
                +.0048*math.exp(-((u-.087-(z-.18)*.20)/.023)**2)*math.exp(-((z-.19)/.08)**2))
            dent*= (.55+ .33*math.sin(side*2+.6)+.45)
            dent+=.0025*fade*math.exp(-((z-.045-(u+.04)*.15)/.020)**2)
            # Corners compact below shoulder but do not swell the collider footprint.
            d2=.0008*fade*math.exp(-((abs(u)-W)/.018)**2)
            v=W-dent-d2
            if side==0:pts.append((u,-v,z))
            elif side==1:pts.append((v,u,z))
            elif side==2:pts.append((-u,v,z))
            else:pts.append((-v,-u,z))
    return pts
levels=[0,.004,.018,.042,.076,.114,.154,.194,.228,.260,.281,.294,Z]
verts=[];f=[]
for z in levels:verts.extend(body_outline(z))
n=len(verts)//len(levels)
for k in range(len(levels)-1):
    for i in range(n):
        a=k*n+i;b=k*n+(i+1)%n;f.append((a,b,b+n,a+n))
f.extend([tuple(reversed(range(n))),tuple((len(levels)-1)*n+i for i in range(n))])
mesh('worn creased carton body',verts,f,0,'z')
# Gabled end panels close off the void beneath the two sloped folded top pieces.
for sy in [-1,1]:
    for left in [True,False]:
        xa,xb=(-W,0) if left else (0,W)
        poly=[(xa,Z),(xb,Z),(xb,roof(xb,left)),(xa,roof(xa,left))]
        # Remove duplicate corner where sloping flap meets the shoulder.
        clean=[]
        for pt in poly:
            if not clean or math.dist(pt,clean[-1])>1e-8:clean.append(pt)
        if math.dist(clean[0],clean[-1])<1e-8:clean.pop()
        vv=[(x,sy*y,z) for y in [W-.003,W-.00055] for x,z in clean];nn=len(clean)
        ff=[(i,(i+1)%nn,(i+1)%nn+nn,i+nn) for i in range(nn)]
        ff.extend([tuple(reversed(range(nn))),tuple(nn+i for i in range(nn))])
        mesh('tucked end flap gable',vv,ff,3,'x')
# Brown packing tape folds over the real gabled front/back face and wraps down the body.
for sy in [-1,1]:
    for left in [True,False]:
        xa,xb=(-.021,0) if left else (0,.021)
        poly=[(xa,Z),(xb,Z),(xb,roof(xb,left)-.001),(xa,roof(xa,left)-.001)]
        vv=[(x,sy*(W-.00022),z) for x,z in poly]+[(x,sy*(W-.0012),z) for x,z in poly]
        ff=[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
        mesh('tape wrapped over carton end gable',vv,ff,2,'z')
# Top flap rectangular regions have exact legacy slopes. Tape is inset into outer surface
# rather than laid above it, avoiding any change in measured top support heights.
def flap(name,xa,xb,left,tile):
    ya=-W;yb=W;thick=.0025
    vv=[(x,y,roof(x,left)+dz) for dz in [-thick,0] for x,y in [(xa,ya),(xb,ya),(xb,yb),(xa,yb)]]
    ff=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    return mesh(name,vv,ff,tile,'z')
flap('high folded kraft flap',-W,-.021,True,0)
flap('aged brown packing tape on high flap',-.021,0,True,2)
flap('aged brown packing tape on low flap',0,.020,False,2)
flap('lower sealed kraft flap',.020,W,False,3)
# Vertical pressed step in old closure: the tape folds over the raw raised cardboard edge.
box('folded tape across raised seam',(-.0014,0,(.38+.339431)/2),(.0028,2*W-.004,.38-.339431),2,'z',.0006,2)
# Stiff folded edges and crease-score channels on front/back sit within the original shell.
# Very thin strips of exposed layered paper along the existing closure and bottom taped seams.
for sy in [-1,1]:
    for left in [True,False]:
        xa,xb=(-W,-.022) if left else (.022,W)
        zz=[roof(xa,left),roof(xb,left)]
        vv=[(xa,sy*(W-.0015),zz[0]-.003),(xb,sy*(W-.0015),zz[1]-.003),
            (xb,sy*(W-.00035),zz[1]-.007),(xa,sy*(W-.00035),zz[0]-.007)]
        mesh('paper flap compressed edge',vv,[(0,1,2,3)],1,'x')
    # Old bottom central folded tape ends, softly irregular folded lower edge.
    vv=[(-.022,sy*(W-.0002),.001),(.022,sy*(W-.0002),.001),(.021,sy*(W-.0002),.069),
        (.012,sy*(W-.0002),.080),(-.018,sy*(W-.0002),.077),(-.024,sy*(W-.0002),.055)]
    # Tape is conformed within outer face envelope. Slight dent puts tape visibly above card, never beyond bounds.
    # Rather than a floating plane, use narrow relief closed on its backing.
    n=len(vv);verts=vv+[(x,y-sy*.001,z) for x,y,z in vv]
    faces=[tuple(range(n)),tuple(reversed(range(n,n*2)))]
    for i in range(n):j=(i+1)%n;faces.append((i,j,n+j,n+i))
    mesh('aged packing tape tucked base end',verts,faces,2,'z')
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    for p in m.polygons:
        pt=o.matrix_world@p.center
        chosen=tile
        if o.name.startswith('worn creased carton body') and abs(pt.y)>.13 and abs(pt.x)<.0225 and (.18<pt.z or pt.z<.075):chosen=2
        ox=(chosen%2)*.5;oy=(1-chosen//2)*.5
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_KenneyClosedBox'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_KenneyClosedBox'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.14368326962,-.14368326962,0.0];hi=[.14368326962,.14368332922,.38]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
