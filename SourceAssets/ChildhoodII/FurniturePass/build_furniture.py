"""Blender 4.3: author six original Childhood II furniture meshes and Unity Mesh assets.
Run atlas.py first, then blender -b --python build_furniture.py -- /path/to/preview.
Only takes old local bounds, never modifies room transforms/colliders.
"""
import bpy, math, mathutils, re, struct, pathlib, sys, json, uuid, random, os
from mathutils import Vector, Quaternion
from math import sin,cos,pi
P=pathlib.Path(__file__).resolve().parents[3]
K=P/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms'
D=K/'Detailed'
PRE=pathlib.Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else P/'Temp/FurniturePass'
PRE.mkdir(parents=True,exist_ok=True)
BATCH=os.environ.get('FP_FURNITURE_BATCH','furniture')
ATLAS={'bath':'BathMedia','story':'Story','fragments':'Fragments'}.get(BATCH,'Furniture')
random.seed(38)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def uid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/childhood-ii/furniture-pass/'+name).hex
def tidy(text):return '\n'.join(line.rstrip() for line in text.splitlines())+'\n'
def asset_meta(path,fileid=4300000):
    path.with_suffix(path.suffix+'.meta').write_text(tidy(f'fileFormatVersion: 2\nguid: {uid(path.name)}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: {fileid}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'))
def make_mat(name,col):
    m=bpy.data.materials.new(name);m.diffuse_color=col;m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=col
    p.inputs['Roughness'].default_value=.65;return m
atlas=make_mat('Mended household atlas',(0.3,.25,.2,1))
node=atlas.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(D/(ATLAS+'Atlas.png')));node.image.pack()
atlas.node_tree.links.new(node.outputs['Color'],atlas.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
metal=atlas.node_tree.nodes.new('ShaderNodeTexImage');metal.image=bpy.data.images.load(str(D/(ATLAS+'MetallicSmoothness.png')));metal.image.colorspace_settings.name='Non-Color';metal.image.pack()
sep=atlas.node_tree.nodes.new('ShaderNodeSeparateColor');atlas.node_tree.links.new(metal.outputs['Color'],sep.inputs['Color'])
atlas.node_tree.links.new(sep.outputs['Red'],atlas.node_tree.nodes.get('Principled BSDF').inputs['Metallic'])
inv=atlas.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1
atlas.node_tree.links.new(metal.outputs['Alpha'],inv.inputs[1]);atlas.node_tree.links.new(inv.outputs[0],atlas.node_tree.nodes.get('Principled BSDF').inputs['Roughness'])
# Tile IDs: dark wood, light wood, faded cloth, steel, brass, shadow, ivory, wine cloth.
WOOD,LIGHT,CLOTH,STEEL,BRASS,DARK,IVORY,WINE=range(8)
glassmat=make_mat('Clear old medicine cabinet glass',(.49,.69,.66,1))
gp=glassmat.node_tree.nodes.get('Principled BSDF');gp.inputs['Alpha'].default_value=.10;gp.inputs['Roughness'].default_value=.17;gp.inputs['Transmission Weight'].default_value=.10
parts=[]
def finish(o,n,tile,angle=0):
    o.name=n;o.data.materials.append(glassmat if tile==8 else atlas);o['tile']=tile
    if angle:o.rotation_euler[2]=angle
    parts.append(o);return o
def apply(o,mod):
    bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
def box(n,loc,dim,tile,bevel=.014,angle=0,tilt=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new('Worn rounded joinery','BEVEL');b.width=min(bevel,min(dim)*.3);b.segments=3;apply(o,b)
    w=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');w.keep_sharp=True;apply(o,w)
    if tilt:o.rotation_euler=tilt
    return finish(o,n,tile,angle)
def cyl(n,loc,r,depth,tile,axis=(0,0,1),verts=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc);o=bpy.context.object
    o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
    mod=o.modifiers.new('Round machined lip','BEVEL');mod.width=min(r*.2,depth*.12,.008);mod.segments=2;apply(o,mod)
    for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
    return finish(o,n,tile)
def ball(n,loc,rad,tile):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=12,location=loc)
    o=bpy.context.object;o.scale=rad
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,n,tile)
def path(n,coords,r,tile,cyclic=False,res=1):
    c=bpy.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=12;c.bevel_depth=r;c.bevel_resolution=res
    s=c.splines.new('POLY');s.points.add(len(coords)-1)
    for p,co in zip(s.points,coords):p.co=(*co,1)
    s.use_cyclic_u=cyclic
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH')
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,n,tile)
def bow(n,loc,dim,tile,power=.4,slump=0):
    # Sewn rounded cushion; superellipsoid with asymmetric sag and edge compression.
    w,d,h=dim;vs=[];faces=[];ny=18;nx=32
    def sp(x,p):return math.copysign(abs(x)**p,x)
    vs.append((0,0,-h/2))
    for j in range(1,ny):
      a=-pi/2+pi*j/ny
      for i in range(nx):
        b=2*pi*i/nx
        x=w/2*sp(cos(a),power)*sp(cos(b),power)
        y=d/2*sp(cos(a),power)*sp(sin(b),power)
        z=h/2*sp(sin(a),power)
        z-=slump*(.5+.5*cos(x/w*pi*2))*max(0,sin(a))*(1-(2*y/d)**4)
        z+=.008*sin(b*5+2*a)*cos(a)*h
        vs.append((x,y,z))
    vs.append((0,0,h/2-slump));end=len(vs)-1
    for i in range(nx):
      ni=(i+1)%nx;faces.append((0,1+ni,1+i));faces.append((end,1+(ny-2)*nx+i,1+(ny-2)*nx+ni))
    for j in range(ny-2):
      for i in range(nx):
        ni=(i+1)%nx;a=1+j*nx+i;b=1+j*nx+ni
        faces.append((a,b,b+nx,a+nx))
    m=bpy.data.meshes.new(n);m.from_pydata(vs,[],faces);m.update()
    o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o);o.location=loc
    for p in m.polygons:p.use_smooth=True
    finish(o,n,tile)
    # Piping follows the actual central seam.
    coords=[(loc[0]+w/2*sp(cos(2*pi*i/nx),power),loc[1]+d/2*sp(sin(2*pi*i/nx),power),loc[2]) for i in range(nx)]
    path(n+' stitched piping',coords,min(w,d)*.012,DARK,True,1)
    return o
def turned(n,x,y,h,r,lean,tile=WOOD):
    seg=16;profile=[(0,.68),(.07,.9),(.14,.74),(.22,.82),(.36,.6),(.48,.47),(.59,.62),(.69,1),(.78,1.05),(.86,.64),(.94,.88),(1,1)]
    vs=[];faces=[]
    for z,rr in profile:
      for i in range(seg):
        a=2*pi*i/seg;vs.append((x+lean[0]*z*z+r*rr*cos(a),y+lean[1]*z*z+r*rr*sin(a),h*z))
    for j in range(len(profile)-1):
      for i in range(seg):
        a=j*seg+i;b=j*seg+(i+1)%seg;faces.append((a,b,b+seg,a+seg))
    faces.extend([tuple(reversed(range(seg))),tuple(range((len(profile)-1)*seg,len(profile)*seg))])
    m=bpy.data.meshes.new(n);m.from_pydata(vs,[],faces);m.update()
    o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
    for f in m.polygons:f.use_smooth=len(f.vertices)==4
    finish(o,n,tile)
def grip(n,x,y,z,width=.18):
    for sx in (-1,1):
      cyl(n+' mount',(x+sx*width/2,y,z),.018,.02,BRASS,(0,1,0),12)
    path(n,[(x-width/2,y-.012,z),(x-width*.42,y-.050,z-.016),(x-width*.20,y-.066,z-.023),(x+width*.2,y-.066,z-.023),(x+width*.42,y-.050,z-.016),(x+width/2,y-.012,z)],.011,BRASS)
def panel(n,cx,cy,cz,w,h,ang=0):
    # The entire door assembly is rotated around its hinge/centre as a unit.
    start=len(parts)
    box(n+' thick board',(cx,cy,cz),(w,.066,h),WOOD,.012)
    box(n+' recessed raised panel',(cx,cy-.039,cz),(w*.76,.025,h*.82),LIGHT,.007)
    for x in (-1,1):
      box(n+' molded stile',(cx+x*w*.43,cy-.045,cz),(w*.115,.045,h*.93),WOOD,.007)
    for z in (-1,1):
      box(n+' molded rail',(cx,cy-.046,cz+z*h*.43),(w*.92,.045,h*.09),WOOD,.007)
    grip(n+' handle',cx+w*.28,cy-.069,cz,.09)
    for z in (-1,1):
      cyl(n+' hinge',(cx-w*.46,cy-.019,cz+z*h*.32),.018,.11,STEEL)
    # rotate about a consistent pivot via baked transform
    if ang:
      q=mathutils.Matrix.Rotation(ang,4,'Z');t=mathutils.Matrix.Translation((cx,cy,cz))
      for o in parts[start:]:o.matrix_world=t@q@t.inverted()@o.matrix_world
def armoire():
    w=1.68;h=2.1;d=.75
    box('Thick warped plinth',(0,0,.115),(w,.72,.14),WOOD,.033,angle=-.018)
    box('Layered crown lower',(0,0,1.99),(w,.74,.12),LIGHT,.019)
    box('Layered crown upper',(-.025,.012,2.067),(w*1.04,.78,.08),WOOD,.023)
    for x in (-.765,.765):
      box('Side board',(x,0,1.07),(.13,.70,1.84),WOOD,.019,tilt=(0,x*.021,0))
      box('Skinny front pilaster',(x,-.355,1.09),(.09,.085,1.90),LIGHT,.016)
    box('Loose boarded back',(0,.331,1.06),(1.44,.05,1.85),DARK,.012)
    for z in (.30,1.02,1.65):
      box('Underside shelf',(0,.01,z),(1.44,.59,.047),LIGHT,.010,angle=.012*sin(z*9))
    panel('Left askew door',-.37,-.29,1.08,.72,1.72,-.18)
    panel('Right half-open door',.46,-.39,1.11,.69,1.68,.37)
    for x in (-.62,.62):
      for y in (-.23,.23):turned('Bun foot',x,y,.10,.079,(x*.025,0))
    # Split veneer detail on lower front, a few dark fitted seams.
    path('Splintered cornice seam',[(-.74,-.38,.18),(-.39,-.383,.17),(-.18,-.38,.19)],.007,DARK)
def sideboard():
    for x in (-.79,.79):
      for y in (-.25,.25):turned('Low tapered foot',x,y,.20,.067,(x*.06,y*.08))
    box('Bottom frame',(0,0,.23),(1.91,.69,.19),WOOD,.03,angle=.035)
    box('Sunk center back',(0,.31,.54),(1.76,.05,.68),DARK)
    for x in (-.88,.88):box('Split carcass side',(x,.02,.56),(.11,.67,.67),WOOD,.023,tilt=(0,x*.05,0))
    box('Sagged middle shelf',(0,.015,.42),(1.73,.63,.055),LIGHT,angle=-.035)
    box('Center divider',(.20,.04,.57),(.072,.55,.63),WOOD,tilt=(0,-.045,0))
    box('Bow top deck',(-.04,-.006,.95),(1.95,.73,.11),WOOD,.035,angle=-.065,tilt=(0,.06,-.035))
    box('Exposed upper drawer',(-.48,-.29,.78),(.76,.49,.18),LIGHT,.016,angle=-.12)
    box('Dislocated drawer front',(-.50,-.55,.76),(.80,.08,.23),WOOD,.02,angle=-.12)
    grip('Left drawer crooked pull',-.50,-.59,.77,.24)
    panel('Single crooked cabinet door',.60,-.33,.53,.53,.56,.27)
    # Fractured lower apron and one dangling veneer board, not a random debris pile.
    box('Torn rail left',(-.61,-.335,.29),(.54,.075,.09),WOOD,.009,angle=-.08)
    box('Torn rail right',(.40,-.337,.28),(.78,.075,.09),LIGHT,.010,angle=.045)
    box('Split veneer',(-.12,-.34,.33),(.37,.042,.095),LIGHT,.006,tilt=(0,.32,.11))
def cot():
    # Bed length follows the old +Y axis; floor frame is intentionally crooked.
    for x in (-.48,.48):
      for y in (-.80,.80):
        path('Cast iron tubular leg',[(x,y,0),(x+.025,y,.11),(x-.014,y,.31),(x,y,.43)],.032,STEEL)
        cyl('Old rubber foot',(x,y,.018),.048,.035,DARK)
    for x in (-.48,.48):
      path('Bent bed rail',[(x,-.87,.37),(x,-.5,.354),(x-.015,0,.335),(x,.45,.353),(x,.87,.38)],.032,STEEL)
    for y in (-.86,.86):
      path('Tube end rail',[(-.48,y,.37),(0,y,.35),(.48,y,.38)],.032,STEEL)
    for j in range(11):
      y=-.77+j*.151
      path('Suspension crossbar',[(-.45,y,.35),(0,y,.315),(.45,y,.35)],.012,STEEL)
    for x in (-.48,.48):
      for y in (-.68,0,.68):
        cyl('Riveted rail lug',(x,y,.37),.043,.044,BRASS,(1,0,0))
    mattress=bow('Compressed ticking mattress',(0,-.004,.49),(1.03,1.84,.26),IVORY,.30,.034)
    from mathutils.bvhtree import BVHTree
    bpy.context.view_layer.update()
    bv=BVHTree.FromPolygons([mattress.matrix_world@v.co for v in mattress.data.vertices],[tuple(p.vertices) for p in mattress.data.polygons])
    def top_at(x,y):
      hit,_,_,_=bv.ray_cast(Vector((x,y,1.5)),Vector((0,0,-1)))
      return hit.z if hit else .48
    # Mattress tufts and crossed cotton tie stitches.
    for x in (-.29,0,.29):
      for y in (-.6,-.27,.065,.37):
        ball('Mattress recessed tuft',(x,y,top_at(x,y)+.002),(.016,.017,.007),DARK)
    bow('Flat aslant pillow',(.02,.58,.676),(.72,.40,.138),CLOTH,.35,.017)
    # Short folded blanket, pinned to one side with scalloped edge.
    vs=[];faces=[];nx=18;ny=13
    for j in range(ny):
      for i in range(nx):
        x=-.485+i/(nx-1)*.97;y=-.845+j/(ny-1)*.49
        z=top_at(x,y)+.035+.008*sin(i*.92+j*.37)
        vs.append((x,y,z))
    for j in range(ny-1):
      for i in range(nx-1):
        a=j*nx+i;faces.append((a,a+1,a+1+nx,a+nx))
    m=bpy.data.meshes.new('Draped blanket');m.from_pydata(vs,[],faces);m.update();o=bpy.data.objects.new('Draped blanket',m);bpy.context.collection.objects.link(o)
    mod=o.modifiers.new('Wool thickness','SOLIDIFY');mod.thickness=.013;apply(o,mod)
    for p in m.polygons:p.use_smooth=True
    finish(o,'Draped blanket',WINE)
    path('Blanket edge binding',[vs[i] for i in range(nx)],.010,CLOTH)
