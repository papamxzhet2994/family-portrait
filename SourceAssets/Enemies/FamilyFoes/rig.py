"""Blender 5.2. Arguments after -- are the archive directory, scratch directory and Unity art root."""
from pathlib import Path
import sys
from zipfile import ZipFile
import bpy
import numpy as np
from mathutils import Vector

downloads, work, target = [Path(p).resolve() for p in sys.argv[sys.argv.index('--')+1:][:3]]
work.mkdir(parents=True, exist_ok=True)
sources = {
    'Puppet':'The_Puppet_Marionette_Remesh',
    'Hollow':'The_Hollow_Doll_Remesh',
    'TwinMelee':'The_Twins_Melee_Character_Remesh',
    'TwinRanged':'The_Twins_Ranged_Remesh',
    'Grudge':'The_Grudge_Character_Remesh',
    'Reflection':'The_Reflection_Character_Remesh',
    'MrCuddles':'Mr_Cuddles_Remesh_10k',
    'NoSignal':'No_Signal_Boss_Remesh_15k',
    'Uninvited':'the_uninvited_quad_10k',
}


def prepare(name, stem):
    tail = '20261217_texture_remesh_quad' if name == 'Uninvited' else '20261226_texture_remesh_tri'
    base = f'Meshy_AI_{stem}_{tail}'
    with ZipFile(downloads/(base+'_fbx.zip')) as archive:
        for ext in ('.fbx', '.png', '_normal.png', '_roughness.png', '_metallic.png'):
            (work/(name+ext)).write_bytes(archive.read(base+'_fbx/'+base+ext))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(work/(name+'.fbx')), use_anim=False)
    mesh, = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    world = mesh.matrix_world.copy()
    mesh.parent = None
    mesh.modifiers.clear()
    mesh.matrix_world = world.Identity(4)
    mesh.data.transform(world)
    xyz = np.array([v.co[:] for v in mesh.data.vertices])
    center = (xyz.min(0) + xyz.max(0))/2
    center[2] = xyz[:, 2].min()
    points = (xyz-center)/np.ptp(xyz[:, 2])
    print('SHAPE', name, len(points), len(mesh.data.polygons), points.min(0), points.max(0), flush=True)
    mesh.data.vertices.foreach_set('co', points.astype('f').ravel())
    mesh.data.update()
    mesh.data.materials.clear()
    mesh.data.materials.append(bpy.data.materials.new(name+'Surface'))
    mesh.name = mesh.data.name = name+'Skin'
    for obj in list(bpy.context.scene.objects):
        if obj != mesh:
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(work/(name+'.blend')))

# Landmarks measured on the supplied mesh in fractions of its height. Z up, face towards -Y.
# Height, hip, knee, shoulder(x,z), elbow(x,z), wrist(x,z), neck, half hip spacing.
landmarks = {
    'Puppet': (1.87,.55,.31, .070,.744, .126,.616, .186,.482, .792,.055),
    'Hollow': (1.56,.52,.25, .063,.773, .101,.64, .125,.50, .821,.061),
    'TwinMelee': (1.41,.386,.216, .159,.757, .282,.55, .337,.444, .786,.109),
    'TwinRanged': (1.49,.545,.27, .074,.8, .14,.66, .22,.53, .838,.065),
    'Grudge': (1.84,.388,.216, .204,.717, .295,.537, .345,.409, .84,.129),
    'Reflection': (1.64,.52,.27, .098,.794, .166,.664, .236,.527, .831,.077),
    'MrCuddles': (2.94,.39,.21, .123,.682, .236,.503, .307,.35, .717,.083),
    'Uninvited': (3.08,.38,.204, .156,.735, .267,.658, .36,.574, .76,.139),
}


def ramp(a, b, x):
    u = np.clip((x-a)/(b-a), 0, 1)
    return u*u*(3-2*u)


def trim_threads(mesh):
    # The five thin, fused string runs are replaced by live lines from the bar to the joints.
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    def thread(x,y,z):
        x = abs(x)
        if z >= .968:
            return False
        return (z > .924 or y > .062 and z > .355 or
                x > .116 and z > .694 or x > .124+.32*(.694-z) and z > .505)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if thread(*v.co)], context='VERTS')
    bm.to_mesh(mesh.data)
    bm.free()


