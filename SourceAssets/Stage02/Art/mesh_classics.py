"""Blender 5.2, run in background with -- <unpacked Meshy folder> <ClassicArt directory>."""
import math
from math import sin, cos, pi
from pathlib import Path
import sys
import tempfile
import bpy
import numpy as np
from mathutils import Vector, Euler

source, target = (Path(arg).resolve() for arg in sys.argv[sys.argv.index('--') + 1:])
sizes = dict(Crawler=.92, Mockery=1.79, Tantrum=1.47, Toy=1.28, Watcher=1.72, Whisper=1.66)


def prepare(name, intermediate):
    file = next(source.rglob('Meshy_AI_the_' + name.lower() + '_*20261219*.fbx'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file), use_anim=False)
    mesh = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
    world = mesh.matrix_world.copy()
    mesh.parent = None
    mesh.modifiers.clear()
    mesh.matrix_world.identity()
    mesh.location = (0,0,0)
    mesh.rotation_euler = (0,0,0)
    mesh.scale = (1,1,1)
    mesh.data.transform(world)
    xyz = np.array([v.co[:] for v in mesh.data.vertices])
    center = (xyz.min(0) + xyz.max(0)) / 2
    center[2] = xyz[:,2].min()
    points = (xyz - center) / np.ptp(xyz,axis=0).max()
    mesh.data.vertices.foreach_set('co', (points*sizes[name]).astype('f').ravel())
    mesh.data.materials.clear()
    mesh.data.materials.append(bpy.data.materials.new(name + '_Skin'))
    mesh.name = mesh.data.name = name + 'Skin'
    for obj in list(bpy.context.scene.objects):
        if obj != mesh:
            bpy.data.objects.remove(obj,do_unlink=True)
    for suffix in ('','_normal'):
        tex = bpy.data.images.load(str(file.with_name(file.stem + suffix + '.png')))
        if suffix:
            tex.colorspace_settings.name = 'Non-Color'
        tex.scale(1024,1024)
        tex.filepath_raw = str(target/'Textures'/(name + suffix + '.png'))
        tex.file_format = 'PNG'
        tex.save()
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(intermediate))


# Joint landmarks as fractions of the longest dimension. Forward is -Y.
# Hip, waist, neck, skull, and paired shoulder/elbow/hand & thigh/knee/foot.
anchors = {
    'Toy': ((0,0,.37),(0,0,.51),(0,-.01,.70),(0,0,.94),
            (.08,0,.63),(.18,0,.49),(.25,-.01,.36),
            (.06,0,.33),(.075,.01,.20),(.09,-.04,.02)),
    'Whisper': ((0,.04,.32),(0,.03,.50),(0,.015,.79),(0,-.075,.93),
                (.085,.03,.77),(.137,.01,.61),(.038,-.107,.66),
                (.046,.034,.29),(.056,.026,.162),(.07,-.01,.02)),
    'Tantrum': ((0,.07,.36),(0,.05,.52),(0,.002,.713),(0,-.086,.86),
                (.17,.09,.69),(.253,.105,.55),(.28,.023,.37),
                (.112,.068,.37),(.15,.024,.20),(.174,.04,.02)),
    'Mockery': ((-.06,.032,.41),(-.068,.015,.55),(-.085,.008,.814),(-.11,-.012,.95),
                (.03,.01,.76),(.07,.015,.57),(.27,-.015,.74),
                (.008,.025,.413),(-.009,.013,.222),(.052,-.014,.028)),
    'Watcher': ((0,0,.51),(0,0,.61),(0,0,.81),(0,0,.96),
                (.083,.022,.78),(.16,.025,.595),(.29,-.028,.35),
                (.043,.008,.48),(.056,.008,.29),(.075,-.02,.04)),
    'Crawler': ((.067,.169,.62),(.024,.068,.694),(.012,-.064,.79),(0,-.137,.91),
                (.142,-.114,.74),(.213,-.192,.43),(.12,-.427,.059),
                (.177,.172,.606),(.337,.162,.377),(.387,.133,.04))
}