def pendulum():
    w=.59;h=1.98
    box('Skirt bottom',(0,0,.075),(.58,.37,.15),WOOD,.025)
    box('Lower pedestal',(0,.0,.19),(.50,.34,.12),LIGHT,.016)
    for x in (-.236,.236):
      box('Carved cabinet stiles',(x,0,.99),(.103,.34,1.60),WOOD,.022,tilt=(0,x*.09,0))
      box('Grooved face pilasters',(x,-.184,1.08),(.055,.042,1.53),LIGHT,.008)
    box('Pendulum cabinet back',(0,.145,.92),(.42,.055,1.58),DARK,.007)
    box('Clock chamber dark recess',(0,.033,1.61),(.434,.25,.45),DARK,.02)
    box('Shoulder ledge',(0,0,1.32),(.57,.38,.085),WOOD,.015)
    box('Crown lip',(0,0,1.86),(.59,.38,.084),LIGHT,.015)
    box('Worn stepped crest',(0,.01,1.94),(.48,.34,.073),WOOD,.02)
    # Clock face fronts forward, no numerals; visible hands and rim.
    cyl('Cast brass bezel',(0,-.193,1.61),.203,.048,BRASS,(0,1,0),48)
    cyl('Stained face',(0,-.225,1.61),.178,.025,IVORY,(0,1,0),48)
    for i in range(12):
      a=i*pi/6
      if i in (3,8):continue
      path('Faint tick',[(sin(a)*.151,-.241,1.61+cos(a)*.151),(sin(a)*.168,-.241,1.61+cos(a)*.168)],.003,DARK)
    path('Hour hand',[(0,-.248,1.61),(-.075,-.248,1.668)],.011,DARK)
    path('Minute hand',[(0,-.254,1.61),(.105,-.254,1.72)],.008,STEEL)
    ball('Central pin',(0,-.262,1.61),(.017,.009,.017),BRASS)
    # Visibly open (broken glass) door framing a real pendulum and hanging weights.
    for x in (-.17,.17):box('Pendulum door stile',(x,-.181,.82),(.047,.048,.88),LIGHT,.008)
    for z in (.39,1.25):box('Door crossbar',(0,-.181,z),(.39,.047,.061),WOOD,.01)
    path('Pendulum arm',[(-.016,.005,1.25),(.015,-.03,.86),(.055,-.04,.65)],.012,BRASS)
    cyl('Pendulum bob',(.055,-.044,.64),.106,.037,BRASS,(0,1,0),36)
    for x,z in [(-.107,.91),(.105,.99)]:
      path('Visible suspension wire',[(x,.065,1.23),(x,.065,z)],.005,STEEL)
      cyl('Hanging weight',(x,.065,z-.075),.026,.155,BRASS)
    grip('Door pull',.195,-.202,.87,.072)
def table():
    for x in (-.71,.71):
      for y in (-.43,.43):
        turned('Carved skewed leg',x,y,.93,.068,(x*.1,y*.13),WOOD)
        box('Tenon block',(x,y,.87),(.17,.17,.16),WOOD,.012)
    for y in (-.48,.48):box('Shaped long apron',(0,y,.84),(1.60,.085,.20),WOOD,.016)
    for x in (-.80,.80):box('Short apron',(x,0,.84),(.088,.90,.19),WOOD,.016)
    # Broad tabletop with real board seams, worn rolled edge and two splintered corners.
    box('Profiled tabletop lower',(.012,.012,.97),(1.88,1.18,.08),WOOD,.03,angle=-.022)
    for j in range(4):
      y=-.43+j*.287
      box('Solid table plank',(.014,y,1.029),(1.84,.281,.076),LIGHT,.009,angle=-.02)
    for x in (-.88,.88):path('Breadboard edge',[(x,-.54,1.05),(x,.54,1.05)],.008,WOOD)
    # Underneath, visible from high camera when overturned: stretcher braces and screw heads.
    box('Long under-table stretcher',(0,.0,.29),(1.44,.08,.095),WOOD,.012,angle=.018)
    for x in (-.67,.67):box('Side under-table stretcher',(x,0,.29),(.081,.82,.09),WOOD,.012)
    for x in (-.60,.60):
      for y in (-.39,.39):cyl('Visible corner bolt',(x,y,.90),.021,.02,STEEL)
def armchair():
    # Upholstery in a deep wine shade against the desaturated blue-green floor.
    box('Worn hardwood lower rail',(0,0,.14),(.95,.83,.15),WOOD,.042)
    for x in (-.39,.39):
      for y in (-.30,.30):turned('Short carved feet',x,y,.105,.047,(x*.08,y*.08))
    bow('Sagging sprung seat shell',(0,-.021,.38),(.91,.83,.34),WINE,.38,.043)
    bow('Loose seat cushion',(-.015,-.086,.56),(.74,.664,.17),CLOTH,.31,.055)
    # back is canted, with padding separated from its wood frame
    box('Old rear wooden frame',(0,.35,.70),(.88,.16,.68),WOOD,.030,tilt=(.07,.03,0))
    b=bow('Dished upholstered back',(.04,.275,.79),(.83,.23,.70),WINE,.44,.012)
    for x in (-.24,0,.24):
      for z in (.65,.86):
        ball('Fabric covered button',(x,.165,z),(.023,.016,.023),DARK)
    for x in (-.455,.455):
      # Rolled arm rests with curved lip and carved exposed supports.
      bow('Rolled fabric arm',(x,-.018,.69),(.225,.77,.225),WINE,.62,.009)
      turned('Carved arm support',x,-.30,.56,.052,(x*.025,.024))
      box('Rear arm mount',(x,.26,.45),(.12,.12,.43),WOOD,.019)
    # Sewn patch on exposed underside; tone contrast makes deformation readable.
    box('Tacked hessian underside',(.0,.0,.055),(.68,.56,.026),DARK,.012,angle=.02)
    for x in (-.31,.31):
      for y in (-.23,-.08,.08,.23):cyl('Upholstery tack',(x,y,.038),.012,.013,BRASS)

# Second pass: original fixtures and electronics. Atlas tile vocabulary is local to this batch.
ENAMEL,CERAMIC,IRON,NICKEL,BRONZE,BAKELITE,MARBLE,CRTGLASS=range(8)
GLASS=8
def ringed(n,rings,tile,axis='z',segments=40,caps=True,power=1):
    """Continuous profiled lathe/loft; ring tuples (centre x,y,z, radius1,radius2)."""
    vs=[];faces=[]
    def sp(x,p):return math.copysign(abs(x)**p,x)
    for x,y,z,rx,ry in rings:
      for i in range(segments):
        a=2*pi*i/segments;u=rx*sp(cos(a),power);v=ry*sp(sin(a),power)
        vs.append((x+u,y+v,z) if axis=='z' else (x+u,y,z-v))
    for j in range(len(rings)-1):
      for i in range(segments):
        a=j*segments+i;b=j*segments+(i+1)%segments;faces.append((a,b,b+segments,a+segments))
    if caps:faces.extend([tuple(reversed(range(segments))),tuple(range((len(rings)-1)*segments,len(rings)*segments))])
    m=bpy.data.meshes.new(n);m.from_pydata(vs,[],faces);m.update()
    o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
    for f in m.polygons:f.use_smooth=len(f.vertices)==4
    return finish(o,n,tile)
def ring(n,center,rx,ry,r,tile,axis='z',power=1):
    def sp(x,p):return math.copysign(abs(x)**p,x)
    x,y,z=center
    return path(n,[(x+rx*sp(cos(a),power),y+ry*sp(sin(a),power),z) if axis=='z' else (x+rx*sp(cos(a),power),y,z+ry*sp(sin(a),power)) for a in [i*2*pi/48 for i in range(48)]],r,tile,True,1)
def radiator():
    # Seven hollow two-column cast iron sections. Each is subtly bowed,
    # with real gaps between fins and sockets connecting the upper/lower manifolds.
    for i in range(7):
      x=-.43+i*.143;h=.83+(i%2)*.072
      bend=.008*sin(i*1.7)
      for y in (-.062,.062):
        rings=[]
        for z,r in [(.09,.025),(.12,.049),(.17,.048),(.23,.042),(.35,.039),(.55,.041),(.68,.043),(.76,.048),(h-.025,.045),(h,.025)]:
          rings.append((x+bend*sin(z*3),y+.009*sin(z*4+i),z,r*.93,r*.72))
        ringed('Cast iron heating column',rings,ENAMEL,segments=16)
      for z in (.14,h-.055):
        path('Cast curved bridge',[(x,-.066,z),(x,-.045,z+.021),(x,0,z+.025),(x,.044,z+.021),(x,.066,z)],.036,ENAMEL,res=2)
        cyl('Threaded connector',(x,0,z),.046,.14,IRON,(1,0,0),16)
      # raised manufacturer's rib and surface scallops
      path('Raised seam on rib',[(x-.008,-.099,.30),(x-.008,-.105,.52),(x-.008,-.100,.70)],.0045,IRON)
    for x in (-.48,.48):
      for z in (.15,.79):
        cyl('Terminal threaded plug',(x,0,z),.047,.07,NICKEL,(1,0,0),12)
        cyl('Hexagonal lock nut',(x,0,z),.057,.029,IRON,(1,0,0),6)
    path('Feed pipe',[(-.47,0,.79),(-.535,0,.79),(-.553,.02,.76),(-.553,.052,.68)],.025,IRON)
    cyl('Shutoff valve body',(-.53,0,.79),.045,.055,BRONZE,(1,0,0),12)
    cyl('Valve stem',(-.53,0,.846),.020,.075,BRONZE)
    ring('Worn valve wheel',(-.53,0,.879),.047,.047,.009,IRON)
    for a in (0,pi/2):path('Wheel spoke',[(-.53+.04*cos(a),.04*sin(a),.879),(-.53-.04*cos(a),-.04*sin(a),.879)],.008,IRON)
    for x in (-.36,.36):
      box('Bolted wall bracket',(x,.102,.41),(.10,.047,.15),IRON,.009)
      cyl('Wall bracket screw',(x,.136,.41),.021,.014,NICKEL,(0,1,0),10)
def basin():
    # A true concave basin, not a joined row of cuboid rims.
    ringed('Pedestal ceramic profile',[(0,0,.025,.225,.178),(0,0,.054,.235,.185),
      (0,0,.090,.215,.164),(-.018,.006,.22,.139,.118),(-.028,.012,.42,.122,.10),
      (-.006,.013,.59,.153,.135),(.048,.01,.68,.230,.158),(.052,.0,.74,.248,.17)],CERAMIC,segments=32,power=.67)
    # Continuous exterior/lip/interior, open circular drain and no caps in the bowl.
    rings=[(.055,0,.68,.27,.19),(.07,0,.73,.36,.25),(.105,0,.82,.51,.33),
      (.118,0,.91,.575,.371),(.126,0,.954,.565,.365),(.126,0,.974,.536,.338),
      (.12,0,.970,.505,.310),(.12,-.008,.929,.463,.278),(.11,-.026,.865,.379,.218),
      (.09,-.038,.802,.242,.150),(.086,-.041,.770,.080,.064),(.086,-.041,.765,.042,.041)]
    ringed('Integral hollow porcelain washbasin',rings,CERAMIC,segments=64,caps=False,power=.73)
    # Closed annular pedestal support underneath the drain, dark plug ring, strainer slots.
    ring('Recessed drain collar',(.086,-.041,.767),.045,.042,.012,NICKEL)
    cyl('Dark drain recess',(.086,-.041,.737),.040,.012,BAKELITE,verts=28)
    for a in range(4):
      x=.086+(a-1.5)*.014;path('Actual slots in strainer',[(x,-.064,.766),(x,-.020,.766)],.003,NICKEL)
    # Raised back edge and a single arched tap with two mismatched old knobs.
    path('Raised ceramic back lip',[(-.32,.235,.935),(-.16,.283,.975),(.08,.30,1.00),(.32,.276,.978),(.48,.228,.942)],.029,CERAMIC,res=2)
    for x in (-.08,.34):
      cyl('Tap washer',(x,.222,.982),.048,.022,NICKEL,verts=24)
      cyl('Tap spindle',(x,.222,1.03),.025,.074,BRONZE,verts=16)
    x=.13
    cyl('Central faucet seating',(x,.231,.991),.067,.046,NICKEL,verts=24)
    path('Curved faucet spout',[(x,.23,1.01),(x,.23,1.075),(x,.209,1.124),(x,.157,1.146),(x,.095,1.133),(x,.050,1.095),(x,.035,1.059)],.028,NICKEL,res=3)
    cyl('Faucet aerator',(x,.035,1.052),.033,.026,IRON,verts=24)
    for xx in (-.08,.34):
      ball('Rounded porcelain cross knob',(xx,.222,1.079),(.050,.021,.022),CERAMIC)
      ball('Cross knob short stem',(xx,.222,1.079),(.022,.048,.022),CERAMIC)
      cyl('Lost red blue cap' if xx<0 else 'Cap collar',(xx,.222,1.105),.019,.011,BRONZE,verts=16)
    # Cast sink waste and supply pipe at rear of base (not blocking the cavity).
    path('Exposed supply tube',[(.10,.145,.70),(.10,.145,.53),(.12,.184,.41),(.14,.223,.34)],.019,IRON)