def sleeve_islands(name, mesh, p):
    # A fingertip beside the coat must follow the hand, even when it is closer to the
    # hem than to the wrist. Flood the shell below each armpit before smoothing.
    cut = dict(Puppet=.649,TwinMelee=.597,TwinRanged=.705,Grudge=.557,
               Reflection=.699,MrCuddles=.522,Uninvited=.64).get(name)
    if cut is None:
        return None
    neighbours = [set() for _ in p]
    for edge in mesh.data.edges:
        u,v = edge.vertices
        neighbours[u].add(v)
        neighbours[v].add(u)
    loose = set(np.flatnonzero(p[:,2] < cut))
    labels = np.full(len(p),np.nan)
    while loose:
        part = [loose.pop()]
        for i in part:
            for other in neighbours[i]&loose:
                loose.remove(other)
                part.append(other)
        if len(part)<32:
            continue
        group = p[part]
        side = 1 if group[:,0].min()>.085 else -1 if group[:,0].max()<-.085 else 0
        labels[part] = side
    return labels


def humanoid(name, mesh, p):
    scale, hip, knee, sx, sz, ex, ez, wx, wz, neck, leg = landmarks[name]
    x,y,z = p.T
    ax = abs(x)
    joints = {}
    def add(key, parent, pivot, weight):
        joints[key] = (parent, pivot, weight)

    # Divide influence along the limb rather than projecting a horizontal cut through the coat.
    arm = np.zeros_like(z)
    arms = []
    islands = sleeve_islands(name,mesh,p)
    for side, suffix in ((-1,'L'), (1,'R')):
        a,b,c,d,e,f = sx,sz,ex,ez,wx,wz
        reach = name == 'Uninvited' and side < 0
        if reach:
            a,b,c,d,e,f = .214,.625,.36,.549,.41,.494
        if name == 'TwinMelee' and side < 0:
            a,b,c,d,e,f = .18,.73,.302,.539,.364,.436
        limit = np.interp(z, [f,d,b], [e,c,a])
        margin = {'Hollow':.012,'Puppet':.008,'TwinRanged':.011,'Reflection':.017,
                  'Grudge':.057,'TwinMelee':.051,'Uninvited':.048,'MrCuddles':.034}[name]
        mask = ramp(limit-margin*1.6,limit-margin*.1,side*x)*ramp(b+.065,b-.045,z)
        mask *= ramp(f-.20,f-.104,z)
        if name == 'Hollow':
            mask *= ramp(.324,.456,z)*ramp(.096-.032*ramp(.54,.77,z),.119-.039*ramp(.54,.77,z),ax)
        if name == 'Grudge':
            mask *= ramp(.23,.306,z)
        if name == 'TwinMelee':
            mask *= ramp(.25,.34,z)
        if name == 'MrCuddles':
            mask *= ramp(.16,.211,ax)
        if name == 'Uninvited':
            mask *= ramp(.207,.302,ax)
            if reach:
                mask = ramp(.253,.326,-x)*ramp(.366,.428,z)*ramp(.724,.62,z)
        if islands is not None and not reach:
            mask = np.where(np.isnan(islands),mask,(islands==side).astype(float))
        arm += mask
        arms.append((suffix, mask, (side*a,0,b), (side*c,0,d), (side*e,-.025,f)))

    bar = (z > .95).astype(float) if name == 'Puppet' else np.zeros_like(x)
    arm *= 1-bar
    core = (1-arm)*(1-bar)
    head = ramp(neck-.036,neck+.025,z)
    if name == 'Grudge':
        head *= ramp(.166,.079,ax)*ramp(.025,-.054,y)
    if name == 'MrCuddles':
        head = ramp(.658,.741,z)*ramp(.205,.125,ax)
    if name == 'Uninvited':
        head *= ramp(.164,.079,ax)
    leg_weight = ramp(hip+.042,hip-.072,z)
    if name == 'Hollow':
        leg_weight *= .58
    if name == 'TwinRanged':
        leg_weight *= ramp(.49,.21,z)
    spine = core*(1-leg_weight)
    chest = ramp(hip-.02,hip+.19,z)
    add('Hips',None,(0,0,hip),spine*(1-chest))
    add('Torso','Hips',(0,0,hip+.05),spine*chest*(1-head))
    add('Head','Torso',(0,-.04 if name=='Grudge' else 0,neck),spine*chest*head)
    if name == 'Puppet':
        add('Bar','Hips',(0,0,.98),bar)
        jaw = ramp(.828,.797,z)*ramp(.002,-.025,y)*head*core
        add('Jaw','Head',(0,-.021,.83),jaw)
        joints['Head'] = (*joints['Head'][:2], np.maximum(0,joints['Head'][2]-jaw))
    for suffix, mask, shoulder, elbow, wrist in arms:
        side = -1 if suffix=='L' else 1
        mask *= 1-bar
        lo = ramp(elbow[2]+.056,elbow[2]-.044,z)
        hand = ramp(wrist[2]+.024,wrist[2]-.025,z)
        add('Arm'+suffix,'Torso',shoulder,mask*(1-lo))
        add('Elbow'+suffix,'Arm'+suffix,elbow,mask*lo*(1-hand))
        add('Hand'+suffix,'Elbow'+suffix,wrist,mask*lo*hand)
        thigh = core*leg_weight*ramp(-.022,.022,side*x)
        shin = ramp(knee+.055,knee-.045,z)
        foot = ramp(.118,.054,z)
        add('Leg'+suffix,'Hips',(side*leg,0,hip),thigh*(1-shin))
        add('Knee'+suffix,'Leg'+suffix,(side*leg*1.13,-.018,knee),thigh*shin*(1-foot))
        add('Foot'+suffix,'Knee'+suffix,(side*leg*1.22,0,.085),thigh*shin*foot)
    def split(source, key, pivot, influence):
        parent, anchor, w = joints[source]
        add(key, source, pivot, w*influence)
        joints[source] = (parent,anchor,w*(1-influence))
    if name == 'MrCuddles':
        split('Head','EarL',(-.15,0,.816),ramp(-.105,-.18,x)*ramp(.73,.82,z))
        split('Head','EarR',(.09,0,.907),ramp(.04,.115,x)*ramp(.89,.961,z))
    if name == 'Uninvited':
        split('Torso','Witness',(-.183,-.075,.60),
              ramp(.055,.122,-x)*ramp(.007,-.083,y)*ramp(.52,.63,z))
        split('Torso','Rear',(-.193,.036,.734),ramp(.091,.19,-x)*ramp(.688,.812,z))
        split('Rear','Grasp',(-.249,.054,.904),ramp(.835,.926,z))
    return scale, joints


