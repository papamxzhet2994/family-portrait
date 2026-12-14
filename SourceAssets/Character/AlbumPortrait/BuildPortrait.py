"""FAMILY PORTRAIT. Rebuild the opening cast in Blender 5.2, leaving combat assets intact."""
from pathlib import Path
import math, bpy, bmesh, random
from math import sin, cos, pi, exp
from mathutils import Vector, Matrix
folder=Path(__file__).resolve().parent
game=folder.parents[2]/'Assets/_Game'
assets=game/'Resources'
out=assets/'FamilyAlbumCut'/'Portrait'
out.mkdir(parents=True,exist_ok=True)
def ease(x):
    x=min(1,max(0,x))
    return x*x*(3-2*x)
def bell(x,w):return exp(-(x/w)**2)
def remove(obj):
    bpy.data.objects.remove(obj,do_unlink=True)
def prune(o,test):
    m=bmesh.new()
    m.from_mesh(o.data)
    bmesh.ops.delete(m,geom=[v for v in m.verts if test(o.matrix_world@v.co)],context='VERTS')
    m.to_mesh(o.data)
    m.free()
    o.data.update()
def fit(o,warp):
    m=o.data
    world=o.matrix_world.copy()
    local=world.inverted()
    keys=m.shape_keys
    for verts in [k.data for k in keys.key_blocks] if keys else [m.vertices]:
        for v in verts:v.co=local@warp(world@v.co)
    if keys:
        for v,k in zip(m.vertices,keys.key_blocks[0].data):v.co=k.co
    if m.has_custom_normals:
        bpy.context.view_layer.objects.active=o
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    m.update()
def mesh(name,vs,fs,joint=None,rig=None,mat=None):
    data=bpy.data.meshes.new(name)
    data.from_pydata(vs,[],fs)
    data.update()
    for f in data.polygons:f.use_smooth=True
    obj=bpy.data.objects.new(name,data)
    bpy.context.scene.collection.objects.link(obj)
    if mat:obj.data.materials.append(mat)
    if rig:
        obj.parent=rig
        obj.matrix_world=Matrix.Identity(4)
        obj.vertex_groups.new(name=joint).add(list(range(len(vs))),1,'REPLACE')
        obj.modifiers.new("Anatomy","ARMATURE").object=rig
    return obj

def preview_materials():
    # Unity uses per-renderer tints via AlbumPortrait. Preserve the same swatches
    # for direct editing in Blender without editing the shared eye texture.
    palette={'Chestnut roots':(.027,.011,.008),'Chestnut shadow':(.041,.019,.012),
             'Chestnut sienna':(.064,.029,.017),'Chestnut light':(.103,.058,.033),
             'Wrist knit':(.022,.016,.018),'Wrist thread':(.39,.021,.014),
             'Ribbed neckline':(.026,.019,.018),'Antique gold':(.64,.36,.076)}
    for obj in bpy.context.scene.objects:
        if obj.type!='MESH':continue
        color=next((v for k,v in palette.items() if obj.name.startswith(k)),None)
        if color:
            mat=bpy.data.materials.new(obj.name+' finish')
            mat.diffuse_color=(*color,1)
            mat.roughness=.73
            obj.data.materials[0]=mat
        elif obj.name.startswith("Fisherman"):
            mat=obj.data.materials[0]
            mat.diffuse_color=(.012,.081,.072,1)
            if mat.use_nodes:
                sockets=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs
                tone=sockets['Base Color']
                if tone.links:
                    color=mat.node_tree.nodes.new('ShaderNodeMixRGB')
                    color.blend_type='MULTIPLY'
                    color.inputs[0].default_value=1
                    color.inputs[2].default_value=(.52,1.9,2.38,1)
                    mat.node_tree.links.new(tone.links[0].from_socket,color.inputs[1])
                    mat.node_tree.links.new(color.outputs[0],tone)