def medicine():
    # Shallow enamel medicine cabinet with actual empty space and transparent shelves.
    box('Metal cabinet low skirt',(0,.0,.064),(1.15,.42,.09),ENAMEL,.022)
    box('Rolled cabinet top',(0,.0,1.28),(1.18,.44,.085),ENAMEL,.03)
    for x in (-.535,.535):
      box('Pressed steel side',(x,.02,.678),(.095,.41,1.20),ENAMEL,.016)
      box('Front rolled side lip',(x,-.195,.67),(.071,.064,1.19),NICKEL,.010)
    box('Dented rear painted steel',(0,.189,.67),(1.05,.05,1.19),ENAMEL,.018)
    box('Lower painted shelf',(0,-.015,.21),(1.04,.36,.066),ENAMEL,.012)
    for z in (.58,.95):
      box('Cut transparent glass shelf',(0,-.008,z),(1.04,.33,.022),GLASS,.003)
      for x in (-.48,.48):
        box('Shelf chrome bracket',(x,-.01,z-.022),(.065,.31,.035),NICKEL,.005)
    # Glass-fronted door is ajar, with a large clear pane in its real frame.
    start=len(parts);cx=.252;cy=-.223;cz=.72;w=.46;h=1.10
    for x in (-w/2,w/2):box('Door rolled side',(cx+x,cy,cz),(.055,.058,h),ENAMEL,.010)
    for z in (-h/2,h/2):box('Door frame cap',(cx,cy,cz+z),(w,.058,.065),ENAMEL,.010)
    box('Door clear glass insert',(cx,cy,cz),(w-.073,.018,h-.077),GLASS,.004)
    # Two short strips of crazed old putty at the broken corner.
    path('Door old rubber seal',[(cx-w*.40,cy-.024,cz-h*.44),(cx+w*.40,cy-.024,cz-h*.44),(cx+w*.40,cy-.024,cz+h*.43)],.005,BAKELITE)
    grip('Cabinet metal handle',cx-w*.39,cy-.040,cz,.09)
    bpy.context.view_layer.update()
    pivot=Vector((cx+w/2,cy,cz))
    t=mathutils.Matrix.Translation(pivot);q=mathutils.Matrix.Rotation(.47,4,'Z')
    for o in parts[start:]:o.matrix_world=t@q@t.inverted()@o.matrix_world
    for z in (.28,1.16):cyl('Visible cabinet hinge',(.505,-.221,z),.018,.09,NICKEL,verts=16)
    # Tactile reusable medicine flasks with rounded shoulder, collars, labels.
    for x,y,z,r,h,tile in [(-.32,.025,.25,.085,.25,CRTGLASS),(-.09,.045,.25,.067,.21,BRONZE),(.30,.02,.605,.085,.28,CRTGLASS),(-.29,.032,.968,.060,.24,BAKELITE)]:
      ringed('Old bottle',[(x,y,z,r*.72,r*.60),(x,y,z+.035,r,r*.75),(x,y,z+h*.60,r,r*.74),(x,y,z+h*.78,r*.38,r*.36),(x,y,z+h*.86,r*.36,r*.34)],tile,segments=24)
      cyl('Knurled medicine bottle cap',(x,y,z+h*.93),r*.42,h*.13,NICKEL,verts=20)
      box('Worn bottle label',(x,y-r*.73,z+h*.41),(r*1.12,.012,h*.29),CERAMIC,.006)
    # Half-empty tin on bottom shelf.
    cyl('Medicine tin',(.30,.005,.285),.087,.077,BRONZE,verts=24)
    cyl('Tin lid',(.30,.005,.328),.091,.018,NICKEL,verts=24)
def marble():
    # Antique service vanity with authentic veined slabs and shaped steel supports.
    for x in (-.53,.53):
      for y in (-.225,.225):
        path('Curved washstand support',[(x,y,.035),(x*1.035,y*1.07,.13),(x*.95,y,.40),(x*.94,y,.76),(x,y,.91)],.040,IRON,res=2)
        cyl('Foot pad',(x,y,.025),.052,.035,BAKELITE)
    box('Moulded stone lower shelf',(0,0,.20),(1.17,.54,.080),MARBLE,.022,angle=-.025)
    box('Stone central shelf',(0,0,.55),(1.16,.55,.067),MARBLE,.018,angle=.026)
    for y in (-.236,.236):path('Worn curved under-counter apron',[(-.56,y,.78),(-.43,y,.82),(-.28,y,.805),(0,y,.76),(.28,y,.80),(.43,y,.82),(.56,y,.78)],.027,IRON,res=2)
    for x in (-.57,.57):
      path('Side apron rib',[(x,-.22,.81),(x,0,.76),(x,.22,.81)],.023,IRON)
      for z in (.20,.55,.79):cyl('Riveted apron bolt',(x,-.26,z),.018,.014,BRONZE,(0,1,0),10)
    # Thick profiled slab, broad flat usable upper surface; worn chip at one
    # edge is modeled into a custom stepped perimeter, without floating debris.
    cx=.072
    loop=[(-.70,-.31),(-.56,-.35),(.55,-.35),(.66,-.32),(.72,-.25),(.72,.23),(.61,.30),(.52,.35),(-.61,.35),(-.72,.24),(-.71,-.18)]
    vs=[];faces=[]
    for z,scale in [(.925,.96),(.95,1),(1.01,1),(1.037,.95)]:
      for x,y in loop:vs.append((cx+x*scale,y*scale,z))
    N=len(loop)
    for j in range(3):
      for i in range(N):
        a=j*N+i;b=j*N+(i+1)%N;faces.append((a,b,b+N,a+N))
    faces.extend([tuple(reversed(range(N))),tuple(range(3*N,4*N))])
    mm=bpy.data.meshes.new('Chipped stone slab');mm.from_pydata(vs,[],faces);mm.update();o=bpy.data.objects.new('Chipped stone slab',mm);bpy.context.collection.objects.link(o)
    mod=o.modifiers.new('Stone edge bevel','BEVEL');mod.width=.007;mod.segments=2;apply(o,mod);finish(o,'Scuffed marble counter',MARBLE,.07)
    path('Short split through marble corner',[(.62,-.302,1.027),(.55,-.265,1.039),(.52,-.216,1.041),(.45,-.185,1.042)],.004,IRON)
def television():
    # Squat Bakelite shell, true inset bezel, convex screen and rounded edges.
    # Loft is authored back-to-front along -y with ring order corrected below.
    rings=[(0,.29,.355,.39,.295),(0,.262,.355,.453,.338),(0,.15,.355,.48,.355),
      (-.008,-.16,.355,.49,.365),(-.008,-.28,.355,.472,.348),(-.008,-.326,.355,.430,.318)]
    # For axis y, X/Z cross section is clockwise viewed forward; use positive y rings.
    ringed('Rounded Bakelite television casing',list(reversed(rings)),BAKELITE,axis='y',segments=48,power=.35)
    center=(-.071,-.329,.398)
    # A well-defined old bezel is a real continuous annular rim.
    ring('Outer screen gasket',center,.336,.252,.024,IRON,axis='y',power=.38)
    ring('Inset aged nickel screen trim',(-.071,-.349,.398),.307,.223,.011,NICKEL,axis='y',power=.38)
    # Concave edge to convex glass centre; all screen rings closed and softly curved.
    x,z=-.071,.398
    glassrings=[(x,-.393,z,.022,.017),(x,-.391,z,.13,.10),(x,-.383,z,.245,.178),(x,-.366,z,.299,.218),(x,-.351,z,.307,.223)]
    ringed('Convex cold glass surface',glassrings,CRTGLASS,axis='y',segments=48,power=.42)
    # Small low-contrast fracture, no emission or unnecessary interface.
    path('Hairline under glass',[(x+.19,-.379,z+.11),(x+.155,-.388,z+.05),(x+.187,-.383,z+.012),(x+.14,-.389,z-.05)],.0018,IRON)
    # Vent slits on side panel have visible depth (dark inset plus individual grille ridges).
    box('Recessed speaker strip',(.338,-.318,.275),(.19,.035,.275),IRON,.014)
    for j in range(9):box('Speaker grille slat',(.338,-.341,.17+j*.025),(.146,.016,.009),BAKELITE,.002)
    cyl('Station selector bezel',(.335,-.340,.539),.052,.024,NICKEL,(0,1,0),24)
    cyl('Station selector knob',(.335,-.361,.539),.040,.028,BAKELITE,(0,1,0),20)
    # This entire mute dial is exported under the existing animated Mute dial transform.
    cyl('MUTE dial bezel',(.338,-.346,.119),.055,.019,BRONZE,(0,1,0),24)
    cyl('MUTE dial knob',(.338,-.369,.119),.044,.034,BAKELITE,(0,1,0),24)
    for i in range(12):
      a=i*2*pi/12;x0=.338+.044*cos(a);z0=.119+.044*sin(a)
      path('MUTE dial grip ridge',[(x0,-.366,z0),(x0,-.385,z0)],.004,NICKEL)
    path('MUTE dial pointer',[(.338,-.386,.119),(.358,-.386,.136)],.004,CERAMIC)
    for x in (-.29,.29):
      for y in (-.17,.19):box('Bakelite foot',(x,y,.015),(.13,.12,.038),BAKELITE,.014)
    for j in range(6):box('Rear ventilation ridge',(-.29+j*.095,.29,.47),(.055,.035,.22),IRON,.009)
    path('Short coiled mains lead',[(.20,.296,.14),(.25,.33,.09),(.30,.31,.04),(.35,.31,.025),(.40,.27,.036)],.016,BAKELITE)
def receiver():
    # Long tabletop receiver, old squat profile, brushed face and tactile controls.
    box('Rounded radio cabinet',(0,0,.18),(1.28,.44,.36),BAKELITE,.038)
    box('Rolled face plate',(0,-.217,.18),(1.23,.045,.31),ENAMEL,.022)
    box('Inset speaker cavity',(-.34,-.245,.19),(.48,.026,.23),IRON,.012)
    for i in range(13):
      x=-.55+i*.034
      box('Perforated narrow grille rib',(x,-.260,.19),(.016,.020,.199),NICKEL,.005)
    # Tuning glass, scale and needle remain visible on dark dial track.
    box('Long dark frequency recess',(.25,-.244,.236),(.61,.030,.125),BAKELITE,.008)
    box('Frequency face',(.25,-.264,.236),(.574,.018,.104),CRTGLASS,.005)
    for i in range(18):
      x=-.005+i*.030
      box('Tuning scale tick',(x,-.275,.246),(.003,.004,.027 if i%4==0 else .015),CERAMIC,.001)
    box('Tuning pointer',(.364,-.278,.236),(.009,.008,.087),BRONZE,.001)
    for x,r in [(-.059,.047),(.107,.036),(.273,.041),(.506,.058)]:
      cyl('Knob brass mounting ring',(x,-.254,.096),r*1.11,.018,BRONZE,(0,1,0),24)
      cyl('Control knob',(x,-.276,.096),r,.037,BAKELITE,(0,1,0),24)
      for j in range(10):
        a=j*pi*.2
        path('Knurled tuning ridges',[(x+r*cos(a),-.268,.096+r*sin(a)),(x+r*cos(a),-.293,.096+r*sin(a))],.003,IRON)
      path('Index mark',[(x,-.296,.096),(x+.022,-.296,.116)],.003,IVORY)
    for x in (-.48,.48):
      for y in (-.15,.13):box('Recessed rubber foot',(x,y,.012),(.124,.105,.032),BAKELITE,.012)
    # Real external seams and ventilation ribs along the rear.
    path('Radio seam',[(-.58,.15,.35),(-.58,.18,.32),(.56,.18,.32),(.58,.14,.35)],.008,IRON)
    for i in range(10):box('Top ventilation slots',(-.39+i*.087,.104,.361),(.048,.104,.008),IRON,.003)
BATH_BUILDERS={'Accordion radiator':radiator,'Crooked basin':basin,'Glass medicine shelf':medicine,
               'Scuffed marble shelf':marble,'Rounded CRT with mute dial':television,'Long tuning receiver':receiver}

# Third-pass revised story objects. Empty frames remain empty and actual family
# photograph/paper materials remain on the historical renderer IDs.
WALNUT,PINE,CORK,PAPER,BRONZEWOOD,SHADOW,RUG,WEFT=range(8)
RETAINED={'Splintered triple frame':{'Frame paper'},
          'Swollen photograph frame':{'Portrait mount','Print missing its centre'},
          'Pinboard of erasures':{'Folded drawing'}}
PAPER_VARIANTS={'Frame paper':('Blank_A','Blank_B','Blank_C'),
    'Portrait mount':('Mount',),'Print missing its centre':('Photo',),
    'Folded drawing':('Note_A','Note_B','Note_C')}
