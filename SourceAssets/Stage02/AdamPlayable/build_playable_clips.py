"""Bake Adam's gameplay-only clips without modifying the shared cinematic controller."""
from bisect import bisect_right
from math import cos, pi, sin
from adam_motion import Pose, axis_q, death, dot, locomotion, mul, norm, scale, scream
from pathlib import Path
import re

BASE = Path('Assets/_Game/Art/Animations/YoungMan')
NEW = BASE.parent / 'AdamPlayable'
IDS = {'Walk': '1a33480c87b14f0bafbb5ea42b97c7c5',
       'Run': '6e0e63dace77470b932232c0d663840f',
       'Death': '7808bf22148e4b40b1825f7b8fb89850',
       'Idle': '53a1274e7fab54ddabc1ce7535913666',
       'Scream': 'a2bb987a74af5f5dbbe54aedab67b6e5'}
CONTROLLER = '239da03df4165c3a86f57eccc46be2a7'
TARGETS = {
    'Idle': ('Spine', 'Chest', 'Neck', 'Head', 'Clavicle_R', 'Clavicle_L'),
}
WXYZ = 'xyzw'
VEC = r'([\-+0-9.eE]+)'


def breathing(name, t, duration):
    s=t/duration
    b=sin(2*pi*s)
    m=.5-.5*cos(2*pi*s)
    return {
        'Spine': (-.8*b,0,-.8*m),
        'Chest': (2.1*b,.75*m,1.0*m),
        'Neck': (-1.9*b,-.45*m,-.5*m),
        'Head': (.65*b,2.4*sin(2*pi*s+.45)-2.4*sin(.45),1.1*m),
        'Clavicle_R': (.85*b,.22*m,-.65*b),
        'Clavicle_L': (.91*b,-.38*m,.57*b),
    }[name]


def extract(v, label):
    pattern = r'        '+label+r': \{'+', '.join(k+': '+VEC for k in WXYZ)+r'\}'
    return tuple(float(x) for x in re.search(pattern,v).groups())


def old_curve(block):
    output=[]
    for part in block.split('      - serializedVersion: 3\n')[1:]:
        time=float(re.search(r'^        time: '+VEC,part,re.M).group(1))
        output.append((time, extract(part,'value'),extract(part,'inSlope'),extract(part,'outSlope')))
    return output


def evaluate(keys,t):
    idx=bisect_right([k[0] for k in keys],t)-1
    if idx<0:return norm(keys[0][1])
    if idx>=len(keys)-1:return norm(keys[-1][1])
    t0,a,_,s0=keys[idx]
    t1,b,s1,_=keys[idx+1]
    d=t1-t0
    u=(t-t0)/d
    u2,u3=u*u,u*u*u
    return norm(tuple((2*u3-3*u2+1)*v +(u3-2*u2+u)*d*v0 +(3*u2-2*u3)*w +(u3-u2)*d*w1
                      for v,w,v0,w1 in zip(a,b,s0,s1)))


def formatted(values):
    return '{'+', '.join(k+': '+format(v,'.9g') for k,v in zip(WXYZ,values))+'}'


