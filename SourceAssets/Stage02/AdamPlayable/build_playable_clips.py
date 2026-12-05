"""Generate gameplay-only Idle/Scream keyframes without changing paths or original clips."""
from bisect import bisect_right
from math import cos, exp, pi, radians, sin, sqrt
from pathlib import Path
import re

BASE = Path('Assets/_Game/Art/Animations/YoungMan')
NEW = BASE.parent / 'AdamPlayable'
IDS = {'Idle': '53a1274e7fab54ddabc1ce7535913666',
       'Scream': 'a2bb987a74af5f5dbbe54aedab67b6e5'}
CONTROLLER = '239da03df4165c3a86f57eccc46be2a7'
TARGETS = {
    'Idle': ('Spine', 'Chest', 'Neck', 'Head', 'Clavicle_R', 'Clavicle_L'),
    'Scream': ('Spine', 'Chest', 'Neck', 'Head', 'Clavicle_R', 'Clavicle_L',
               'UpperArm_R', 'UpperArm_L', 'Forearm_R', 'Forearm_L'),
}
WXYZ = 'xyzw'
VEC = r'([\-+0-9.eE]+)'


def norm(q):
    d = sqrt(sum(x*x for x in q))
    return tuple(x/d for x in q)


def mul(a,b):
    x,y,z,w=a
    u,v,s,t=b
    return (w*u+x*t+y*s-z*v,w*v-x*s+y*t+z*u,w*s+x*v-y*u+z*t,w*t-x*u-y*v-z*s)


def axis_q(axis, deg):
    a = radians(deg)*.5
    return tuple(sin(a) if k == axis else 0. for k in range(3)) + (cos(a),)


def pulse(t, center, width):
    return exp(-((t-center)/width)**2)


def correction(clip, name, t, duration):
    s=t/duration
    if clip=='Idle':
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

    breath=pulse(s,.104,.063)
    snap=pulse(s,.233,.070)
    strain=pulse(s,.355,.14)
    ease=pulse(s,.55,.13)
    # Aim silhouette: coil shoulders/head before release, two distinct torso beats,
    # then settle without moving the lower body or touching the attack frame.
    mask=min(1.,s/.06,(1.-s)/.10)
    detail={
        'Spine':(-2.2*breath+2.6*snap+1.6*strain,0,0),
        'Chest':(-3.5*breath+4.4*snap+2.5*strain-1.6*ease,0,-1.8*strain),
        'Neck':(3.0*breath-5.0*snap-1.9*strain+1.3*ease,0,0),
        'Head':(4.0*breath-7.5*snap+2.2*ease,-1.5*strain,.7*strain),
        'Clavicle_R':(.6*breath,-1.0*snap,4.0*breath-2.0*strain),
        'Clavicle_L':(.6*breath,1.0*snap,-4.0*breath+2.0*strain),
        'UpperArm_R':(-2.4*breath+2.1*snap,-1.4*strain,1.1*strain),
        'UpperArm_L':(-2.4*breath+2.1*snap,1.4*strain,-1.1*strain),
        'Forearm_R':(-1.6*breath,0,-2.1*strain),
        'Forearm_L':(-1.6*breath,0,2.1*strain),
    }
    return tuple(v*mask for v in detail[name])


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


def remake(block,clip,name,duration):
    old=old_curve(block)
    times=sorted({k[0] for k in old}|{duration*i/45 for i in range(46)})
    keys=[]
    for t in times:
        p=evaluate(old,t)
        adjust=correction(clip,name,t,duration)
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


def main():
    NEW.mkdir(parents=True,exist_ok=True)
    controller=(BASE/'Hero.controller').read_text()
    for name,guid in IDS.items():
        p=BASE/(name+'.anim')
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
            blocks[i]=remake(b,name,target,dur)
        assert available==set(TARGETS[name]),(name,available)
        output=text[:first]+'\n  - curve:'.join(blocks)+text[last:]
        (NEW/(name+'.anim')).write_text(clean(output))
        meta=p.with_suffix('.anim.meta').read_text()
        old_guid=re.search(r'guid: ([a-f0-9]{32})',meta).group(1)
        assert old_guid in controller
        controller=controller.replace(old_guid,guid)
        (NEW/(name+'.anim.meta')).write_text(clean(meta.replace(old_guid,guid)))
        print(f'{name}: {len(available)} joints refined, unchanged {dur:.3f}s timeline')
    (NEW/'AdamPlayable.controller').write_text(clean(controller.replace('  m_Name: Hero\n','  m_Name: AdamPlayable\n')))
    meta=(BASE/'Hero.controller.meta').read_text().replace('529325c6950f66a4084d2c63213271be',CONTROLLER)
    (NEW/'AdamPlayable.controller.meta').write_text(clean(meta))
    NEW.with_suffix('.meta').write_text('fileFormatVersion: 2\nguid: 36ebace7462855819666126465ac8740\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')


if __name__=='__main__':main()