def profiled_ring(n,w,h,d,m,tile,phase=0,style=0):
    """Continuous asymmetric mitered molding with real recessed opening."""
    zc=h/2;innerw=w-2*m;innerh=h-2*m
    prof=[(w*.962,h*.975,d*.49),(w,h,d*.22),(w,h,-d*.20),
          (w-.012,h-.012,-d*.39),(w-.024,h-.024,-d*.49),
          (w-m*.54,h-m*.54,-d*.61),(w-m*.72,h-m*.72,-d*.58),
          (innerw+m*.48,innerh+m*.48,-d*.46),(innerw+m*.24,innerh+m*.24,-d*.34),
          (innerw,innerh,-d*.49),(innerw,innerh,d*.25),(innerw+.014,innerh+.014,d*.49)]
    vs=[];faces=[]
    for ii,(ww,hh,y) in enumerate(prof):
      x=ww/2;z=hh/2;c=min(.023 if style==1 else .014,x*.11,z*.08)
      corners=[(-x+c,-z),(0,-z),(x-c,-z),(x,-z+c),(x,0),(x,z-c),(x-c,z),(0,z),
               (-x+c,z),(-x,z-c),(-x,0),(-x,-z+c)]
      for j,(xx,zz) in enumerate(corners):
        # Slightly bowed old joinery, differing corners and a compressed mitre.
        wx=xx + .012*w*sin(zz/max(h,.001)*pi*2+phase) - .009*w*sin(j*1.6+phase)
        wz=zz + .010*h*sin(xx/max(w,.001)*pi*3+phase)
        wy=y + .035*d*sin(j*1.5+phase) + .014*d*sin(ii*.9+j)
        if j==6 and style==2 and 3<=ii<=7:
          wx-=m*.12;wz-=m*.13;wy+=d*.07
        vs.append((wx,wy,wz+zc))
    S=12
    for j in range(len(prof)):
      k=(j+1)%len(prof)
      for i in range(S):
        ni=(i+1)%S;faces.append((j*S+i,j*S+ni,k*S+ni,k*S+i))
    mesh=bpy.data.meshes.new(n);mesh.from_pydata(vs,[],faces);mesh.update()
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.triangulate(bm,faces=list(bm.faces));bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o);finish(o,n,tile)
    # Continuous inner rebate with a real fine bead, interrupted at damaged corner.
    xx=innerw/2+.006;zz=innerh/2+.006
    bead=[(-xx,-d*.52,zc-zz),(xx,-d*.52,zc-zz),(xx,-d*.52,zc+zz),(-xx,-d*.52,zc+zz)]
    if style==2:
      for j,k in ((0,1),(1,2),(3,0)):path(n+' chipped bead',[bead[j],bead[k]],min(m*.095,.009),PINE)
      path(n+' interrupted bead',[bead[3],(0,-d*.52,zc+zz)],min(m*.095,.009),PINE)
    else:path(n+' worn gilt inner bead',bead,min(m*.095,.009),BRONZEWOOD if style==1 else PINE,True,1)
    # Mitre gaps and exposed wood chips at the fittings; intentional and sparse.
    for sx,sz in ((-1,-1),(1,-1),(-1,1),(1,1)):
      a=(sx*w*.48,-d*.615,zc+sz*h*.48);b=(sx*(w*.48-m*.76),-d*.619,zc+sz*(h*.48-m*.76))
      path('Mitred joinery seam',[a,b],min(m*.035,.004),SHADOW,res=0)
    if style in (1,2):
      for x,z in [(-w*.39,.036),(w*.43,h*.88)]:
        path('Exposed chipped wood grain',[(x,-d*.59,z),(x+.025,-d*.61,z+.007),(x+.05,-d*.59,z+.005)],min(.006,m*.08),PINE)
def transform_parts(start,m):
    bpy.context.view_layer.update()
    for o in parts[start:]:o.matrix_world=m@o.matrix_world
def frame_unit(n,w,h,d,bead,style):
    # Recessed fabric/board backing shows through missing paper corners.
    box(n+' pressed linen backing',(0,d*.27,h/2),(w*.93,d*.30,h*.93),WEFT,.008)
    profiled_ring(n+' heavy shaped wooden rails',w,h,d,bead,WALNUT,phase=style*.83,style=style)
    if style==1:
      # Two distinct elevations of molding and a narrow aged brass strip.
      profiled_ring(n+' aged inner rebate',w*.93,h*.96,d*.70,bead*.51,PINE,.48,0)
    # Subtle fasteners on the visible mounting rail.
    for x,z in [(-w/2+bead*.48,bead*.45),(w/2-bead*.48,h-bead*.47)]:
      cyl(n+' aged fastening pin',(x,-d*.54,z),min(.010,bead*.13),.008,BRONZEWOOD,(0,1,0),12)
def triple_frame():
    for k,(m,w,d,h) in enumerate(sorted(named_part('Splintered triple frame','Dark frame'),key=lambda a:a[0].translation.x)):
      start=len(parts);frame_unit('Small portrait '+str(k+1),w,h*1.04,d,.058,k)
      transform_parts(start,m)
def large_frame():
    m,w,d,h=named_part('Swollen photograph frame','Old portrait backing')[0]
    start=len(parts);frame_unit('Family portrait',w,h*1.04,d,.125,1)
    # Broad sloping inner ornamented wood/metal ledge. Antique detail reads at distance.
    for x,z in [(-w*.446,h*.185),(-w*.447,h*.45),(-w*.446,h*.73),(w*.446,h*.185),(w*.446,h*.45),(w*.446,h*.73)]:
      ring('Small worn carved rosette',(x,-d*.58,z),.026,.041,.005,BRONZEWOOD,axis='y',power=.57)
    for x in (-w*.38,w*.38):
      cyl('Hanging frame nail',(x,-d*.47,h*.971),.011,.008,BRONZEWOOD,(0,1,0),12)
    path('Split on bottom rail',[(-w*.42,-d*.58,.052),(-w*.33,-d*.61,.061),(-w*.22,-d*.60,.036),(-w*.14,-d*.58,.041)],.0045,SHADOW)
    transform_parts(start,m)
def pinboard():
    m,w,d,h=named_part('Pinboard of erasures','Bowed cork')[0];start=len(parts)
    # Worn cork pressed into a slightly deformed rim, with dark exposed
    # channels and the old paper still attached to its own transforms.
    box('Inset granular cork',(0,d*.075,h*.52),(w*.94,d*.53,h*.96),CORK,.018)
    profiled_ring('Old pressboard timber edge',w,h*1.04,d,.078,WALNUT,.94,2)
    for x,z in [(-w*.45,.072),(w*.45,.082),(-w*.45,h*.95),(w*.45,h*.94)]:
      cyl('Countersunk corner fixing',(x,-d*.595,z),.012,.011,BRONZEWOOD,(0,1,0),14)
    # Exposed crumbling edge of the cork panel in just two recessed areas.
    path('Cork edge torn around lower lip',[(-w*.35,-d*.34,.083),(-w*.23,-d*.37,.12),(-w*.14,-d*.33,.094)],.005,SHADOW)
    transform_parts(start,m)
    for j,(m,w,d,h) in enumerate(sorted(named_part('Pinboard of erasures','Folded drawing'),key=lambda a:a[0].translation.x)):
      start=len(parts);x=.012*sin(j*2.35);z=h*.90
      cyl('Pin shaft',(x,-d*.50,z),.008,.016,BRONZEWOOD,(0,1,0),12)
      ball('Rounded drawing pin head',(x,-d*.73,z),(.014,.007,.014),BRONZEWOOD if j%3 else PINE)
      transform_parts(start,m)