def export(name,rig=None):
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.preferences.filepaths.save_version=0
    if rig:bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'ARMATURE','MESH'},
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    preview_materials()
    if name=="AdamPortrait":
        import runpy
        runpy.run_path(str(folder/'MakeHumanFaces.py'))['preview'](bpy.context.scene.objects,out)
    for img in bpy.data.images:
        if img.source!='FILE':continue
        tex=assets/'FamilyV42/Textures'/Path(img.filepath).name
        if tex.exists():img.filepath=str(tex)
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/(name+'.blend')),compress=True)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/(name+'.blend')),compress=True)

def family(who):
    bpy.ops.import_scene.fbx(filepath=str(assets/'FamilyV42'/(who+'.fbx')),use_anim=False)
    return [o for o in bpy.context.selected_objects if o.type in {'MESH','ARMATURE'}]

def build_adam():
    bpy.ops.wm.open_mainfile(filepath=str(folder.parent/'YoungManOpening.blend'),load_ui=False)
    original=bpy.data.objects['Body']
    rig=original.find_armature()
    for o in list(bpy.context.scene.objects):
        if o!=original and o!=rig:remove(o)
    original.name='Worn tour shirt and denim'
    original.shape_key_clear()
    # Keep the worn graphic, bag strap, sleeves and silhouette of the supplied outfit.
    prune(original,lambda p:p.z>1.487 or (abs(p.x)>.244 and p.z<.877 and p.z>.55))
    def fabric(p):
        x,y,z=p
        shoulder=ease((z-1.355)/.13)
        x=.012+(x-.012)*(1-.16*shoulder*bell(x-.012,.15))
        # Taper the oversize cuff into the wrist.
        w=ease((.984-z)/.110)*ease((abs(x)-.228)/.048)*ease((z-.53)/.22)
        x-=(x-math.copysign(.315,x))*.16*w
        y-=(y+.005)*.28*w
        # Flatten the truncated rim beneath the sewn neckline.
        radius=math.hypot(x-.012,y-.031)
        z-=ease((z-1.42)/.065)*.033*ease((.103-radius)/.042)
        return Vector((x,y,z))
    fit(original,fabric)
    cast=family("Sonya")
    base=next(o for o in cast if o.type=='ARMATURE')
    find=lambda prefix:next(o for o in cast if o.name.startswith(prefix))
    skin=find('Anatomical')
    brow=find('Eyebrows')
    iris=find('Irises')
    teeth=find('Teeth')
    tongue=find('Tongue')
    # Preserve the source hand weights all the way to each fingertip.
    hand=skin.copy()
    hand.data=skin.data.copy()
    bpy.context.scene.collection.objects.link(hand)
    hand.name="Adam articulated palms"
    hand.shape_key_clear()
    prune(hand,lambda p:abs(p.x)<.32)
    prune(skin,lambda p:abs(p.x)>.19 or p.z<1.346)
    skin.name='Body'
    rest=lambda a,n:a.matrix_world@a.data.bones[n].head_local
    def shape(p):
        x,y,z=p
        d=z-1.5385
        front=ease((-y-.06)/.05)
        # Rebuild the long bridge, angular jaw and tired lower lids around Adam's sockets.
        jaw=bell(d+.069,.043)
        orbital=bell(abs(x)-.031,.02)*bell(d,.016)
        xx=x*(1.055+.144*jaw+.04*bell(d-.046,.043)-.065*bell(d+.028,.022))
        yy=(y+.1131)*1.10-.084
        yy+=front*(.003*orbital-.006*bell(x,.014)*bell(d+.026,.025)+.005*bell(abs(x)-.044,.023)*bell(d+.032,.031))
        zz=1.647+d*(1.081 if d<0 else 1.03)
        zz+=front*(.002*orbital-.002*bell(x,.035)*bell(d+.056,.022))
        u=ease((1.45-z)/.08)
        return Vector((.014+xx*(1-.38*u),yy+.021*u,zz-.034*u))
    # Articulated fingers use the same local forward vector as the old grip sockets.
    maps={}
    renamed={}
    for prefix,suffix,sign in [('Left','L',1),('Right','R',-1)]:
        src=prefix+'Hand'
        dst='Hand_'+suffix
        wrist=rest(base,src)
        target=rest(rig,dst)
        def frame(a,b):
            y=a.normalized()
            z=b.cross(y).normalized()
            return Matrix((y.cross(z),y,z)).transposed()
        f=frame(rest(base,src+'Middle1')-wrist,rest(base,src+'Index1')-rest(base,src+'Pinky1'))
        t=frame(rest(rig,'Socket_'+src)-target,Vector((0,-1,.18)))
        mat=Matrix.Translation(target)@(t@f.transposed()).to_4x4()@Matrix.Scale(.96,4)@Matrix.Translation(-wrist)
        maps[sign]=mat
        for b in base.data.bones:
            if b.name.startswith(src):renamed[b.name]=dst+b.name[len(src):]
    bones=[(renamed[b.name],renamed[b.parent.name],maps[1 if b.name.startswith('Left') else -1]@base.matrix_world@b.head_local,
            maps[1 if b.name.startswith('Left') else -1]@base.matrix_world@b.tail_local)
        for b in base.data.bones if b.name in renamed and b.parent and b.parent.name in renamed]
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for name,parent,a,b in bones:
        bone=rig.data.edit_bones.new(name)
        bone.head=a;bone.tail=b;bone.parent=rig.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    fit(hand,lambda p:maps[1 if p.x>0 else -1]@p)
    fit(hand,lambda p:Vector((p.x,p.y-.021*ease((p.z-.835)/.065),p.z)))
    prune(hand,lambda p:p.z>.903)
    for group in hand.vertex_groups:
        if group.name in renamed:group.name=renamed[group.name]
        elif 'ForeArm' in group.name:group.name='Forearm_'+('L' if group.name.startswith('Left') else 'R')
    for o in [skin,brow,iris,teeth,tongue,hand]:
        if o!=hand:
            fit(o,shape)
            if o.data.shape_keys:o.data.shape_keys.key_blocks['MouthOpen'].name="Scream"
            o.vertex_groups.clear()
            head=o.vertex_groups.new(name="Head")
            neck=o.vertex_groups.new(name="Neck")
            for v in o.data.vertices:
                p=o.matrix_world@v.co
                w=ease((p.z-1.477)/.072) if o==skin else 1
                head.add([v.index],w,'REPLACE')
                if w<1:neck.add([v.index],1-w,'REPLACE')
        world=o.matrix_world.copy()
        o.parent=rig;o.matrix_world=world
        for mod in o.modifiers:
            if mod.type=='ARMATURE':mod.object=rig
        o.data.update()
    for o in cast:
        if o not in (skin,brow,iris,teeth,tongue): remove(o)
    import runpy
    cast_face=runpy.run_path(str(folder/'MakeHumanFaces.py'))
    cast_face['textures'](out)
    cast_face['generate']('Adam',skin,brow,iris,teeth,tongue,(.014+.0303,-.084,1.647))
    # A closed-lip half smile. Keep the centre line and teeth in place.
    for name in ['Photo Smile','Concern','RoundVowel']:
        key=skin.shape_key_add(name=name,from_mix=False)
        for v in key.data:
            p=skin.matrix_world@v.co
            x,y,z=p.x-.014,p.y,p.z-1.647
            w=ease((-y-.068)/.037)
            if name=='Photo Smile':
                q=w*bell(abs(x)-.025,.016)*bell(z+.067,.016)*(.85 if x<0 else 1)
                p+=Vector((x*.084,.0008,.0068))*q
                p.z+=w*.0014*bell(abs(x)-.039,.02)*bell(z+.016,.016)
            elif name=='Concern':
                p.z+=w*.0037*bell(abs(x)-.017,.015)*bell(z-.018,.012)
            else:
                p.x-=w*.19*x*bell(x,.029)*bell(z+.067,.017)
                p.y-=w*.003*bell(x,.022)*bell(z+.067,.015)
            v.co=skin.matrix_world.inverted()@p
    # Reinforce the seam where the two different wrist topologies meet.
    for sign,side in [(-1,'R'),(1,'L')]:
        # Both cuffs follow the same gradual change of weights as the wrist.
        for j,(height,width,r,depth) in enumerate(((.883,.066,.032,.036),(.901,.004,.033,.037),(.865,.003,.033,.037))):
            vs=[]; fs=[]; n=24
            for i,(u,size) in enumerate(((-.5,.19),(-.49,.96),(-.43,1),(.41,1),(.48,.98),(.5,.15))):
                z=height+width*u
                for k in range(n):
                    t=2*pi*k/n
                    vs.append(((.314-(z-.86)*.131)*sign+size*r*cos(t),-.010+.22*(z-.86)+depth*size*sin(t),z+.001*sin(4*t)))
                    if i:
                        a=i*n+k;b=i*n+(k+1)%n
                        fs.append((a-n,b-n,b,a))
            name='Wrist knit' if j==0 else 'Wrist thread'
            o=mesh(name+' '+side+str(j),vs,fs,'Hand_'+side,rig,iris.data.materials[0])
            group=o.vertex_groups.new(name='Forearm_'+side)
            for v in o.data.vertices:
                w=.15+.85*ease((v.co.z-.846)/.06)
                group.add([v.index],w,'REPLACE')
                o.vertex_groups[0].add([v.index],1-w,'REPLACE')
    # Close the cut boundary left by the old integrated throat geometry.
    vs=[]; fs=[]; n=64
    for j,(r,z) in enumerate(((.095,-.011),(.086,.004),(.079,.012),(.073,.017),
                              (.072,.020),(.064,.025),(.058,.024),(.046,.016),(.04,.001))):
        for i in range(n):
            t=2*pi*i/n
            vs.append((.012+r*sin(t),.031-(r+.008)*cos(t),1.451-.020*cos(t)+z))
            if j:
                a=j*n+i;b=j*n+(i+1)%n
                fs.append((a-n,b-n,b,a))
    collar=mesh('Ribbed neckline',vs,fs,'Neck',rig,iris.data.materials[0])
    hair(rig,iris.data.materials[0],False)
    export("AdamPortrait",rig)