def receiver(mesh, p):
    x,y,z = p.T
    # Distinct material slot for the curved glass. Keep all the original UVs.
    mesh.data.materials.append(bpy.data.materials.new('Glass'))
    for face in mesh.data.polygons:
        a,b,c = face.center
        if b < -.174 and -.35 < a < .056 and .34 < c < .726:
            face.material_index = 1
    joints = {}
    cable = ramp(.216,.286,x)*ramp(.4,.535,z)
    plug = ramp(.357,.414,x)*ramp(.89,.77,z)
    loop = ramp(.58,.8,z)
    joints['Cable'] = ('Cabinet',(.196,.18,.486),cable*(1-loop)*(1-plug))
    joints['Loop'] = ('Cable',(.32,.265,.75),cable*loop*(1-plug))
    joints['Plug'] = ('Loop',(.41,.236,.80),cable*plug)
    ant = ramp(.753,.793,z)*(1-cable)
    left = ramp(-.061,-.099,x)
    joints['AntennaL'] = ('Cabinet',(-.12,.014,.77),ant*left)
    joints['AntennaR'] = ('Cabinet',(-.039,.014,.77),ant*(1-left))
    body = 1-ant-cable
    foot = body*ramp(.421,.295,z)
    joints['Cabinet'] = (None,(-.072,0,.431),body-foot)
    ends = [(-.39,-.31),(.079,-.364),(.43,.02),(-.088,.398),(-.46,.17)]
    closest = np.argmin(np.stack([(x-a)**2+(y-b)**2 for a,b in ends]),axis=0)
    feet = foot*ramp(.148,.264,np.hypot(x+.05,y))
    joints['Wires'] = ('Cabinet',(-.04,0,.347),foot-feet)
    for i,(a,b) in enumerate(ends):
        lower = ramp(.275,.16,z)
        w = feet*(closest==i)
        joints['Spider'+str(i)] = ('Cabinet',(a*.69,b*.61,.343),w*(1-lower))
        joints['Talon'+str(i)] = ('Spider'+str(i),(a*.94,b*.92,.215),w*lower)
    return 2.67,joints