def rug():
    # A real local corner curl folds back toward the centre; the other
    # three quarters lie flat. Pattern UVs follow the original textile.
    w=1.90;dep=1.13;nx=57;ny=45;vs=[];faces=[]
    for j in range(ny):
      v=j/(ny-1);base_y=-dep/2+v*dep
      for i in range(nx):
        u=i/(nx-1);x=-w/2+u*w
        # Irregular old side edges and one partially torn leading corner.
        x+=.004*sin(v*28+u*5)*(abs(u-.5)*2)**8
        side=max(0,min(1,(u-.53)/.47));side=side*side*(3-2*side)
        t=max(0,(.177-v)*dep);rr=.061
        theta=min(t/rr,pi*.96)
        fold_y=-dep/2+.177*dep-rr*sin(theta)
        yy=base_y+(fold_y-base_y)*side if t>0 else base_y
        z=.018+.0015*sin(u*13+v*11)*sin(v*pi)
        z+=side*rr*(1-cos(theta))
        vs.append((x,yy,z))
    for j in range(ny-1):
      for i in range(nx-1):
        a=j*nx+i;faces.append((a,a+1,a+1+nx,a+nx))
    # Top, separate plain coarse backing, and thin bound edge volume.
    m=bpy.data.meshes.new('Warped rug textile');m.from_pydata(vs,[],faces);m.update()
    top=bpy.data.objects.new('Heavy warped textile with full medallion',m);bpy.context.collection.objects.link(top)
    for f in m.polygons:f.use_smooth=True
    finish(top,'Heavy warped textile with full medallion',RUG)
    uv=m.uv_layers.new(name='Cloth continuous UV');uv.active_render=True
    for li in m.loops:
      idx=li.vertex_index;u=(idx%nx)/(nx-1);v=(idx//nx)/(ny-1)
      uv.data[li.index].uv=((RUG%4+.035+.93*u)/4,(RUG//4+.035+.93*v)/2)
    top['rug_uv_custom']=True
    bvs=[tuple(v.co-Vector(v.normal)*.014) for v in m.vertices]
    bm=bpy.data.meshes.new('Wool underside');bm.from_pydata(bvs,[],[tuple(reversed(f)) for f in faces]);bm.update()
    bottom=bpy.data.objects.new('Undyed worn reverse of curled rug',bm);bpy.context.collection.objects.link(bottom)
    for f in bm.polygons:f.use_smooth=True
    finish(bottom,'Undyed worn reverse of curled rug',WEFT)
    # Bridge the actual perimeter: old thick wool edging, not a floating plane.
    rim=[*range(nx),*(j*nx+nx-1 for j in range(1,ny)),*((ny-1)*nx+i for i in range(nx-2,-1,-1)),*(j*nx for j in range(ny-2,0,-1))]
    ev=vs+bvs;ef=[]
    for j,a in enumerate(rim):
      b=rim[(j+1)%len(rim)];ef.append((a,a+len(vs),b+len(vs),b))
    em=bpy.data.meshes.new('Thick stitched border');em.from_pydata(ev,[],ef);em.update()
    e=bpy.data.objects.new('Wool binding edge',em);bpy.context.collection.objects.link(e);finish(e,'Wool binding edge',WEFT)
    for idx in (0,1): # front and rear seam, physically attached
      row=0 if idx==0 else ny-1
      path('Rounded sewn edge',[vs[row*nx+i] for i in range(nx)],.0055,WEFT)
      for j in range(31):
        i=1+int(j*(nx-3)/30);a=Vector(vs[row*nx+i]);b=Vector(vs[(row+1 if row==0 else row-1)*nx+i])
        tangent=(a-b).normalized()
        for k in (-1,0,1):
          start=a+Vector((k*.004,0,.001))
          length=.023+.010*(.5+.5*sin(j*1.95+k))
          mid=start+tangent*(length*.53)+Vector((.003*sin(j+k),0,-.004))
          end=start+tangent*length+Vector((.006*sin(j+k*2),0,-.012))
          if end.z<.010:end.z=.010
          path('Frayed short thread',[start,mid,end],.0025,WEFT,res=0)
    for i in (0,nx-1):path('Side selvage',[vs[j*nx+i] for j in range(ny)],.0055,WEFT)
def warp_beam(n,positions,w,d,tile):
    rings=[(x,y,z,wx*w*.5,wy*d*.5) for x,y,z,wx,wy in positions]
    return ringed(n,rings,tile,segments=16,power=.40)
def door_frame():
    # Old exaggerated vertical dimensions, visibly skewed, with substantial
    # layered architraves, long recessed panels and a bent lower threshold.
    for side in (-1,1):
      ht=3.58 if side<0 else 3.28;x=side*.458
      positions=[(x,0,0,1.10,1.1),(x,0,.10,1.15,1.12),(x+side*.014,0,.24,.92,.9),
        (x-side*.021,-.006,.95,1.01,1),(x+side*.015,0,1.82,.95,1.02),
        (x-side*.028,.008,2.50,1.03,1),(x-side*.019,0,ht-.16,.98,.95),(x,0,ht,1.06,1.0)]
      warp_beam('Bent solid door jamb',positions,.137,.13,WALNUT)
      # Broad molded facing, with a second smaller recessed bead.
      warp_beam('Layered weathered architrave',[(xx,-.059,z,wx*.90,.44) for xx,_,z,wx,_ in positions],.142,.092,PINE)
      path('Recessed jamb dark line',[(xx-side*.045,-.076,z) for xx,_,z,_,_ in positions],.010,SHADOW)
      path('Long polished edge',[(xx+side*.033,-.079,z) for xx,_,z,_,_ in positions],.009,WALNUT)
      box('Stepped scarred jamb foot',(x,-.018,.083),(.156,.146,.166),WALNUT,.019)
      box('Mitered jamb capital',(x,-.016,ht-.047),(.157,.141,.124),WALNUT,.014)
    # Uneven lintel slopes down visibly from left to right; extra molding is
    # part of the actual door frame, not separate debris.
    cx=0;z=3.36
    for yy,zz,ww,hh,tile in [(0,z,1.02,.16,WALNUT),(-.052,z-.035,1.025,.075,PINE),(-.060,z+.065,1.04,.059,WALNUT)]:
      box('Layered skewed lintel',(cx,yy,zz),(ww,.105,hh),tile,.017,tilt=(0,.26,0))
    box('Split lintel chipped end',(-.407,-.068,3.54),(.14,.060,.094),PINE,.008,tilt=(0,.36,0))
    # Low threshold ties the suspended false doorway together.
    box('Worn bent wooden threshold',(0,.003,.035),(1.00,.126,.069),WALNUT,.021,tilt=(0,.018,0))
    # Door is crooked but substantial. The tall inset surfaces are real deep trim.
    start=len(parts)
    box('Thick dark false door slab',(0,.018,1.735),(.775,.064,3.12),WALNUT,.013)
    for x in (-.347,.347):box('Broad door stile',(x,-.039,1.735),(.087,.043,3.05),WALNUT,.009)
    for zz,hh in [(.275,.16),(1.30,.135),(2.24,.125),(3.20,.14)]:
      box('Carved structural door rail',(0,-.044,zz),(.75,.041,hh),PINE,.012)
    for za,hh,ww in [(.38,.86,.620),(1.42,.73,.604),(2.36,.71,.612)]:
      # Recessed dark panels with pronounced bevel frame.
      box('Recessed solid panel',(0,-.016,za+hh/2),(ww,.016,hh),SHADOW,.010)
      qstart=len(parts);profiled_ring('Layered inset door trim',ww,hh,.058,.048,WALNUT,.50,0)
      for o in parts[qstart:]:o.location.z+=za;o.location.y-=.036
    # Real metal hinges and old porcelain knob on escutcheon.
    for zz in (.62,2.69):
      box('Hinge strap',(-.372,-.067,zz),(.133,.025,.166),BRONZEWOOD,.007)
      cyl('Old hinge barrel',(-.425,-.063,zz),.017,.178,BRONZEWOOD,verts=16)
      for dx in (-.031,.028):cyl('Dark hinge screw',(-.37+dx,-.083,zz),.008,.008,SHADOW,(0,1,0),10)
    gripx=.286
    box('Long dark escutcheon',(gripx,-.076,1.43),(.069,.016,.205),BRONZEWOOD,.012)
    ball('Worn enamel doorknob',(gripx,-.109,1.478),(.046,.032,.039),PAPER)
    cyl('Dark keyhole',(gripx,-.089,1.361),.010,.007,SHADOW,(0,1,0),12)
    path('Worn scratch in door',[(-.21,-.062,.53),(-.15,-.068,.66),(-.181,-.069,.73)],.003,PINE)
    # Tilt only slab/panels, adding asymmetry but not altering prefab transform.
    bpy.context.view_layer.update()
    pivot=Vector((0,.018,.17));tm=mathutils.Matrix.Translation(pivot)
    q=mathutils.Matrix.Rotation(-.022,4,'Y')
    for o in parts[start:]:o.matrix_world=tm@q@tm.inverted()@o.matrix_world
def chair_leg(n,x,y,back):
    # Tapered squared/faceted old birch construction with curved ankle.
    leanx=x*.17;leany=y*.13 if back else y*.04
    rings=[]
    for z,rx,ry in [(0,.032,.032),(.08,.034,.034),(.20,.027,.027),(.34,.032,.032),(.49,.044,.040),(.56,.045,.045)]:
      k=(1-z/.56)**2;rings.append((x+leanx*k,y+leany*k,z,rx,ry))
    ringed(n,rings,WALNUT,segments=16,power=.45)
def jagged_post(n,x,y,height,dx):
    seg=12;vs=[];faces=[]
    for z,r in [(.55,.047),(.67,.043),(.65+height*.68,.032),(.65+height,.030)]:
      k=max(0,(z-.60)/max(height,.001))
      for i in range(seg):
        a=i*2*pi/seg;rr=math.copysign(abs(cos(a))**.45,cos(a));ss=math.copysign(abs(sin(a))**.45,sin(a))
        zz=z+(0 if z<.65+height-.00001 else (.013*sin(a*3+1)+.007*cos(a*5)))
        vs.append((x+dx*k+r*rr,y+.028*k+r*.76*ss,zz))
    for j in range(3):
      for i in range(seg):
        a=j*seg+i;b=j*seg+(i+1)%seg;faces.append((a,b,b+seg,a+seg))
    faces.append(tuple(reversed(range(seg))))
    mesh=bpy.data.meshes.new(n);mesh.from_pydata(vs,[],faces);mesh.update()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o);finish(o,n,WALNUT)
    top=vs[-seg:];cx=sum(v[0] for v in top)/seg;cy=sum(v[1] for v in top)/seg
    top=top+[(cx,cy,.65+height-.014)];tf=[(seg,i,(i+1)%seg) for i in range(seg)]
    mesh=bpy.data.meshes.new('Raw layered wood fracture');mesh.from_pydata(top,[],tf);mesh.update()
    o=bpy.data.objects.new('Raw layered wood fracture',mesh);bpy.context.collection.objects.link(o);finish(o,'Raw layered wood fracture',PINE)
def broken_chair():
    for x in (-.225,.225):
      for y in (-.232,.232):chair_leg('Bent tapered hardwood chair leg',x,y,y>0)
    for y in (-.25,.25):
      box('Mortised seat rail',(0,y,.49),(.51,.076,.122),WALNUT,.012)
      box('Lower worn cross brace',(0,y,.24),(.48,.049,.048),WALNUT,.008,angle=.036*sin(y*14))
    for x in (-.236,.236):
      box('Side apron',(x,0,.49),(.076,.50,.119),WALNUT,.013)
      box('Side stretcher',(x,0,.26),(.048,.48,.054),WALNUT,.009)
      for y in (-.227,.227):cyl('Pine mortise plug',(x,y,.51),.019,.008,PINE,(0,1,0),10)
    # Convincing scooped hardwood seat, rounded front, compressed rear lip.
    ringed('Saddle shaped worn hardwood seat',[(0,0,.555,.267,.296),(0,0,.574,.296,.325),
      (0,0,.620,.302,.327),(.002,-.008,.648,.290,.313),(0,-.014,.651,.248,.268),
      (-.006,-.013,.632,.151,.170),(0,-.006,.624,.035,.038)],WALNUT,segments=48,power=.36)
    # Broad shallow exposed varnish patch and joint splits conform to that seat.
    path('Small long seat split',[(-.154,-.245,.643),(-.168,-.112,.634),(-.174,-.005,.628),(-.167,.098,.634)],.0035,SHADOW)
    path('Chipped front seat edge',[(.06,-.322,.629),(.12,-.322,.629),(.165,-.315,.631)],.006,PINE)
    jagged_post('Left broken remaining back upright',-.224,.246,.253,-.016)
    jagged_post('Right broken remaining back upright',.224,.246,.182,.014)
    # Remaining incomplete curved backrest, a shaped old top rail with snapped
    # end clearly visible. The seat therefore reads as a chair, not a stool.
    coords=[(-.236,.269,.835),(-.155,.282,.850),(-.063,.285,.849),(.044,.276,.835)]
    path('Lower surviving curved backrest rail',coords,.027,WALNUT,res=2)
    # Raw cut and protruding splinters at the broken free rail end.
    ball('Raw exposed backrail end',(.047,.276,.835),(.012,.026,.021),PINE)
    for dy,dz in [(-.012,.010),(.009,-.010),(.014,.006)]:
      path('Split backrest wood fibre',[(.02,.276+dy,.835+dz),(.065,.275+dy*.8,.835+dz*.7)],.005,PINE,res=0)
    # Original chair joints: short left diagonal remnant and dark empty sockets.
    path('Broken secondary backrest remnant',[(-.22,.251,.716),(-.145,.259,.735),(-.10,.257,.746)],.018,WALNUT)
    for x in (-.09,.025,.126):cyl('Empty mortise socket',(x,.251,.648),.016,.005,SHADOW,verts=12)
STORY_BUILDERS={'Splintered triple frame':triple_frame,'Swollen photograph frame':large_frame,
                'Pinboard of erasures':pinboard,'Heavy rug with turned edge':rug,
                'Door frame that stretches':door_frame,'Chair without back':broken_chair}

# Fourth pass. Detailed domestic fragments; preserve historic material palette.
ASH,ENDGRAIN,GREEN,PLUSH,AGEDMETAL,SOOT,DIAL,SILVER=range(8)
def clock_without_numbers():
    # Antique asymmetric octagonal mantel clock: substantial recessed face and bezel.
    ringed('Ash case moulding',[(0,.06,.36,.25,.28),(0,.035,.36,.31,.34),
       (-.007,-.015,.36,.318,.35),(-.007,-.058,.36,.30,.335),(0,-.077,.36,.28,.31)],ASH,axis='y',segments=32,power=.65)
    ringed('Inset oxidised bezel',[(0,-.084,.36,.269,.301),(0,-.095,.36,.264,.296),
       (0,-.108,.36,.248,.278),(0,-.101,.36,.241,.269)],AGEDMETAL,axis='y',segments=48,caps=False,power=.8)
    ringed('Stained blank clock dial',[(0,-.091,.36,.239,.267),(0,-.103,.36,.238,.266)],DIAL,axis='y',segments=48,power=.8)
    # No numerals or time marks: intentionally blank face, bent surviving hand.
    cyl('Exposed pivot',(.007,-.122,.348),.027,.023,AGEDMETAL,(0,1,0))
    path('Bent blue-black hand',[(.007,-.142,.348),(.033,-.144,.409),(.044,-.139,.475),(.070,-.14,.519)],.012,SOOT,res=2)
    ball('Small broken hand stump',(.007,-.144,.348),(.035,.009,.014),SOOT)
    box('Back keyhole housing',(0,.063,.17),(.11,.024,.15),ENDGRAIN,.012)
    for x,z in [(-.218,.17),(.218,.55),(-.218,.55)]:
       cyl('Old brass screw',(x,-.09,z),.012,.013,AGEDMETAL,(0,1,0),12)
    path('Split lower ash molding',[(-.21,-.069,.107),(-.17,-.079,.116),(-.13,-.078,.123)],.006,ENDGRAIN)
def poly_prism(n,outline,y0,y1,tile,bevel=.004):
    # Irregular glass and layered timber boards, real thickness and faceted edge.
    vs=[(x,y,z) for y in (y0,y1) for x,z in outline];N=len(outline)
    fs=[tuple(range(N)),tuple(reversed(range(N,2*N)))]
    for i in range(N):j=(i+1)%N;fs.append((i,N+i,N+j,j))
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update()
    import bmesh
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
    o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o)
    if bevel:
      mod=o.modifiers.new('Fine weathered edge','BEVEL');mod.width=bevel;mod.segments=2;apply(o,mod)
    return finish(o,n,tile)
def mirror_splinter():
    outline=[(-.25,.04),(.208,.0),(.245,.28),(.188,.43),(.255,.87),(.126,1.30),(-.155,1.255),(-.235,.98),(-.194,.69),(-.255,.38)]
    poly_prism('Delaminated jagged wooden back',outline,.01,.067,ENDGRAIN,.005)
    # Broken major portions separated by gaps, not just texture.
    shards=[
      [(-.204,.07),(.177,.035),(.216,.28),(.024,.43),(-.19,.33)],
      [(-.214,.38),(.012,.455),(-.055,.69),(-.177,.67)],
      [(.034,.457),(.217,.30),(.158,.45),(.217,.87),(.072,.80),(-.041,.70)],
      [(-.18,.72),(-.044,.736),(.064,.825),(-.078,1.17),(-.153,1.22),(-.211,.98)],
      [(-.06,1.195),(.092,1.263),(.219,.875),(.086,.848)]]
    for j,s in enumerate(shards):
      poly_prism('Silvered broken glass shard '+str(j),s,-.049+(.003*j),-.014+(.003*j),SILVER,.0015)
    # Exposed wood shows along the missing corners and old fastening frame.
    for a,b in zip(outline,outline[1:]+outline[:1]):
      if a==outline[4] or a==outline[7]:continue
      path('Splintered moulded frame edge',[(a[0],-.032,a[1]),(b[0],-.032,b[1])],.017,ASH,res=2)
    for x,z in [(-.17,.23),(.192,.77),(-.16,1.1)]:
      box('Oxidised mirror fixing clip',(x,-.046,z),(.047,.021,.065),AGEDMETAL,.007)
    for x,z in [(-.202,.68),(.221,.425)]:
      path('Peeled back veneer strip',[(x,.015,z-.12),(x+.012,.06,z),(x+.027,.09,z+.12)],.009,ASH,res=1)
def toy_loop():
    # Worn child's rabbit with one asymmetric floppy long ear. Continuous soft pieces
    # are sculpted at readable scale and stitched together.
    ball('Collapsed fabric torso',(0,0,.20),(.165,.113,.19),GREEN)
    head=ball('Drooping plush head',(-.045,-.012,.40),(.145,.123,.137),PLUSH);head.rotation_euler[1]=-.18
    ball('Worn muzzle',(-.047,-.103,.374),(.086,.045,.06),PLUSH)
    for x,r in [(-.109,.021),(.015,.023)]:
      cyl('Old dark button eye',(x,-.121,.427),r,.015,SOOT,(0,1,0),20)
      for dx in (-.005,.005):ball('Thread holes',(x+dx,-.131,.427),(.003,.003,.003),DIAL)
    ball('Faded cloth nose',(-.048,-.15,.38),(.026,.013,.019),SOOT)
    path('Muzzle sewn centre seam',[(-.048,-.149,.365),(-.047,-.15,.342)],.003,SOOT)
    for x in (-.112,.095):
      arm=ball('Slack stuffed arm',(x,-.008,.20),(.064,.064,.125),GREEN)
      arm.rotation_euler[1]=-x*3
    for x in (-.083,.09):
      foot=ball('Flattened plush foot',(x,-.047,.048),(.074,.10,.043),PLUSH)
      foot.rotation_euler[2]=x*1.1
    o=ball('Long collapsed ear',(-.123,.0,.602),(.052,.039,.159),PLUSH);o.rotation_euler[1]=-.32
    inner=ball('Faded inner ear',(-.159,-.031,.61),(.030,.012,.124),GREEN);inner.rotation_euler[1]=-.32
    o=ball('Other torn ear folded sideways',(.083,.012,.50),(.105,.038,.045),PLUSH);o.rotation_euler[1]=-.28
    # Repaired belly split has enough contrasting seam to read from overhead.
    path('Dark split between belly panels',[(-.032,-.112,.11),(-.021,-.120,.20),(-.040,-.111,.29)],.005,SOOT,res=1)
    for j,z in enumerate([.118,.143,.169,.196,.222,.249,.277]):
      x=-.027+.009*sin(j*.8);path('Crossed dirty repair stitch',[(x-.016,-.113,z-.007),(x+.014,-.122,z+.007)],.0028,DIAL,res=0)
    # Torn ear tip and an off-centre little fabric patch, not extra room clutter.
    path('Visible ear repair seam',[(-.173,-.039,.689),(-.157,-.043,.673),(-.139,-.04,.666)],.004,SOOT,res=1)
def toy_chest():
    # Separate plank-built wooden casing with actual open volume and raised lid.
    for x in (-.59,.59):
      box('End grain side wall',(x,0,.275),(.085,.65,.49),ASH,.017,tilt=(0,x*.02,0))
    box('Rear board',(0,.305,.274),(1.19,.075,.49),ASH,.015)
    box('Front panel',(0,-.305,.257),(1.19,.067,.46),ASH,.017)
    box('Deep interior floor',(0,0,.080),(1.11,.57,.062),ENDGRAIN,.012)
    for x in (-.565,.565):
      for y in (-.29,.29):
        box('Structural reinforced corner',(x,y,.274),(.11,.09,.52),ENDGRAIN,.012)
        box('Worn low foot',(x,y,.035),(.13,.13,.07),ENDGRAIN,.012)
    for z in (.12,.44):box('Front edge rail',(0,-.344,z),(1.12,.032,.075),ENDGRAIN,.009)
    box('Inset front panel',(0,-.345,.28),(1.02,.022,.23),ASH,.009)
    for x in (-.38,.38):cyl('Riveted bracket',(x,-.363,.44),.019,.012,AGEDMETAL,(0,1,0),12)
    start=len(parts)
    box('Thick warped lid board',(0,.245,.585),(1.30,.65,.080),ASH,.026)
    for y in (.02,.47):box('Lid underside brace',(0,y,.532),(1.19,.085,.044),ENDGRAIN,.01)
    for x in (-.49,.49):box('Lid metal strap',(x,.245,.631),(.07,.55,.013),AGEDMETAL,.004)
    # Opening around the original rear hinge, oblique enough for visible cavity.
    rot=mathutils.Matrix.Translation((0,.30,.51))@mathutils.Matrix.Rotation(-.60,4,'X')@mathutils.Matrix.Translation((0,-.30,-.51))
    transform_parts(start,rot)
    for x in (-.42,.42):cyl('Exposed chest hinge',(x,.322,.52),.027,.15,AGEDMETAL,(1,0,0))
    box('Aged hasp latch plate',(0,-.358,.39),(.09,.023,.104),AGEDMETAL,.008)
    cyl('Lock hole',(0,-.373,.395),.019,.009,SOOT,(0,1,0),16)
def nightstand():
    # Small straining bedside cabinet, open shelf and actual dropped drawer.
    for x in (-.306,.306):
      box('Splayed side panel',(x,0,.374),(.083,.48,.56),ASH,.017,tilt=(0,x*.08,0))
      for y in (-.18,.18):turned('Small sturdy turned foot',x,y,.125,.043,(x*.08,-y*.07),ENDGRAIN)
    box('Cabinet back',(0,.222,.375),(.55,.05,.56),ENDGRAIN,.012)
    box('Top slab with rounded lip',(0,0,.687),(.72,.55,.069),ASH,.024)
    box('Lower wide base',(0,0,.132),(.67,.51,.069),ENDGRAIN,.016)
    box('Open shelf',(0,0,.409),(.55,.43,.045),ASH,.01)
    for x in (-.29,.29):box('Vertical front bead',(x,-.249,.403),(.055,.042,.50),ENDGRAIN,.009)
    start=len(parts)
    # Open, empty displaced drawer: floor plus four panels, not a solid block.
    box('Drawer bottom',(.065,-.25,.181),(.53,.43,.035),ENDGRAIN,.01)
    for x in (-.18,.31):box('Drawer side',(x,-.25,.232),(.045,.43,.137),ASH,.01)
    box('Rear drawer wall',(.065,-.057,.23),(.49,.04,.13),ASH,.009)
    box('Faded enamel drawer front',(.065,-.474,.237),(.58,.065,.157),GREEN,.017)
    grip('Twisted brass drawer pull',.065,-.525,.235,.17)
    transform_parts(start,mathutils.Matrix.Translation((.065,-.25,.18))@mathutils.Matrix.Rotation(-.14,4,'Z')@mathutils.Matrix.Rotation(.08,4,'X')@mathutils.Matrix.Translation((-.065,.25,-.18)))
    for x in (-.27,.27):box('Exposed wood drawer runner',(x,-.01,.196),(.029,.45,.027),ENDGRAIN,.005)
def curtain():
    # Continuous sewn fabric with weight, asymmetrical buckling, hem and fold thickness.
    nx,ny=65,50;v=[];faces=[]
    def co(u,t):
      x=-.015+1.23*u+.022*sin(t*4.5+u*5)*(1-t)
      top=1.69-.018*sin(u*pi);hem=.030+.11*sin(u*pi*1.6)**2+.035*sin(u*15)
      z=hem+(top-hem)*t
      y=.038+(.034+.045*(1-t))*sin(u*8.6*pi*2+.45*sin(t*3+u*4))+.046*sin(t*5+u*4)
      return x,y,z
    for j in range(ny):
      for i in range(nx):v.append(co(i/(nx-1),j/(ny-1)))
    N=len(v);v+= [(x,y+.012,z) for x,y,z in v[:N]]
    for j in range(ny-1):
      for i in range(nx-1):
        a=j*nx+i;faces.append((a,a+1,a+1+nx,a+nx))
    cnt=len(faces);faces += [tuple(a+N for a in reversed(f)) for f in faces[:cnt]]
    rim=[*range(nx),*(j*nx+nx-1 for j in range(1,ny)),*((ny-1)*nx+i for i in range(nx-2,-1,-1)),*(j*nx for j in range(ny-2,0,-1))]
    for j,a in enumerate(rim):
      b=rim[(j+1)%len(rim)];faces.append((a,a+N,b+N,b))
    me=bpy.data.meshes.new('Draped curtain continuous cloth');me.from_pydata(v,[],faces);me.update()
    ob=bpy.data.objects.new('Threadbare continuous draped fabric',me);bpy.context.collection.objects.link(ob)
    for f in me.polygons:f.use_smooth=f.index<2*cnt
    finish(ob,ob.name,GREEN)
    # UV follows textile, instead of projection stretching over pleats.
    uv=me.uv_layers.new(name='Warp and weft continuous');uv.active_render=True;ob['rug_uv_custom']=True
    for li in me.loops:
      idx=li.vertex_index%N;u=(idx%nx)/(nx-1);t=(idx//nx)/(ny-1)
      uv.data[li.index].uv=((2+.035+.93*u)/4,(0+.035+.93*t)/2)
    for t in (.025,.045,.965):path('Double stitched curtain hem',[co(i/64,t) for i in range(65)],.004,SOOT,res=1)
    cyl('Old tubular curtain rod',(.60,.071,1.755),.035,1.38,AGEDMETAL,(1,0,0),32)
    for x in (-.10,1.30):ball('Rounded curtain finial',(x,.071,1.755),(.054,.046,.046),AGEDMETAL)
    for i in range(8):
      u=.038+i*.131;x,y,z=co(u,.987)
      pts=[(x,.071+.050*cos(a*2*pi/24),1.745+.063*sin(a*2*pi/24)) for a in range(24)]
      path('Old metal curtain ring',pts,.009,AGEDMETAL,True,1)
      path('Sewn hanging loop',[(x,y,z-.02),(x,.055,1.698)],.013,GREEN,res=1)
FRAGMENT_BUILDERS={'Clock with no numbers':clock_without_numbers,'Wall mirror splinter':mirror_splinter,
                   'Soft toy loop':toy_loop,'Small toy chest lid':toy_chest,
                   'Hollow nightstand':nightstand,'Buckled curtain':curtain}

# Fifth pass: recognizable small domestic fixtures and toys, reusing the original
# household atlas to avoid another texture allocation in every room.
def drain_plate():
    # Open slots between ribs, with a cast-iron flange and countersunk screws.
    for y in (-.275,.275):
      box('Bevelled perimeter flange',(0,y,.024),(.63,.08,.048),STEEL,.012)
    for x in (-.275,.275):
      box('Bevelled side flange',(x,0,.024),(.08,.47,.048),STEEL,.012)
    for i in range(6):
      x=-.22+i*.088
      box('Cast rib above open drain',(x,0,.033),(.052,.47,.032),STEEL,.009)
      box('Worn rib crown',(x,0,.05),(.027,.42,.009),BRASS,.002)
    for x in (-.272,.272):
      for y in (-.27,.27):
        cyl('Flush screw',(x,y,.05),.015,.009,DARK,verts=12)
        box('Screw slot',(x,y,.055),(.018,.004,.002),STEEL,.0005,angle=.5)
def hall_meter():
    for x in (-.25,.25):
      box('Heavy oak case upright',(x,0,.63),(.092,.23,1.26),WOOD,.019,tilt=(0,x*.045,0))
    for z in (.055,.635,1.22):
      box('Moulded cabinet boundary',(0,0,z),(.59,.25,.07),LIGHT,.015)
    box('Deep recessed back plate',(0,.086,.63),(.47,.043,1.15),DARK,.012)
    box('Aged instrument face',(0,-.045,.64),(.398,.045,1.04),WOOD,.012)
    for i,z in enumerate((.34,.66,.98)):
      cyl('Cast gauge collar',(0,-.092,z),.132,.05,BRASS,(0,1,0),32)
      cyl('Black inset gauge gasket',(0,-.122,z),.112,.018,DARK,(0,1,0),32)
      cyl('Faded dial face',(0,-.137,z),.097,.013,IVORY,(0,1,0),36)
      for j in range(9):
        a=(-.85+j*.2125)*pi
        box('Scale tick',(.079*sin(a),-.147,z+.079*cos(a)),(.005,.004,.013),DARK,.001,tilt=(0,a,0))
      a=(-.7+i*.49)*pi
      path('Bent stopped pointer',[(0,-.151,z),(.066*sin(a),-.151,z+.066*cos(a))],.005,WINE)
      ball('Pointer spindle',(0,-.156,z),(.011,.005,.011),BRASS)
    for x in (-.17,.17):
      for z in (.145,1.135):cyl('Plate rivet',(x,-.078,z),.012,.013,BRASS,(0,1,0),12)
def looped_pipe():
    # Continuous offset iron bends instead of disconnected wooden-looking bars.
    pts=[]
    for i in range(73):
      t=i/72;x=1.27*t;z=.46+.043*cos(4*pi*t);pts.append((x,0,z))
    path('Continuous old water pipe',pts,.043,STEEL,res=2)
    for t in (0,.25,.5,.75,1):
      x=1.27*t;z=.46+.043*cos(4*pi*t)
      cyl('Cast union',(x,0,z),.057,.042,DARK,(1,0,0),16)
      cyl('Worn union shoulder',(x,0,z),.059,.013,STEEL,(1,0,0),16)
    x=.58;z=.50
    ball('Bronze stopcock casting',(x,-.025,z),(.068,.063,.071),BRASS)
    cyl('Exposed stopcock shaft',(x,-.096,z+.015),.024,.13,STEEL,(0,1,0),16)
    ring('Oval valve wheel',(x,-.155,z+.015),.086,.072,.013,BRASS,axis='y')
    for a in range(3):
      k=a*2*pi/3
      path('Cast wheel spoke',[(x,-.155,z+.015),(x+.074*cos(k),-.155,z+.015+.06*sin(k))],.010,BRASS)
    for t in (.15,.85):
      x=1.27*t;z=.46+.043*cos(4*pi*t)
      box('Wall strap',(x,.044,z),(.053,.038,.12),DARK,.006)
def headboard():
    # Warped antique iron bed head with continuous arch and unmistakable spindles.
    x0=-.48;x1=.48
    for x,h in ((x0,1.56),(x1,1.37)):
      path('Bent enamel bedpost',[(x,0,0),(x+.018,.01,.46),(x-.014,.015,1.05),(x+.016,0,h-.065)],.047,STEEL,res=2)
      ball('Old ceramic finial',(x+.016,0,h-.018),(.057,.054,.072),IVORY)
      for z in (.13,h-.24):cyl('Ornamental cast collar',(x,.008,z),.061,.050,BRASS,verts=20)
    arc=lambda t:1.04+.32*sin(pi*t)-.10*t
    path('Warped continuous arched upper rail',[(x0+(x1-x0)*t/48,0,arc(t/48)) for t in range(49)],.037,STEEL,res=2)
    path('Low cross rail',[(x0,0,.34),(0,.018,.30),(x1,0,.33)],.031,STEEL,res=2)
    for i in range(4):
      t=(i+1)/5;x=x0+t*(x1-x0);h=arc(t)
      path('Curved narrow iron spindle',[(x,0,.33),(x+.036*(-1)**i,.016,.65),(x-.017,.003,1.0),(x,0,h)],.021,STEEL,res=2)
      ball('Ornamental spindle bead',(x+.025*(-1)**i,.014,.70),(.028,.026,.046),BRASS)
    ring('Central antique iron scroll',(0,-.02,1.14),.09,.088,.015,BRASS,axis='y')
def railway():
    for i in range(6):
      x=-.60+i*.24;z=.04+i*.041
      box('Individually warped stained timber sleeper',(x,0,z),(.18,.50,.066),WOOD,.011,angle=.025*(-1)**i)
      if i>=2:
        box('Toy trestle riser',(x,0,z*.43),(.105,.31,z*.63),LIGHT,.008)
    for y in (-.14,.14):
      # A pair of uninterrupted raised metal rails, following the original ramp.
      coords=[(-.70,y,.079),(-.38,y,.134),(-.05,y,.196),(.30,y,.255),(.71,y,.325)]
      path('Rail base foot',coords,.027,DARK,res=1)
      path('Rounded polished running surface',[(x,y,z+.016) for x,y,z in coords],.020,STEEL,res=1)
      for i in range(6):
        x=-.60+i*.24;z=.04+i*.041
        for off in (-.035,.035):
          cyl('Small old nail head',(x,y+off,z+.047),.011,.010,BRASS,verts=12)
def school_notebooks():
    for i in range(6):
      w=.49-.013*i;h=.35;z=.023+i*.05
      x=.01*sin(i*2);y=.017*cos(i*1.6);a=.09*sin(i*1.4)
      start=len(parts);cover=(WINE,CLOTH,WOOD,WINE,CLOTH,LIGHT)[i]
      box('Thin worn card back cover',(0,0,z-.018),(w,h,.009),cover,.004)
      box('Dense cream page block',(.006,0,z),(w-.022,h-.018,.033),IVORY,.003)
      for j in range(4):
        box('Ruled page edges',(.006,-h*.5+.009,z-.012+j*.008),(w-.026,.003,.0015),LIGHT,.0004)
      box('Creased soft card front cover',(0,0,z+.019),(w,h,.008),cover,.004)
      box('Folded notebook spine',(-w*.5+.012,0,z),(.021,h,.047),cover,.006)
      for k in (-.105,.105):path('Small sewn spine binding',[(-w*.5+.001,k,z-.016),(-w*.5-.004,k+.008,z),(-w*.5+.001,k,z+.018)],.002,DARK)
      if i==5:
        box('Faded blank schoolbook label',(.07,-.04,z+.025),(.17,.088,.003),IVORY,.001)
        for k in range(3):box('Unwritten label rule',(.07,-.064+k*.022,z+.027),(.13,.003,.001),LIGHT,.0003)
      bpy.context.view_layer.update()
      m=mathutils.Matrix.Translation((x,y,0))@mathutils.Matrix.Rotation(a,4,'Z')
      for o in parts[start:]:o.matrix_world=m@o.matrix_world
def windup_snail():
    # Worn wooden pull-along silhouette with a raised spiral, wheels and tin key.
    ball('Painted wooden snail body',(0,0,.095),(.285,.11,.105),WINE)
    ball('Raised curved wooden head',(.22,0,.19),(.112,.101,.142),WINE)
    ball('Large rounded snail shell',(-.075,0,.25),(.19,.132,.193),LIGHT)
    for y in (-.11,.11):
      side=1 if y>0 else -1
      pts=[]
      for i in range(100):
        a=i/99*2.7*pi;r=.151*(1-i/110)
        x=-.075+r*cos(a);z=.25+r*sin(a)
        dy=.132*math.sqrt(max(.08,1-((x+.075)/.19)**2-((z-.25)/.193)**2))
        pts.append((x,side*(dy+.008),z))
      path('Raised carved shell spiral',pts,.010,WOOD,res=1)
    for y in (-.057,.057):
      path('Bent feeler',[(.24,y,.24),(.25,y,.34),(.29,y,.38)],.012,BRASS,res=1)
      ball('Off-centre eye',(.29,y,.38),(.023,.021,.022),IVORY)
      ball('Painted eye dot',(.31,y-.005,.383),(.009,.010,.009),DARK)
    for x in (-.15,.17):
      for y in (-.10,.10):
        cyl('Old tin toy wheel',(x,y,.055),.049,.030,STEEL,(0,1,0),20)
        cyl('Dark axle cap',(x,y*1.20,.055),.014,.008,BRASS,(0,1,0),12)
    cyl('Clockwork key shaft',(-.075,.143,.25),.014,.068,STEEL,(0,1,0),16)
    for x in (-.119,-.031):
      ring('Twist key loop',(x,.185,.25),.044,.026,.009,BRASS,axis='y')
SMALL_BUILDERS={'Drain plate':drain_plate,'Hall sequence meter':hall_meter,
 'Looped water pipe':looped_pipe,'Misshapen headboard':headboard,
 'Railway ramp segments':railway,'Stack of school notebooks':school_notebooks,
 'Toy wind-up snail':windup_snail}

BUILDERS={'Wonky armoire':armoire,'Collapsed sideboard':sideboard,'Narrow sprung cot':cot,
          'Tall pendulum cabinet':pendulum,'Inverted table':table,'Inverted armchair':armchair}
if BATCH=='bath':BUILDERS=BATH_BUILDERS
if BATCH=='story':BUILDERS=STORY_BUILDERS
if BATCH=='fragments':BUILDERS=FRAGMENT_BUILDERS
if BATCH=='small':BUILDERS=SMALL_BUILDERS
mesh_by_guid={};legacy_profile={}
for f in K.glob('Inexact profile *.asset'):
    t=f.read_text();g=re.search(r'^guid: (\w+)',f.with_suffix('.asset.meta').read_text(),re.M)[1]
    buf=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1])
    v=[struct.unpack_from('<8f',buf,i) for i in range(0,len(buf),32)]
    ib=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',t)[1]);idx=struct.unpack('<'+'H'*(len(ib)//2),ib)
    mesh_by_guid[g]=(v,idx);legacy_profile[int(f.stem.split()[-1])]=g
