"""Bake Adam's gameplay-only clips without modifying the shared cinematic controller."""
from adam_motion import Pose, death, dot, hurt, idle, locomotion, mul, norm, scale, scream
from pathlib import Path
import re

BASE = Path('Assets/_Game/Art/Animations/YoungMan')
NEW = BASE.parent / 'AdamPlayable'
TAKES = ('Walk', 'Run', 'Death', 'Idle', 'Scream')
HITS = ('Front', 'Back', 'Left', 'Right')
WXYZ = 'xyzw'
VEC = r'([\-+0-9.eE]+)'


def extract(v, label):
    pattern = r'        '+label+r': \{'+', '.join(k+': '+VEC for k in WXYZ)+r'\}'
    return tuple(float(x) for x in re.search(pattern,v).groups())


def formatted(values):
    return '{'+', '.join(k+': '+format(v,'.9g') for k,v in zip(WXYZ,values))+'}'


def clean(s):
    return '\n'.join(line.rstrip() for line in s.splitlines())+'\n'


def rest_pose():
    blocks = (BASE/'Death.anim').read_text().split('  m_CompressedRotationCurves:')[0]
    rest = {}
    for block in blocks.split('\n  - curve:')[1:]:
        path = re.search(r'    path: (.*)', block).group(1).split('/')
        parent = path[-2] if len(path)>1 else None
        rotation = norm(extract(block,'value'))
        rest[path[-1]] = parent, mul(rest[parent][1],rotation) if parent else rotation
    return rest


def motion_curve(path, values, rate, loop):
    size = len(values[0])
    last = len(values)-1
    zero = formatted((0.,)*size)
    chunks = ["""  - curve:
      serializedVersion: 2
      m_Curve:
"""]
    for i, value in enumerate(values):
        a, b = max(0,i-1), min(last,i+1)
        if loop and i in (0,last):
            a, b = last-1, 1
        tangent = formatted(tuple((v-u)*rate*.5 for u,v in zip(values[a],values[b])))
        chunks.append(f"""      - serializedVersion: 3
        time: {i/rate:.9g}
        value: {formatted(value)}
        inSlope: {tangent}
        outSlope: {tangent}
        tangentMode: 0
        weightedMode: 0
        inWeight: {zero}
        outWeight: {zero}
""")
    chunks.append(f"""      m_PreInfinity: 2
      m_PostInfinity: 2
      m_RotationOrder: 4
    path: {path}
""")
    return ''.join(chunks)


def bake(name):
    rest = rest_pose()
    hit = name.startswith('Hurt')
    upper = hit or name == 'Scream'
    # Slow idle motion can use sparse cubic keys on the same 60 Hz timeline.
    rate = 20 if name == 'Idle' else 60
    frames = 39 if hit else {'Run':43, 'Walk':60, 'Death':60, 'Scream':60, 'Idle':168}[name]
    loop = name in ('Walk','Run','Idle')
    poses = []
    for frame in range(frames+1):
        pose = Pose(rest)
        if name == 'Idle':
            idle(pose, frame/frames)
        elif hit:
            hurt(pose, frame/rate, name[4:])
        elif loop:
            locomotion(pose, frame/frames, name=='Run')
        elif name=='Death':
            death(pose, frame/60)
        else:
            scream(pose, frame/60)
        poses.append(pose)
    rotations = []
    for bone in poses[0].delta:
        if bone=='Root' or upper and bone=='Pelvis':
            continue
        path = bone
        parent = rest[bone][0]
        while parent:
            path = parent+'/'+path
            parent = rest[parent][0]
        keys = []
        for pose in poses:
            q = pose.local(bone)
            if keys and dot(q,keys[-1])<0:
                q = scale(q,-1)
            keys.append(q)
        rotations.append(motion_curve(path, keys, rate, loop))
    # Keep root motion, sockets, facial shapes and mutation channels outside these takes.
    template = (BASE/('Walk.anim' if loop else 'Death.anim')).read_text()
    header = template[:template.index('  m_RotationCurves:')]
    header = re.sub('  m_Name: .*', '  m_Name: '+name, header)
    trailer = template[template.index('  m_WrapMode:'):]
    trailer = re.sub('    m_StopTime: .*', f'    m_StopTime: {frames/rate:.9g}', trailer)
    position = (' []\n' if upper else '\n'+motion_curve(
        'Hero_Rig/Root/Pelvis', [p.position for p in poses], rate, loop))
    return (header+'  m_RotationCurves:\n'+''.join(rotations)
            +'  m_CompressedRotationCurves: []\n  m_EulerCurves: []\n  m_PositionCurves:'
            +position+'  m_ScaleCurves: []\n  m_FloatCurves: []\n  m_PPtrCurves: []\n'
            +'  m_SampleRate: 60\n'+trailer)


def main():
    NEW.mkdir(parents=True,exist_ok=True)
    # Keep the Animator graph editable in Unity and preserve existing GUIDs.
    controller = (NEW/'AdamPlayable.controller').read_text()
    for name in (*TAKES, *('Hurt'+side for side in HITS)):
        path = NEW/(name+'.anim')
        meta = path.with_suffix('.anim.meta').read_text()
        guid = re.search(r'guid: ([a-f0-9]{32})',meta).group(1)
        assert guid in controller, f'{name} is missing from the gameplay controller'
        output = clean(bake(name))
        path.write_text(output)
        print(f'{name}: {len(output)} bytes')


if __name__ == '__main__':
    main()
