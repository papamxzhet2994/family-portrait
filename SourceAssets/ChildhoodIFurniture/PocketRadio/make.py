"""Blender 4.3 | original small retro household pocket radio, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.150m body top, .356367m antenna tip. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_PocketRadio');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'RadioAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'RadioSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
    return mesh(name,verts,f,tile,grain,name in {'moulded rear case','seam and front casing flange','moulded amber front face','small moulded top selector'})
# Original pocket-set architecture: compact amber moulded Bakelite case, left
# tuning window and large volume knob, right speaker, angled rear-left aerial.
# -Y rear; the gently crowned case front is +Y.
molding('moulded rear case',(0,0,.075),[(-.0395,.210,.132,.020),(-.035,.224,.144,.021),(-.025,.230,.150,.020),(.018,.230,.150,.020),(.030,.225,.146,.018)],0,'y','x',steps=8)
molding('seam and front casing flange',(0,.030,.075),[(-.004,.225,.145,.018),(.002,.230,.150,.020),(.006,.226,.146,.018),(.008,.219,.139,.016)],1,'y','x',steps=8)
molding('moulded amber front face',(0,.037,.075),[(-.003,.218,.139,.016),(.001,.218,.139,.016),(.004,.209,.132,.014),(.006,.202,.125,.013)],0,'y','x',steps=8)
# True separate recessed speaker bezel and perforated pressed grille.
# The opening is .096 x .098, with a cloth back and genuinely open 8×8 hole grid.
def ring(name,center,profiles,tile):
    v=[];f=[];N=24
    for dep,w,h,r in profiles:
        for x,z in roundrect(w,h,r,5):v.append((center[0]+x,center[1]+dep,center[2]+z))
    for j in range(len(profiles)):
        k=(j+1)%len(profiles)
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,k*N+(i+1)%N,k*N+i))
    return mesh(name,v,f,tile,'x',False)
ring('rolled rim of speaker aperture',(.048,.043,.075),[(-.004,.108,.115,.011),(.005,.108,.115,.011),(.009,.103,.110,.010),(.009,.093,.100,.007),(.005,.090,.097,.006),(-.004,.091,.098,.006)],2)
molding('dark woven fabric behind grille',(.048,.046,.075),[(-.004,.098,.105,.006),(.001,.098,.105,.006)],1,'y','x',steps=5)
def perforated_grille():
    # A single manifold pressed plate with a true hole in each square cell.
    # Shared perimeter vertices, no hidden closed cylinders or coplanar caps.
    cx=.048;cz=.075;y0=.0485;y1=.051;cols=8;rows=9;w=.092;h=.098
    dx=w/cols;dz=h/rows;verts=[];faces=[];ids={}
    def pt(x,y,z):
        key=tuple(round(q,9) for q in (x,y,z))
        if key not in ids:ids[key]=len(verts);verts.append((x,y,z))
        return ids[key]
    # eight vertices around each cell; circular octagonal actual perforation.
    offsets=[(+.5,0),(+.5,+.5),(0,+.5),(-.5,+.5),(-.5,0),(-.5,-.5),(0,-.5),(+.5,-.5)]
    for j in range(rows):
        for i in range(cols):
            x0=cx-w/2+(i+.5)*dx;z0=cz-h/2+(j+.5)*dz
            radius=.0036
            outer=[[pt(x0+a*dx,y,z0+b*dz) for a,b in offsets] for y in (y0,y1)]
            inner=[[pt(x0+radius*math.cos(math.tau*k/8),y,z0+radius*math.sin(math.tau*k/8)) for k in range(8)] for y in (y0,y1)]
            for k in range(8):
                n=(k+1)%8
                for l in [0,1]:faces.append((outer[l][k],outer[l][n],inner[l][n],inner[l][k]))
                faces.append((inner[0][k],inner[0][n],inner[1][n],inner[1][k]))
                # Seal exterior edges only.
                a,b=offsets[k];c,d=offsets[n]
                border=(i==0 and a==c==-.5)or(i==cols-1 and a==c==.5)or(j==0 and b==d==-.5)or(j==rows-1 and b==d==.5)
                if border:faces.append((outer[0][k],outer[0][n],outer[1][n],outer[1][k]))
    return mesh('pressed grille 72 open perforations',verts,faces,2,'x',False)
perforated_grille()
# The inset sea-green tuning scale is a separate dial face with drawn numerals
# and a visible red physical needle. No emitted light or fake baked reflection.
ring('tuning window dark machined surround',(-.057,.043,.086),[(-.004,.077,.047,.008),(.004,.077,.047,.008),(.008,.072,.042,.006),(.008,.064,.035,.004),(.002,.062,.032,.004),(-.004,.063,.034,.004)],1)
molding('green scale and band lettering',(-.057,.047,.086),[(-.002,.066,.037,.004),(.001,.066,.037,.004),(.004,.062,.034,.003)],3,'y','x',steps=5)
box('fine red tuning indicator',(-.0545,.052,.086),(.0018,.0018,.026),4,'z',.0006,2)
# Ribbed selector and volume control: shaped circular part, not just a cube.
def knob():
    cx=-.055;cz=.038;N=48;v=[];f=[]
    for y,r,taper in [(.044,.014,0),(.049,.019,0),(.053,.020,.0014),(.065,.0194,.0016),(.073,.0174,.0013),(.077,.0155,0),(.079,.0145,0)]:
        for i in range(N):
            a=math.tau*i/N;rr=r+taper*math.cos(12*a);v.append((cx+rr*math.cos(a),y,cz+rr*math.sin(a)))
    for j in range(len(v)//N-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple(len(v)-N+i for i in range(N))])
    return mesh('moulded fluted volume knob',v,f,1,'z',True)
knob()
molding('small polished volume centre',(-.055,.077,.038),[(-.002,.020,.020,.009),(.000,.020,.020,.009),(.0015,.018,.018,.008)],2,'y','x',steps=6)
# Raised mode buttons in top edge and simple rear battery compartment.
for cx in [-.028,.002]:
    molding('small moulded top selector',(cx,-.002,0),[(.147,.022,.028,.005),(.150,.022,.028,.005),(.153,.020,.025,.004),(.154,.018,.023,.004)],1,'z','x',steps=5)
molding('rear inset battery cover',(0,-.0379,.057),[(.001,.135,.071,.011),(-.001,.135,.071,.011),(-.0015,.121,.057,.009)],1,'y','x',steps=6)
for cx in [-.050,-.030,-.010,.010,.030,.050]:
    box('pressed rear cooling slot',(cx,-.039,.109),(.012,.001,.005),1,'x',.0004,2)
# Extendable aerial with machined collars and separately shaped stepped sections.
# Original aerial rises from the rear-left top. Real narrow nickel telescoping
# sections are readable as metal, not a featureless dark bar.
def lathe_segment(name,a,b,profiles,tile,N=18):
    a=Vector(a);b=Vector(b);t=(b-a).normalized();n=t.cross(Vector((0,1,0))).normalized();k=t.cross(n).normalized()
    v=[];f=[]
    for q,r in profiles:
        p=a.lerp(b,q)
        for i in range(N):
            h=math.tau*i/N;v.append(p+r*(math.cos(h)*n+math.sin(h)*k))
    for j in range(len(profiles)-1):
        for i in range(N):
            a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
    f.extend([tuple(reversed(range(N))),tuple((len(profiles)-1)*N+i for i in range(N))])
    return mesh(name,v,f,tile,'z',True)
a=Vector((-.083,-.018,.140));b=Vector((-.1568,-.018,.3547))
def aerial_point(t):return a.lerp(b,t)
lathe_segment('black swivel aerial base',aerial_point(-.013),aerial_point(.076),[(0,.0095),(.18,.012),(.38,.012),(.84,.010),(.97,.0088),(1,.0088)],1)
lathe_segment('lower nickel telescoping tube',aerial_point(.052),aerial_point(.403),[(0,.0081),(.025,.0088),(.07,.0088),(.91,.0068),(.975,.008),(1,.007)],2)
lathe_segment('middle nickel telescoping tube',aerial_point(.39),aerial_point(.736),[(0,.0063),(.035,.0065),(.08,.0062),(.94,.0051),(1,.0056)],2)
lathe_segment('upper narrow nickel aerial',aerial_point(.722),aerial_point(.992),[(0,.0048),(.04,.0051),(.92,.0035),(1,.004)],2)
lathe_segment('closed aerial end cap',aerial_point(.97),aerial_point(1),[(0,.0045),(.18,.0055),(.60,.0055),(.87,.0043),(1,.0026)],2)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%3)/3;oy=(1-tile//3)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            if tile==3 and a==1:uu=1-uu
            uv.data[li].uv=(ox+.006+(.333333-.012)*uu,oy+.009+.482*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_PocketRadio'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_PocketRadio'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.162509813905,-.039499998093,-4.8908788e-9];hi=[.115000002086,.079000011087,.356367021799]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