def docs(t):
    return [(int(a),b) for a,b in re.findall(r'--- !u!\d+ &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)',t,re.S)]
def vfield(block,key):
    s=re.search(re.escape(key)+r': \{([^}]+)\}',block)[1]
    return {k:float(v) for k,v in re.findall(r'(\w+): ([^,]+)',s)}
def idfield(block,key):
    return int(re.search(re.escape(key)+r': \{fileID: (-?\d+)',block)[1])
def named_part(name,label):
    d=dict(docs((K/(name+'.prefab')).read_text()))
    gs={i:b for i,b in d.items() if b.startswith('GameObject:')}
    tr={idfield(b,'m_GameObject'):b for b in d.values() if b.startswith('Transform:')}
    out=[]
    swap=mathutils.Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
    for g,b in gs.items():
      if 'm_Name: '+label+'\n' not in b:continue
      t=tr[g];p=vfield(t,'m_LocalPosition');s=vfield(t,'m_LocalScale');r=vfield(t,'m_LocalRotation')
      q=Quaternion((r['w'],r['x'],r['y'],r['z']))
      m=q.to_matrix().to_4x4();m.translation=Vector((p['x'],p['y'],p['z']))
      out.append((swap@m@swap,s['x'],s['z'],s['y']))
    return out
def parse_old(name):
    d=dict(docs((K/(name+'.prefab')).read_text()))
    gs={i:b for i,b in d.items() if b.startswith('GameObject:')}
    tr={idfield(b,'m_GameObject'):(i,b) for i,b in d.items() if b.startswith('Transform:')}
    formid=next(i for i,b in gs.items() if 'm_Name: Authored mesh arrangement\n' in b)
    form=tr[formid][1]
    allv=[];objs=[]
    mats={idfield(b,'m_GameObject'):re.search(r'm_Materials:\n  - \{fileID: 2100000, guid: (\w+)',b)[1] for b in d.values() if b.startswith('MeshRenderer:')}
    for b in d.values():
      if not b.startswith('MeshFilter:'):continue
      g=idfield(b,'m_GameObject')
      if g==formid:continue
      t=tr[g][1]
      guid=re.search(r'm_Mesh: \{fileID: 4300000, guid: (\w+)',b)[1]
      partname=re.search(r'm_Name: ([^\n]+)',gs[g])[1]
      if guid not in mesh_by_guid:
        if partname not in RETAINED.get(name,set()):continue
        # Source profile from the original shader/part role (not the refined
        # thin paper, which must not influence the historical fitting bounds).
        paper_guid=re.search(r'guid: (\w+)',(K.parent/'Materials/Dead photograph paper.mat.meta').read_text())[1]
        profile=1 if partname=='Print missing its centre' else 2 if partname!='Folded drawing' or mats[g]==paper_guid else 0
        guid=legacy_profile[profile]
      p=vfield(t,'m_LocalPosition');s=vfield(t,'m_LocalScale');r=vfield(t,'m_LocalRotation')
      q=Quaternion((r['w'],r['x'],r['y'],r['z']))
      verts,ix=mesh_by_guid[guid]
      v=[]
      for vx,vy,vz,*_ in verts:
        a=q@Vector((vx*s['x'],vy*s['y'],vz*s['z']))+Vector((p['x'],p['y'],p['z']))
        v.append(Vector((a.x,a.z,a.y)))
      allv+=v
      matrix=q.to_matrix().to_4x4()@mathutils.Matrix.Diagonal((s['x'],s['y'],s['z'],1));matrix.translation=Vector((p['x'],p['y'],p['z']))
      swap=mathutils.Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
      objs.append((v,ix,mats[g],partname,[(vv[6],vv[7]) for vv in verts],swap@matrix@swap))
    lo=Vector(tuple(min(v[i] for v in allv) for i in range(3)))
    hi=Vector(tuple(max(v[i] for v in allv) for i in range(3)))
    r=vfield(form,'m_LocalRotation');p=vfield(form,'m_LocalPosition')
    # Convert the existing authored inversion to Blender; exactly half-turn around depth.
    rotation=mathutils.Matrix.Identity(4)
    if abs(r['z'])>.95:rotation=mathutils.Matrix.Rotation(pi,4,'Y')
    rotation.translation=Vector((p['x'],p['z'],p['y']))
    return lo,hi,objs,rotation