def remake(block,name,duration):
    old=old_curve(block)
    times=sorted({k[0] for k in old}|{duration*i/45 for i in range(46)})
    keys=[]
    for t in times:
        p=evaluate(old,t)
        adjust=breathing(name,t,duration)
        for k,angle in enumerate(adjust):
            p=mul(p,axis_q(k,angle))
        if keys and sum(a*b for a,b in zip(p,keys[-1]))<0:
            p=tuple(-v for v in p)
        keys.append(p)
    new = block[:block.index('      - serializedVersion: 3\n')]
    wz=formatted((0.,)*4)
    for i,(t,p) in enumerate(zip(times,keys)):
        prev=max(0,i-1);nxt=min(len(keys)-1,i+1)
        slope=tuple((a-b)/(times[nxt]-times[prev]) for a,b in zip(keys[nxt],keys[prev]))
        new+=f'''      - serializedVersion: 3
        time: {t:.9g}
        value: {formatted(p)}
        inSlope: {formatted(slope)}
        outSlope: {formatted(slope)}
        tangentMode: 0
        weightedMode: 0
        inWeight: {wz}
        outWeight: {wz}
'''
    return new+block[block.index('      m_PreInfinity:'):]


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
    frames = {'Run':43, 'Walk':60, 'Death':60, 'Scream':60}[name]
    loop = name in ('Walk','Run')
    poses = []
    for frame in range(frames+1):
        pose = Pose(rest)
        if loop:
            locomotion(pose, frame/frames, name=='Run')
        elif name=='Death':
            death(pose, frame/60)
        else:
            scream(pose, frame/60)
        poses.append(pose)
    rotations = []
    for bone in poses[0].delta:
        if bone=='Root' or name=='Scream' and bone=='Pelvis':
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
        rotations.append(motion_curve(path, keys, 60, loop))
    # Keep root motion, sockets, facial shapes and mutation channels outside these takes.
    template = (BASE/('Walk.anim' if loop else 'Death.anim')).read_text()
    header = template[:template.index('  m_RotationCurves:')]
    header = re.sub('  m_Name: .*', '  m_Name: '+name, header)
    trailer = template[template.index('  m_WrapMode:'):]
    trailer = re.sub('    m_StopTime: .*', f'    m_StopTime: {frames/60:.9g}', trailer)
    position = (' []\n' if name=='Scream' else '\n'+motion_curve(
        'Hero_Rig/Root/Pelvis', [p.position for p in poses], 60, loop))
    return (header+'  m_RotationCurves:\n'+''.join(rotations)
            +'  m_CompressedRotationCurves: []\n  m_EulerCurves: []\n  m_PositionCurves:'
            +position+'  m_ScaleCurves: []\n  m_FloatCurves: []\n  m_PPtrCurves: []\n'
            +'  m_SampleRate: 60\n'+trailer)


def main():
    NEW.mkdir(parents=True,exist_ok=True)
    controller=(BASE/'Hero.controller').read_text()
    for name,guid in IDS.items():
        p=BASE/(name+'.anim')
        if name=="Idle":
            text=p.read_text()
            assert 'm_EditorCurves: []' in text and 'm_EulerEditorCurves: []' in text
            first=text.index('  m_RotationCurves:\n')+len('  m_RotationCurves:')
            last=text.index('\n  m_CompressedRotationCurves:',first)
            blocks=text[first:last].split('\n  - curve:')
            dur=float(re.search(r'    m_StopTime: '+VEC,text).group(1))
            available=set()
            for i,b in enumerate(blocks[1:],1):
                target=re.search(r'    path: (.*)',b).group(1).split('/')[-1]
                if target not in TARGETS[name]:
                    continue
                available.add(target)
                blocks[i]=remake(b,target,dur)
            assert available==set(TARGETS[name]),(name,available)
            output=text[:first]+'\n  - curve:'.join(blocks)+text[last:]
        else:
            output=bake(name)
        (NEW/(name+'.anim')).write_text(clean(output))
        meta=p.with_suffix('.anim.meta').read_text()
        old_guid=re.search(r'guid: ([a-f0-9]{32})',meta).group(1)
        assert old_guid in controller
        controller=controller.replace(old_guid,guid)
        (NEW/(name+'.anim.meta')).write_text(clean(meta.replace(old_guid,guid)))
        print(f'{name}: {len(output)} bytes')
    (NEW/'AdamPlayable.controller').write_text(clean(controller.replace('  m_Name: Hero\n','  m_Name: AdamPlayable\n')))
    meta=(BASE/'Hero.controller.meta').read_text().replace('529325c6950f66a4084d2c63213271be',CONTROLLER)
    (NEW/'AdamPlayable.controller.meta').write_text(clean(meta))
    NEW.with_suffix('.meta').write_text('fileFormatVersion: 2\nguid: 36ebace7462855819666126465ac8740\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')


if __name__=='__main__':main()