def sweep(groups,name,controls,radii,depth=.46,axis=(0,-1,0),sides=7,res=3):
    vs,fs=groups.setdefault(name,([],[]))
    path=[];rr=[]
    points=[Vector(p) for p in controls]
    for j in range(len(points)-1):
        a,b,c,d=points[max(0,j-1)],points[j],points[j+1],points[min(len(points)-1,j+2)]
        for k in range(res):
            t=k/res
            path.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
            rr.append(radii[j]*(1-t)+radii[j+1]*t)
    path.append(points[-1]);rr.append(radii[-1])
    start=len(vs)
    # Parallel transport from tip to root avoids flips where a lock bends
    # towards the forehead and the tangent becomes parallel to the guide.
    directions=[(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized() for i in range(len(path))]
    basis=[None]*len(path)
    for i in reversed(range(len(path))):
        along=directions[i]
        if i==len(path)-1:
            across=Vector(axis).cross(along)
            if across.length<.05:across=Vector((1,0,0)).cross(along)
        else:
            across=directions[i+1].rotation_difference(along)@basis[i+1]
        basis[i]=across.normalized()
    for i,p in enumerate(path):
        along=directions[i]
        across=basis[i]
        normal=along.cross(across)
        for k in range(sides):
            ang=k*2*pi/sides
            vs.append(p+rr[i]*(across*cos(ang)+normal*(depth*sin(ang))))
            if i:
                a=start+(i-1)*sides+k;b=start+(i-1)*sides+(k+1)%sides
                fs.append((a,b,b+sides,a+sides))
    fs.extend([tuple(reversed(range(start,start+sides))),tuple(range(len(vs)-sides,len(vs)))])

def hair(rig,mat,girl):
    groups={}
    rng=random.Random(826 if girl else 424)
    origin=Vector((0,-.045,1.5385) if girl else (.014,-.003,1.647))
    # Solid cap with a higher forehead and longer hair at the nape.
    vs,fs=groups.setdefault('Chestnut roots',([],[]))
    n=48
    for j in range(16):
        for i in range(n):
            a=2*pi*i/n
            f=cos(a)
            t=(1.79-.70*f-.057*cos(3*a)+.035*sin(5*a))*(j+.01)/15.01
            vs.append(Vector((.104*sin(t)*sin(a),-.126*sin(t)*f,.148*cos(t)+.001)))
            if j:
                k=(j-1)*n+i;l=(j-1)*n+(i+1)%n
                fs.append((k,k+n,l+n,l))
    fs.append(tuple(range(n)))
    # Alternating ribbons break the silhouette without obscuring both pupils.
    for j in range(38):
        a=(j+.75)*2*pi/38
        side=1 if sin(a)>0 else -1
        f=cos(a)
        end=1.87-.78*f+.14*sin(3*a)
        if f>.61:continue
        path=[]
        for i in range(5):
            u=i/4
            t=.23+(end-.23)*u
            b=a+.19*sin(3*u)*side
            extra=rng.uniform(-.003,.003)
            r=.102+(.005 if girl else .013)*sin(pi*u)+extra
            z=.145*cos(t)-(.082 if girl else .028)*u**4+rng.uniform(-.005,.005)
            path.append((r*sin(b)*sin(t)+(.005 if girl else .018)*u**4*side,-.13*cos(b)*sin(t)+.015*u**4,z))
        sweep(groups,['Chestnut shadow','Chestnut sienna','Chestnut shadow','Chestnut light'][j%4],path,
              [.01,.024,.021,.012,.0006],.38,(sin(a),-cos(a),.2))
    # Forehead locks have separate root, sweep and tip lines. Leave the eye line clear.
    for j in range(34):
        left=j<20
        s=(j%20)/19 if left else (j-20)/13
        s=.06+.9*s
        r=rng.uniform(-1,1)
        if girl:
            sign=-1 if left else 1
            x=sign*(.078+.029*s)
            path=[(.029,-.015+.045*s,.135),(.029+sign*.046,-.074+.023*s,.126),
                  (x*.74,-.108+.037*s,.081+.032*s),(x,-.099+.061*s,.034+.046*s),
                  (x+.006*sign,-.077+.056*s,-.062+.092*s+.012*r)]
            if left:
                path[2]=(-.042-.029*s,-.122+.045*s,.055+.047*s)
                path[3]=(-.081-.014*s,-.092+.048*s,.006+.065*s)
            sweep(groups,('Chestnut sienna','Chestnut shadow','Chestnut light','Chestnut roots')[j%4],path,
                  [.008,.015,.013,.008,.0003],.29,(sign*.4,-1,0))
        else:
            s=-.96+1.92*j/33
            x=.090*s
            sign=1 if j>11 else -1
            bend=.0045*sin(j*.91)
            z=.039+.013*sin(2.41*j)+.007*r-.027*abs(s)**4
            if j in (18,19,4,27):z-=.029
            path=[(-.023+.032*s,-.018,.145+.004*r),(.49*x-.022,-.065,.134-.014*s*s+.003*r),
                  (.81*x-.013,-.106+.022*s*s,.104-.005*s*s+.003*r),
                  (x+bend,-.124+.039*s*s-.003*r,.048+.53*z),
                  (x+.010*sign+.006*r,-.12+.034*s*s-.004*r,z)]
            sweep(groups,('Chestnut sienna','Chestnut shadow','Chestnut light','Chestnut roots')[j%4],path,
                   [.008,.014,.011,.006,.0004],.27,res=6)
    if not girl:
        for i in range(15):
            x=rng.uniform(-.063,.063)
            z=rng.uniform(.126,.15)-.39*abs(x)
            sign=1 if x>-.015 else -1
            sweep(groups,'Chestnut light' if i%4==0 else 'Chestnut shadow',[(x*.56,.037,.120),
                (x,-.007,z-.013),(x+.017*sign,-.037,z),(x+.035*sign,-.058,z-.032)],
                [.007,.011,.008,.0004],.44,(0,0,1),res=5)
        # Secondary wisps follow the parting without adding volume under the band.
        for j in range(32):
            a=j/31*2-1
            x=a*.086
            s=-1 if x<-.029 else 1
            z=.024+.008*sin(8*j)+.01*cos(1.7*j)
            sweep(groups,'Chestnut light' if j%4 else 'Chestnut sienna',
                [(-.02+.32*x,-.052,.137),(.63*x-.02,-.10+.022*a*a,.115),
                 (x-.009*s,-.125+.039*a*a,.073),(x+.008*s,-.127+.036*a*a,z)],
                [.003,.005,.003,.0001],.32,res=5)
    for name,(vs,fs) in groups.items():
        if not girl:
            for v in vs:
                # The band rests on the crown. Taper hair clear of the ear cushions.
                v.z*=.98
                v.x*=.946-.15*ease((.057-abs(v.z))/.048)*ease((v.y+.057)/.042)
                v.y*=.952
        hairpiece=mesh(name,[origin+v for v in vs],fs,'Head',rig,mat)
        uv=hairpiece.data.uv_layers.new(name='Strands')
        for loop in hairpiece.data.loops:
            v=vs[loop.vertex_index]
            uv.data[loop.index].uv=((v.x*5+v.y*2+.4,v.z*2+.5) if girl else
                ((loop.vertex_index%7)/14+.05,v.z*2.7+.51))

def build_sonya():
    bpy.ops.wm.read_homefile(use_empty=True)
    cast=family("Sonya")
    rig=next(o for o in cast if o.type=="ARMATURE")
    for item in cast:
        if item.name.startswith('Short layered'):
            remove(item);continue
        if item.name.startswith(('Anatomical','Irises','Eyebrows','Teeth','Tongue')):
            def soften(p):
                x,y,z=p
                d=z-1.5385
                q=ease((z-1.415)/.053)
                near=bell(abs(x)-.03,.024)*bell(d,.022)
                return Vector((x*(1+q*(.04*near-.052*bell(d+.072,.028))),
                    y+q*(.003*bell(x,.014)*bell(d+.024,.022)-.003*bell(abs(x)-.046,.023)*bell(d+.025,.018)),
                    z+q*(.05*d*near+.003*bell(d+.087,.034)+.0025*bell(d+.058,.014)*bell(abs(x)-.025,.012))))
            fit(item,soften)
        if item.name.startswith('Fisherman'):
            fit(item,lambda p:Vector((p.x*(1+.045*bell(p.z-1.09,.075)),p.y-.006*bell(p.z-1.08,.058),p.z)))
    mat=next(o for o in cast if o.type=='MESH' and o.name.startswith('Irises')).data.materials[0]
    hair(rig,mat,True)
    groups={}
    for s in (-1,1):
        path=[(s*(.084+.009*sin(2*pi*i/18)),-.035,1.479+.011*cos(2*pi*i/18)) for i in range(19)]
        sweep(groups,"Antique gold",path,[.0018]*len(path),1,(0,-1,0),7,1)
    for name,(vs,fs) in groups.items():mesh(name,vs,fs,'Head',rig,mat)
    export("SonyaPortrait",rig)

def build_headset():
    import runpy
    runpy.run_path(str(folder/'StudioHeadset.py'))['build'](mesh, export)

if __name__=="__main__":
    build_adam()
    build_sonya()
    build_headset()