def assign_uv(o):
    m=o.data
    if o.get('rug_uv_custom'):return
    while m.uv_layers: m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='Household atlas UV');uv.active_render=True
    # Planar mapping on each connected face, scaled with part size; vertically
    # oriented grain applied to sides. Padding avoids neighboring tile mips.
    tile=o['tile']%8;xs=tile%4;ys=tile//4
    v=[vv.co for vv in m.vertices]
    lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
    def ramp(x,i):return (x-lo[i])/max(1e-6,hi[i]-lo[i])
    for f in m.polygons:
      k=max(range(3),key=lambda j:abs(f.normal[j]));a,b=((1,2),(0,2),(1,0))[k]
      if o.get('rug_uv'):a,b=0,1
      # top surfaces use long directional grain; side surfaces run along z.
      for li in f.loop_indices:
        p=v[m.loops[li].vertex_index]
        u=ramp(p[a],a);v0=ramp(p[b],b)
        uv.data[li].uv=((xs+.035+.93*u)/4,(ys+.035+.93*v0)/2)
def unity_vec(v):return (v.x,v.z,v.y)
def serialize(n,objects,lo,hi):
    # Exact original envelope in Blender space, then recalculate evaluated normals.
    bpy.context.view_layer.update()
    p=[o.matrix_world@v.co for o in objects for v in o.data.vertices]
    a=Vector(tuple(min(v[i] for v in p) for i in range(3)));b=Vector(tuple(max(v[i] for v in p) for i in range(3)))
    scale=Vector(tuple((hi[i]-lo[i])/(b[i]-a[i]) for i in range(3)))
    # Uniform-ish affine fit is performed before triangulation on each original piece.
    fit=mathutils.Matrix.Diagonal((*scale,1));fit.translation=lo-Vector(tuple(a[i]*scale[i] for i in range(3)))
    for o in objects:
      assign_uv(o);o.data.transform(fit@o.matrix_world);o.matrix_world=mathutils.Matrix.Identity(4)
      o.data.update()
    moving={'Tall pendulum cabinet':('Pendulum',('Pendulum arm','Pendulum bob')),
            'Rounded CRT with mute dial':('Mute dial',('MUTE dial',))}
    animated=[]
    if n in moving:
      target,prefixes=moving[n]
      animated=[o for o in objects if o.name.startswith(prefixes)]
      assert animated
    transparent=[o for o in objects if o['tile']==8]
    opaque=[o for o in objects if o not in animated and o not in transparent]
    base=native_mesh(n,opaque,mathutils.Matrix.Identity(4))
    aux=[]
    if animated:
      projection=child_matrix(n,target).inverted()
      aux.append(native_mesh(n+' - moving '+target,animated,projection))
    if transparent:
      aux.append(native_mesh(n+' - glass',transparent,mathutils.Matrix.Identity(4)))
    pp=[o.matrix_world@v.co for o in objects for v in o.data.vertices]
    mn=Vector(tuple(min(v[i] for v in pp) for i in range(3)))
    mx=Vector(tuple(max(v[i] for v in pp) for i in range(3)))
    error=max(max(abs(mn[i]-lo[i]) for i in range(3)),max(abs(mx[i]-hi[i]) for i in range(3)))
    assert error<3e-6,(n,error)
    return dict(name=n,vertices=base['vertices']+sum(x['vertices'] for x in aux),
                triangles=base['triangles']+sum(x['triangles'] for x in aux),error=error,
                min=unity_vec(mn),max=unity_vec(mx),auxiliary=aux)
def child_matrix(n,target):
    d=dict(docs((K/(n+'.prefab')).read_text()))
    gs={i:b for i,b in d.items() if b.startswith('GameObject:')}
    tr={idfield(b,'m_GameObject'):b for b in d.values() if b.startswith('Transform:')}
    g=next(i for i,b in gs.items() if 'm_Name: '+target+'\n' in b)
    b=tr[g];p=vfield(b,'m_LocalPosition');s=vfield(b,'m_LocalScale');r=vfield(b,'m_LocalRotation')
    q=Quaternion((r['w'],r['x'],r['y'],r['z']));m=q.to_matrix().to_4x4()
    m=m@mathutils.Matrix.Diagonal((s['x'],s['y'],s['z'],1));m.translation=Vector((p['x'],p['y'],p['z']))
    swap=mathutils.Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
    return swap@m@swap