def skeleton(name, mesh):
    height = sizes[name]
    hip, waist, neck, skull, *limbs = anchors[name]
    segments = {'Root': (None,(0,0,0),hip), 'Hips': ('Root',hip,waist),
                'Chest': ('Hips',waist,neck), 'Head': ('Chest',neck,skull)}
    for side in (-1,1):
        a,b,c,d,e,f = [(x*side,y,z) for x,y,z in limbs]
        if side < 0 and name == 'Mockery':
            a,b,c = (-.186,.01,.76),(-.249,.014,.61),(-.24,-.036,.792)
            d,e,f = (-.115,.019,.41),(-.116,.01,.207),(-.13,-.014,.02)
        if side < 0 and name == 'Crawler':
            a,b,c = (-.184,-.068,.732),(-.282,-.215,.506),(-.362,-.364,.075)
            d,e,f = (-.041,.13,.551),(.05,.4,.209),(-.018,.289,.036)
        k = 'L' if side > 0 else 'R'
        segments['Arm'+k] = ('Chest',a,b)
        segments['Elbow'+k] = ('Arm'+k,b,c)
        segments['Leg'+k] = ('Hips',d,e)
        segments['Knee'+k] = ('Leg'+k,e,f)

    arm = bpy.data.armatures.new('Puppet')
    rig = bpy.data.objects.new('Puppet',arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,(parent,head,end) in segments.items():
        bone = arm.edit_bones.new(key)
        bone.head = Vector(head)*height
        bone.tail = bone.head + Vector((0,0,.095))
        if parent:
            bone.parent = arm.edit_bones[parent]
    if name == 'Tantrum':
        # Unweighted contact sockets follow the fist centres in bind space.
        for side,key in ((1,'L'),(-1,'R')):
            socket = arm.edit_bones.new('Fist'+key)
            socket.head = Vector((.278*side,.012,.38))*height
            socket.tail = socket.head + Vector((0,0,.043))
            socket.parent = arm.edit_bones['Elbow'+key]
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.animation_data_create()
    names = list(segments)[1:]
    points = np.array([v.co[:] for v in mesh.data.vertices])/height
    weights = np.zeros((len(points),len(names)))
    if name == 'Watcher':
        # Retain the supplied Mixamo binding, consolidating fingers, feet and spine.
        remap = dict(Hips='Hips', Spine='Hips', Spine1='Chest', Spine2='Chest',
                     Neck='Head', Head='Head', HeadTop_End='Head', headfront='Head')
        for side in ('Left','Right'):
            for joint,dst in dict(Shoulder='Chest',Arm='Arm',ForeArm='Elbow',Hand='Elbow',
                                  UpLeg='Leg',Leg='Knee',Foot='Knee',ToeBase='Knee').items():
                remap[side+joint] = dst + (side[0] if dst!='Chest' else '')
        for v in mesh.data.vertices:
            for g in v.groups:
                key = mesh.vertex_groups[g.group].name.split(':')[-1]
                weights[v.index,names.index(remap[key])] += g.weight
    else:
        x,y,z = points.T
        edges = np.array([e.vertices[:] for e in mesh.data.edges])
        u,v = np.concatenate((edges,edges[:,::-1])).T
        if name == 'Tantrum':
            # The fists hang a few millimetres from the shorts. Follow each hand's
            # topology below the elbow instead of splitting the fabric by X.
            hands = (np.abs(x) > .27) & (z < .46)
            while True:
                grown = hands.copy()
                grown[v[hands[u]]] = True
                grown &= z < .47
                if np.array_equal(grown,hands):
                    break
                hands = grown
        for i,key in enumerate(names):
            _,a,b = segments[key]
            axis = np.subtract(b,a)
            t = ((points-a) @ axis / (axis@axis)).clip(.105,.95)
            dist = np.linalg.norm(points-a-t[:,None]*axis,axis=1)
            if key=='Head':
                dist -= .035
            if key in ('Chest','Hips'):
                dist -= .022
            # Cloth hangs within the reach of the hands. Keep the hem on the pelvis
            # and the tails of the coat out of both sleeves before smoothing.
            if key.startswith(('Arm','Elbow')):
                if name == 'Toy':
                    hem = np.interp(z,[.34,.40,.48,.53,.58],[.195,.181,.15,.111,.078])
                    dist += .32*((z < .58) & (np.abs(x) < hem))
                    dist += .24*(z > .685)
                elif name == 'Mockery':
                    dist += .32*((z < .545) | ((z < .69) & (x > -.195) & (x < .025)))
                    dist += .22*((z < .62) & (x < 0) & (y > .042))
                elif name == 'Tantrum':
                    dist += .36*((z < .47) & ~hands)
                    dist += .24*((z >= .47) & (z < .56) & (np.abs(x) < .209))
            if name in ('Whisper','Toy','Mockery') and key.startswith(('Leg','Knee')):
                dist += .18*(points[:,2] > limbs[3][2])
            if name == 'Toy' and key.startswith(('Leg','Knee')):
                dist += .22*((z > .295) & ((np.abs(x) > .101) | (np.abs(points[:,1]) > .05)))
            weights[:,i] = -dist
        weights = np.exp((weights-weights.max(1,keepdims=True))*130)
        weights /= weights.sum(1,keepdims=True)
        # Diffuse across neighbouring faces to soften elbows without bridging separate limbs.
        degree = np.bincount(u,minlength=len(points)).clip(1)[:,None]
        for _ in range(6):
            near = np.zeros_like(weights)
            np.add.at(near,u,weights[v])
            weights = .42*weights + .58*near/degree

    mesh.vertex_groups.clear()
    groups = [mesh.vertex_groups.new(name=n) for n in names]
    for i,row in enumerate(weights):
        best = row.argsort()[-4:]
        total = row[best].sum()
        if total < .00001:
            groups[0].add([i],1,'REPLACE')
        else:
            for j in best:
                if row[j] > total*.001:
                    groups[j].add([i],float(row[j]/total),'REPLACE')
    mesh.parent = rig
    mesh.modifiers.new('Skin','ARMATURE').object = rig
    return rig


def smooth(t):
    t = max(0,min(1,t))
    return t*t*(3-2*t)


def pose(name, state, t):
    # Positive pitch bows the trunk, negative pitch reaches forward with the arms.
    crawler, toy = name=='Crawler', name=='Toy'
    whisper, tantrum = name=='Whisper', name=='Tantrum'
    watcher, mockery = name=='Watcher', name=='Mockery'
    gait = state in ('Chase','Reposition')
    wave = sin(2*pi*t)
    step = wave if gait else 0
    weight = step*step
    breath = sin(2*pi*t) if state=='Idle' else 0
    wind = smooth(t*1.12) if state=='Telegraph' else 0
    hit = follow = 0
    if state=='Attack':
        speed = 4 if watcher or mockery else 2.85
        wind = 1-smooth(t*speed)
        # Stretch into contact, then let the mass settle before recovery.
        hit = (1-wind)*(1-.5*smooth((t-.54)/.46))
        hit += .08*sin(pi*smooth((t-.26)*3.2))
        follow = smooth((t-.24)*2)
    if state=='Recovery':
        follow = 1-smooth(t*1.35)
        hit = .5*(1-smooth(t*2))
    hurt = sin(pi*t)**2 if state=='Hurt' else 0
    fall = smooth((t-.09)*1.48) if state=='Death' else 0
    start = 1-smooth(t*1.4) if state=='Spawn' else 0
    rage = sin(t*pi) if state=='Frenzy' else 0
    shiver = sin(t*4*pi)*rage
    tremor = sin(3*pi*t)*sin(pi*t)**2 if state=='Telegraph' else 0
    crouch = start + (.48 if toy else .29)*wind + .22*follow
    twist = (8 if not toy else 13)*step
    bow = 4+2*breath + 4*weight
    nod, tilt, turn = -6-breath*4, 4*cos(2*pi*t)*breath, 0
    arm, bend, spread = -5, -12, -9
    if whisper:
        bow += -22*wind+35*hit
        nod += -14*wind + 12*follow
        twist += -16*wind+17*hit
        arm,bend,spread = 7+16*wind-39*hit, 4+7*wind+15*hit, 9*wind-6*hit
        tilt += 9 + 12*wind
    elif crawler:
        bow += 19*wind-14*hit+4*weight
        nod -= 23*wind-8*hit
        twist += 13*wind-16*hit
        arm,bend,spread = -bow+12*wind-22*hit, -14*wind+18*follow, 7*wind
    elif toy:
        twist += 37*wind - 45*hit+23*follow
        tilt += 14*wind+6*tremor-16*hit
        nod += 25*wind-20*hit
        arm,bend,spread = 21*wind-95*hit+46*follow, 0, -19+39*hit
        crouch += .49*follow
    elif tantrum:
        bow += -23*wind+25*hit-24*rage
        nod += 22*wind-15*hit+12*shiver
        arm,bend,spread = 29*wind-109*hit-116*rage, -9-24*wind, -8+27*wind+34*rage
        twist += 8*tremor+17*shiver
    elif watcher:
        bow += 12*wind - 29*hit
        twist -= 13*wind
        nod += -14*wind + 15*hit
        turn = 13*wind + 11*breath
        arm,bend,spread = -12-52*wind-13*hit, -18-17*wind, -19-10*wind+44*hit
    elif mockery:
        bow += -22*wind+38*hit
        nod += -11*wind+9*tremor-12*hit
        twist += 17*wind-25*hit
        arm,bend,spread = 14*wind-50*hit, 6-16*wind, 21*wind-24*hit
        tilt += -11+17*hit
    bow += 29*start-24*hurt
    nod += 17*start-22*hurt
    if gait:
        # Keep the gaze steadier than the trunk while the hips change support.
        nod -= 3*weight
        turn -= .48*twist
        tilt -= 1.8*step
    roll = (3 if not tantrum else 6)*step+hurt*8
    stride = 31 if toy else 23 if not crawler else 11
    if state=='Reposition':
        stride *= -.69
    data = {'Root': ((20 if crawler else -84)*fall,0,(48 if crawler else 14)*fall),
            'Hips': (0,-.4*twist,-.5*roll),
            'Chest': (bow,twist,roll), 'Head': (nod,turn,tilt)}
    for side,key in ((1,'L'),(-1,'R')):
        foot = side*step
        lift = max(0,side*cos(2*pi*t))**2 if gait else 0
        knee = 44*crouch + lift*(16 if toy else 30)
        data['Leg'+key] = (-foot*stride-.58*knee,0,side*(3*wind+5*fall))
        data['Knee'+key] = (knee,0,0)
        swing = foot*(10 if whisper or mockery else 18)
        reach = 0
        if crawler:
            reach = side*(27*wind-29*hit) - 13*foot
        if tantrum:
            reach = side*(24*shiver + 11*wind - 12*hit)
        if toy:
            reach = 34*side*wind
        if whisper:
            reach = side*(8*wind-11*hit)
        if watcher:
            reach = side*(9*wind-8*hit)
        if mockery:
            reach = side*(13*wind-16*hit)
        data['Arm'+key] = (arm+swing+reach+22*hurt-38*fall,0,side*(spread+breath*3+13*fall))
        data['Elbow'+key] = (bend-9*lift-22*hurt,0,side*3*breath)
    return data


def layered_pose(name, state, t):
    # Offset secondary joints in phase, matching both ends at every clip boundary.
    data = pose(name, state, t)
    loop = state in ('Idle','Chase','Reposition')
    if not loop and state not in ('Telegraph','Attack','Recovery','Frenzy'):
        return data
    delay = dict(Whisper=.096, Watcher=.073, Crawler=.052, Toy=.105,
                 Tantrum=.086, Mockery=.091)[name]
    def shifted(offset):
        phase = (t-offset)%1 if loop else t-offset*sin(pi*t)
        return pose(name,state,phase)
    # Hips lead the shoulders. The head anticipates aim and trails recoil.
    data['Hips'] = shifted(-.38*delay)['Hips']
    data['Head'] = shifted(-delay if state=='Telegraph' else delay)['Head']
    for side,arm in enumerate(('L','R')):
        lead = .15 if side else .56
        data['Arm'+arm] = shifted(lead*delay)['Arm'+arm]
        data['Elbow'+arm] = shifted((lead+.67)*delay)['Elbow'+arm]
    return data


def animate(name,rig,mesh):
    clips = dict(Idle=24,Chase=18,Telegraph=18,Attack=12,Recovery=18,Hurt=9,Death=24,Spawn=16,Reposition=18)
    if name=='Tantrum':
        clips['Frenzy']=24
    scene = bpy.context.scene
    scene.render.fps=48
    coords = np.empty(len(mesh.data.vertices)*3,dtype='f')
    for state,frames in clips.items():
        frames *= 2
        ground = []
        act = bpy.data.actions.new(state)
        act.use_fake_user = True
        rig.animation_data.action = act
        for frame in range(frames+1):
            t = frame/frames
            for key,angles in layered_pose(name,state,t).items():
                bone = rig.pose.bones[key]
                bone.rotation_mode='XYZ'
                bone.rotation_euler=Euler(tuple(math.radians(a) for a in angles))
                bone.keyframe_insert('rotation_euler',frame=frame+1,group=key)
            # Ground the lowest boot or knuckle. Jump height comes from the game's actual attack clock.
            root = rig.pose.bones['Root']
            root.location=(0,0,0)
            root.keyframe_insert('location',frame=frame+1,group='Root')
            scene.frame_set(frame+1)
            deformed = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
            deformed.data.vertices.foreach_get('co',coords)
            ground.append(-.006-float(coords[2::3].min()))
        # Filter the brief corner when the lowest point swaps between boots.
        # Cyclic clips share identical support height across the seam.
        loop = state in ('Idle','Chase','Reposition')
        for frame,h in enumerate(ground):
            taps = [ground[i%frames if loop else max(0,min(i,frames))]
                    for i in range(frame-2,frame+3)]
            filtered = np.dot(taps,[1,4,6,4,1])/16
            root.location.y = max(h-.008,filtered) if loop or 0 < frame < frames else h
            root.keyframe_insert('location',frame=frame+1,group='Root')
    rig.animation_data.action=bpy.data.actions['Idle']
    scene.frame_set(1)


def export(name, intermediate):
    bpy.ops.wm.open_mainfile(filepath=str(intermediate))
    mesh = next(iter(bpy.context.scene.objects))
    rig = skeleton(name,mesh)
    animate(name,rig,mesh)
    bpy.ops.export_scene.fbx(filepath=str(target/(name+'.fbx')),
        object_types={'ARMATURE','MESH'}, axis_forward='-Z',axis_up='Y',
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False, use_mesh_modifiers=False,mesh_smooth_type='OFF',
        bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,bake_anim_step=1.0,bake_anim_simplify_factor=.02)


if __name__ == '__main__':
    (target/'Textures').mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        for name in sizes:
            path = Path(work)/(name+'.blend')
            prepare(name, path)
            export(name, path)