def export(name):
    bpy.ops.wm.open_mainfile(filepath=str(work/(name+'.blend')))
    mesh = next(o for o in bpy.context.scene.objects if o.type=='MESH')
    if name == 'Puppet':
        trim_threads(mesh)
    p = np.array([v.co[:] for v in mesh.data.vertices])
    height, joints = receiver(mesh,p) if name=='NoSignal' else humanoid(name,mesh,p)
    def world(coords):
        return np.array(coords)*[-height,height,height]+[0,0,.012]
    mesh.data.vertices.foreach_set('co', world(p).astype('f').ravel())
    mesh.data.flip_normals()
    mesh.data.update()
    arm = bpy.data.armatures.new('Rig')
    rig = bpy.data.objects.new('Rig',arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,(parent,pivot,_) in joints.items():
        bone = arm.edit_bones.new('Skin_'+key)
        bone.head = Vector(world(pivot))
        bone.tail = bone.head + Vector((0,0,.065))
    for key,(parent,_,_) in joints.items():
        if parent:
            arm.edit_bones['Skin_'+key].parent = arm.edit_bones['Skin_'+parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    weights = np.stack([m for _,_,m in joints.values()],axis=1)
    weights /= weights.sum(1,keepdims=True)
    # Smooth along connected edges. Nearby fingers, folds and the cable remain separate.
    edges = np.array([e.vertices[:] for e in mesh.data.edges])
    u,v = np.concatenate([edges,edges[:,::-1]]).T
    degree = np.maximum(np.bincount(u,minlength=len(p)),1)[:,None]
    for _ in range(3 if name!='NoSignal' else 1):
        near = np.zeros_like(weights)
        np.add.at(near,u,weights[v])
        weights = .57*weights+.43*near/degree
    mesh.vertex_groups.clear()
    groups = [mesh.vertex_groups.new(name='Skin_'+n) for n in joints]
    for i,row in enumerate(weights):
        best = row.argsort()[-4:]
        best = best[row[best]>.002]
        total = row[best].sum()
        assert total>0
        for j in best:
            groups[j].add([i],float(row[j]/total),'REPLACE')
    mesh.parent = rig
    mesh.modifiers.new('Skin','ARMATURE').object = rig
    dest = target/name
    dest.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),
        object_types={'ARMATURE','MESH'}, axis_forward='-Z', axis_up='Y',
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', bake_anim=False)
    print('RIG',name,len(mesh.data.polygons),dict(zip(joints,weights.sum(0).round().astype(int).tolist())),flush=True)
    if '--geometry' in sys.argv:
        return
    size = 2048 if height>2 else 1024
    def read(suffix, resolution):
        tex = bpy.data.images.load(str(work/(name+suffix+'.png')))
        if suffix:
            tex.colorspace_settings.name = 'Non-Color'
        tex.scale(resolution,resolution)
        return tex
    def save(tex, label):
        tex.filepath_raw = str(dest/(name+label+'.png'))
        tex.file_format = 'PNG'
        tex.save()
        bpy.data.images.remove(tex)
    save(read('',size),'Color')
    save(read('_normal',size),'Normal')
    rough = read('_roughness',size//2)
    metal = read('_metallic',size//2)
    pixels = np.array(metal.pixels[:],dtype='f').reshape(-1,4)
    pixels[:,1:3] = 0
    pixels[:,3] = np.clip(1-np.array(rough.pixels[:])[::4],.08,.72)
    packed = bpy.data.images.new('MetalSmooth',width=size//2,height=size//2,alpha=True)
    packed.colorspace_settings.name = 'Non-Color'
    packed.alpha_mode = 'CHANNEL_PACKED'
    packed.pixels.foreach_set(pixels.ravel())
    save(packed,'Surface')


if __name__ == '__main__':
    for name,stem in sources.items():
        if '--reuse' not in sys.argv:
            prepare(name,stem)
        export(name)