def native_mesh(n,objects,projection,folder=D):
    verts=[];idx=[];seen={}
    normal_matrix=projection.to_3x3().inverted().transposed()
    projected=(projection!=mathutils.Matrix.Identity(4))
    for o in objects:
      m=o.data;m.calc_loop_triangles();norm=m.corner_normals
      uv=m.uv_layers.active.data
      for t in m.loop_triangles:
        # coordinate swap reflects handedness: reverse triangles for Unity.
        for li in (t.loops[0],t.loops[2],t.loops[1]):
          v=m.vertices[m.loops[li].vertex_index].co;nrm=norm[li].vector
          if projected:v=projection@v;nrm=(normal_matrix@nrm).normalized()
          row=(*unity_vec(v),*unity_vec(nrm),*uv[li].uv)
          key=struct.pack('<8f',*row)
          if key not in seen:seen[key]=len(verts);verts.append(key)
          idx.append(seen[key])
    assert len(verts)<65536
    vb=b''.join(verts);ib=struct.pack('<'+'H'*len(idx),*idx)
    points=[struct.unpack('<8f',v)[:3] for v in verts]
    mn=[min(v[i] for v in points) for i in range(3)];mx=[max(v[i] for v in points) for i in range(3)]
    center=[(mn[i]+mx[i])/2 for i in range(3)];extent=[(mx[i]-mn[i])/2 for i in range(3)]
    def vec(x):return '{x: %.9g, y: %.9g, z: %.9g}'%tuple(x)
    templ=(K/'Inexact profile 0.asset').read_text()
    templ=re.sub(r'm_Name: .*','m_Name: '+n+' sculpted',templ,count=1)
    templ=re.sub(r'indexCount: \d+','indexCount: '+str(len(idx)),templ,count=1)
    templ=re.sub(r'vertexCount: \d+','vertexCount: '+str(len(verts)),templ,count=1)
    templ=re.sub(r'm_Center: \{[^}]+\}','m_Center: '+vec(center),templ)
    templ=re.sub(r'm_Extent: \{[^}]+\}','m_Extent: '+vec(extent),templ)
    templ=re.sub(r'm_IndexBuffer: [0-9a-f]+','m_IndexBuffer: '+ib.hex(),templ)
    templ=re.sub(r'm_VertexCount: \d+','m_VertexCount: '+str(len(verts)),templ)
    templ=re.sub(r'm_DataSize: \d+','m_DataSize: '+str(len(vb)),templ)
    templ=re.sub(r'_typelessdata: [0-9a-f]+','_typelessdata: '+vb.hex(),templ)
    templ=re.sub(r'm_IndexCount: 0','m_IndexCount: '+str(len(idx)),templ)
    path=folder/(n+'.asset');path.write_text(tidy(templ));asset_meta(path)
    return dict(name=n,vertices=len(verts),triangles=len(idx)//3,min=mn,max=mx)
def old_meshes(objs,name,only=None,refine=True):
    oldm={};oldnames={}
    for f in (K.parent/'Materials').glob('*.mat'):
      guid=re.search(r'guid: (\w+)',f.with_suffix('.mat.meta').read_text())[1]
      t=f.read_text();col=re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)',t)
      if col:oldm[guid]=make_mat(f.stem,tuple(float(x) for x in col.groups()));oldnames[guid]=f.stem
    overrides={}
    if name in RETAINED:
      for key,file,color in [('family',P/'Assets/_Game/Art/Textures/Family Photograph A.png',(.9608,.8667,.6235,1)),
          ('drawing',K.parent/'RoomSurfaces/School paper and chalk.png',(1,1,1,1))]:
        if not file.exists():continue
        material=make_mat('Existing room texture '+key,color)
        node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(file));node.image.pack()
        mix=material.node_tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=color
        material.node_tree.links.new(node.outputs['Color'],mix.inputs[1]);material.node_tree.links.new(mix.outputs['Color'],material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
        overrides[key]=material
    if BATCH=='fragments':
      # Reproduce existing room-specific washed ash / faded textile appearance
      # in BEFORE views. Room override references remain untouched in Unity.
      for stem in ('Washed ash veneer','Threadbare green fabric','Chipped enamel'):
        f=K.parent/'RoomSurfaces'/(stem+'.mat')
        t=f.read_text();col=re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)',t)
        color=tuple(float(x) for x in col.groups()) if col else (1,1,1,1)
        material=make_mat('Existing room '+stem,color)
        node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(P/'Assets/_Game/Art/Environment/Apartment/Washed ash veneer.png' if stem=='Washed ash veneer' else f.with_suffix('.png')));node.image.pack()
        mix=material.node_tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=color
        material.node_tree.links.new(node.outputs['Color'],mix.inputs[1]);material.node_tree.links.new(mix.outputs['Color'],material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
        overrides[stem]=material
    ret=[]
    ordered={label:sorted([i for i,o in enumerate(objs) if o[3]==label],key=lambda i:objs[i][5].translation.x)
             for label in RETAINED.get(name,set())}
    for i,(v,ix,guid,label,coords,matrix) in enumerate(objs):
      if only is not None and label not in only:continue
      if only and refine and label in PAPER_VARIANTS:
        vs=PAPER_VARIANTS[label];var=vs[ordered[label].index(i)%len(vs)]
        mm=paper_templates[var].data.copy()
        o=bpy.data.objects.new('Refined original '+label+' '+str(i),mm);bpy.context.collection.objects.link(o);o.matrix_world=matrix
      else:
        mm=bpy.data.meshes.new('Old '+label);mm.from_pydata(v,[],[(ix[j],ix[j+2],ix[j+1]) for j in range(0,len(ix),3)]);mm.update()
        uv=mm.uv_layers.new(name='Preserved original UV')
        for li in mm.loops:uv.data[li.index].uv=coords[li.vertex_index]
        o=bpy.data.objects.new(('Preserved ' if only else 'Old ')+label+' '+str(i),mm);bpy.context.collection.objects.link(o)
      material=oldm[guid]
      if label=='Print missing its centre' and 'family' in overrides:material=overrides['family']
      if label=='Folded drawing' and oldnames[guid]=='Dead photograph paper' and 'drawing' in overrides:material=overrides['drawing']
      if BATCH=='fragments':
        if (name=='Clock with no numbers' and label=='Clock housing') or (name=='Soft toy loop' and label=='Split seam') or (name in ('Small toy chest lid','Hollow nightstand') and label in ('Aged back panel','Recessed warped shelf','Warped upright')):
          material=overrides['Washed ash veneer']
        if (name=='Soft toy loop' and label=='Toy body') or (name=='Buckled curtain' and label.startswith('Fold')):
          material=overrides['Threadbare green fabric']
        if name=='Hollow nightstand' and label=='Fallen lower drawer':
          material=overrides['Chipped enamel']
      mm.materials.append(material);ret.append(o)
    return ret
def coll(name,objects):
    c=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(c)
    for o in objects:
      for oc in list(o.users_collection):oc.objects.unlink(o)
      c.objects.link(o)
    return c
def make_paper_mesh(variant):
    """Thin torn card/print at the old part's exact local coordinate system.
    Front UV uses the original image exactly once; side/back sample its margin.
    The Unity Renderer/material and transform IDs stay unchanged.
    """
    nx=13;ny=17;verts=[];faces=[]
    phase=sum(ord(c) for c in variant)*.125
    for j in range(ny):
      v=j/(ny-1)
      for i in range(nx):
        u=i/(nx-1);x=(u-.5)*.86;z=.055+v*.93
        # Slightly torn silhouette with a missing corner and worn edges.
        corner=max(0,(u-.78)/.22)*max(0,(v-.80)/.20)
        left=max(0,(.19-u)/.19)*max(0,(.18-v)/.18)
        size=.12 if variant.startswith('Blank') else .065 if variant.startswith('Note') else .037
        x-=size*corner;x+=size*.43*left
        z-=size*corner*.85;z+=size*.25*left
        x+=.008*sin(v*25+phase)*(abs(u-.5)*2)**9
        z+=.008*sin(u*23+phase)*(abs(v-.5)*2)**9
        # Physical thickness and curved paper corners, all within original depth.
        # The reverse curl is more pronounced for missing prints and note cards.
        crease=.09*abs(u-.53)*(.6+.4*sin(v*pi))
        bump=.10*sin(u*pi)*sin(v*pi)
        curled=(.12+.05*sin(phase))*max(0,(u-.72)/.28)**2*max(0,(v-.68)/.32)**2
        y=-.475+bump+crease+curled+.035*sin(u*9+v*5+phase)
        if variant=='Photo':y=-.482+bump*.35+crease*.30+curled*.40+.012*sin(u*8+v*5+phase)
        if variant=='Mount':y=-.47+bump*.12+crease*.15+curled*.36
        y=max(-.35,min(.15,y))
        verts.append((x,y,z))
    for j in range(ny-1):
      for i in range(nx-1):
        a=j*nx+i;faces.append((a,a+1,a+1+nx,a+nx))
    N=len(verts);front=len(faces)
    verts+= [(x,y+.035,z) for x,y,z in verts[:N]]
    faces += [tuple(a+N for a in reversed(f)) for f in faces[:front]]
    rim=[*range(nx),*(j*nx+nx-1 for j in range(1,ny)),*((ny-1)*nx+i for i in range(nx-2,-1,-1)),*(j*nx for j in range(ny-2,0,-1))]
    for j,a in enumerate(rim):
      b=rim[(j+1)%len(rim)];faces.append((a,a+N,b+N,b))
    mesh=bpy.data.meshes.new('Original art print '+variant);mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new('Original art print '+variant,mesh);bpy.context.collection.objects.link(o)
    for f in mesh.polygons:f.use_smooth=f.index<2*front
    uv=mesh.uv_layers.new(name='Original image front once');uv.active_render=True
    for poly in mesh.polygons:
      for li in poly.loop_indices:
        idx=mesh.loops[li].vertex_index%N
        u=(idx%nx)/(nx-1);v=(idx//nx)/(ny-1)
        uv.data[li].uv=(u,v) if poly.index<front else (.005,.005)
    return o
def prepare_story_papers():
    template={}
    folder=D/'StoryPaper';folder.mkdir(exist_ok=True)
    for variant in sorted({v for values in PAPER_VARIANTS.values() for v in values}):
      o=make_paper_mesh(variant);template[variant]=o
      native_mesh('StoryPaper_'+variant,[o],mathutils.Matrix.Identity(4),folder=folder)
    return template
def prior_native(name,commit):
    """Render the actually rejected native mesh from its commit, not a reconstruction."""
    import subprocess
    rel=str((D/(name+'.asset')).relative_to(P))
    t=subprocess.check_output(['git','show',commit+':'+rel],cwd=P,text=True)
    buf=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1])
    v=[struct.unpack_from('<8f',buf,i) for i in range(0,len(buf),32)]
    ib=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',t)[1]);idx=struct.unpack('<'+'H'*(len(ib)//2),ib)
    mm=bpy.data.meshes.new('Rejected native mesh');mm.from_pydata([(a,c,b) for a,b,c,*_ in v],[],
        [(idx[j],idx[j+2],idx[j+1]) for j in range(0,len(idx),3)]);mm.update()
    uv=mm.uv_layers.new(name='Previous actual atlas UV')
    for li in mm.loops:uv.data[li.index].uv=v[li.vertex_index][6:8]
    for f in mm.polygons:f.use_smooth=True
    mm.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v])
    o=bpy.data.objects.new('Rejected native mesh '+name,mm);bpy.context.collection.objects.link(o)
    mat=bpy.data.materials.get('Previous rejected story atlas')
    if mat is None:
      mat=make_mat('Previous rejected story atlas',(.3,.25,.2,1))
      for label,suffix in [('base','Atlas'),('metal','MetallicSmoothness')]:
        file=PRE/('previous-'+suffix+'.png')
        remote=str((D/('Story'+suffix+'.png')).relative_to(P))
        file.write_bytes(subprocess.check_output(['git','show',commit+':'+remote],cwd=P))
        node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(file))
        if label=='base':mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
        else:
          node.image.colorspace_settings.name='Non-Color'
          sep=mat.node_tree.nodes.new('ShaderNodeSeparateColor');mat.node_tree.links.new(node.outputs['Color'],sep.inputs['Color'])
          mat.node_tree.links.new(sep.outputs['Red'],mat.node_tree.nodes.get('Principled BSDF').inputs['Metallic'])
          inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1
          mat.node_tree.links.new(node.outputs['Alpha'],inv.inputs[1]);mat.node_tree.links.new(inv.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs['Roughness'])
    mm.materials.append(mat);return o

reports=[];pairs={}
paper_templates=prepare_story_papers() if BATCH=='story' else {}
COMPARE=os.environ.get('FP_STORY_COMPARE_COMMIT','') if BATCH=='story' else ''
for name,fn in BUILDERS.items():
    lo,hi,old,rotation=parse_old(name);parts=[];fn()
    rep=serialize(name,parts,lo,hi);reports.append(rep);newc=coll(name+' — REFINED',parts+old_meshes(old,name,RETAINED[name]) if name in RETAINED else parts)
    oldc=coll(name+' — ORIGINAL',[prior_native(name,COMPARE)]+old_meshes(old,name,RETAINED.get(name,set()),refine=False) if COMPARE else old_meshes(old,name));pairs[name]=(newc,oldc,rotation,lo,hi)
    # Render model with the preserved prefab-local inversion.
    for c in (newc,oldc):
      for o in c.objects:o.matrix_world=rotation@o.matrix_world
      c.hide_render=True;c.hide_viewport=True
    print(rep,flush=True)
for o in paper_templates.values():bpy.data.objects.remove(o,do_unlink=True)
(PRE/'audit.json').write_text(json.dumps(reports,indent=2))
# Save the source library with all refined pieces, no duplicated old meshes as deliverable.
for name,(newc,oldc,rot,lo,hi) in pairs.items():
    for o in newc.objects:o.matrix_world=rot.inverted()@o.matrix_world
    newc.hide_viewport=False
# Source has individual editable parts and material atlas packed.
# Keep comparison collections temporarily for rendering; remove them before final blend save.
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False
scene.render.resolution_x=560;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.world.color=(.11,.11,.11)
scene.view_settings.view_transform='AgX'
ground=bpy.data.materials.new('Preview floor');ground.diffuse_color=(.12,.15,.15,1);ground.use_nodes=True
ground.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.105,.125,.13,1)
ground.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.88
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.04));plane=bpy.context.object;plane.data.materials.append(ground)
def lamp(n,pos,power,color,size):
    l=bpy.data.lights.new(n,'AREA');l.energy=power;l.color=color;l.shape='DISK';l.size=size
    o=bpy.data.objects.new(n,l);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler();return o
lights=[lamp('Cold window',(3,3,7),1100,(.72,.84,1),5),lamp('Warm room',(-3,-4,5),1000,(1,.79,.59),4),lamp('Soft overhead',(0,1,6),500,(.91,.94,1),4)]
camd=bpy.data.cameras.new('Gameplay-like comparison camera');cam=bpy.data.objects.new('Gameplay camera',camd);scene.collection.objects.link(cam);scene.camera=cam;camd.type='ORTHO'
for i,(name,(newc,oldc,rot,lo,hi)) in enumerate(pairs.items()):
    if '--' in sys.argv and len(sys.argv)>sys.argv.index('--')+2 and str(i) not in sys.argv[sys.argv.index('--')+2].split(','): continue
    for o in newc.objects:o.matrix_world=rot@o.matrix_world
    newc.hide_viewport=True
    points=[rot@Vector((x,y,z)) for x in (lo.x,hi.x) for y in (lo.y,hi.y) for z in (lo.z,hi.z)]
    mn=Vector(tuple(min(v[k] for v in points) for k in range(3)));mx=Vector(tuple(max(v[k] for v in points) for k in range(3)))
    ctr=(mn+mx)*.5;size=max(mx.x-mn.x,mx.y-mn.y,mx.z-mn.z)
    cam.location=ctr+Vector((3.0,-5.7,4.7))*size
    cam.rotation_euler=(ctr-cam.location).to_track_quat('-Z','Y').to_euler();camd.ortho_scale=size*1.52
    plane.location.z=mn.z-.013
    for tag,c in [('before',oldc),('after',newc)]:
      c.hide_render=False;c.hide_viewport=False
      scene.render.filepath=str(PRE/f'{i}-{tag}.png');bpy.ops.render.render(write_still=True)
      c.hide_render=True;c.hide_viewport=True
    for o in newc.objects:o.matrix_world=rot.inverted()@o.matrix_world
for newc,oldc,_,_,_ in pairs.values():
    for o in list(oldc.objects):bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.collections.remove(oldc)
    newc.hide_render=False;newc.hide_viewport=False
# Arrange editable sources into a display line; coordinates remain local to each prefab
# (parent Empty offset is separate from mesh data).
for i,(name,(newc,_,_,_,_)) in enumerate(pairs.items()):
    empty=bpy.data.objects.new(name+' • source origin',None);newc.objects.link(empty)
    for o in list(newc.objects):
      if o!=empty:o.parent=empty
    empty.location=(i*2.7,0,0)
for o in [plane,cam,*lights]:bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(pathlib.Path(__file__).with_name({'bath':'BathMediaPass.blend','story':'HouseholdStoriesPass.blend','fragments':'DomesticFragmentsPass.blend','small':'DomesticDetailsPass.blend'}.get(BATCH,'FurniturePass.blend'))),compress=True)
