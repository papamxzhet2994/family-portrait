"""Author Adam's gameplay takes in Unity coordinates (+Z forward, metres).
The shared YoungMan Death take starts in the unposed FBX bind pose.
"""
from math import cos, exp, radians, sin, sqrt, tau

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


def add(a, b):
    return tuple(x+y for x, y in zip(a, b))


def sub(a, b):
    return tuple(x-y for x, y in zip(a, b))


def scale(a, k):
    return tuple(x*k for x in a)


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def length(a):
    return sqrt(dot(a, a))


def inverse(q):
    return (-q[0], -q[1], -q[2], q[3])


def rotate(q, v):
    return mul(mul(q, (*v, 0.)), inverse(q))[:3]


def angles(pitch=0., yaw=0., roll=0.):
    return mul(axis_q(1, yaw), mul(axis_q(2, roll), axis_q(0, pitch)))


def align(a, b):
    x, y, z = a
    u, v, w = b
    return norm((y*w-z*v, z*u-x*w, x*v-y*u, dot(a, b)+length(a)*length(b)))


def curve(t, *keys):
    """Cubic Hermite in seconds. Zero tangent at a hold or extremum."""
    if t <= keys[0][0]:
        return keys[0][1]
    if t >= keys[-1][0]:
        return keys[-1][1]

    def slope(i):
        if len(keys[i]) == 3:
            return keys[i][2]
        if i == 0 or i == len(keys)-1:
            return 0.
        a, b = keys[i-1][:2]
        c, d = keys[i][:2]
        e, f = keys[i+1][:2]
        m, n = (d-b)/(c-a), (f-d)/(e-c)
        return 2*m*n/(m+n) if m*n > 0 else 0.

    j = next(i for i, key in enumerate(keys) if key[0] > t)
    a, b = keys[j-1][:2]
    c, d = keys[j][:2]
    u = (t-a)/(c-a)
    return (b+(d-b)*u*u*(3-2*u)
            + u*(1-u)*(c-a)*((1-u)*slope(j-1)-u*slope(j)))


class Pose:
    """World-space rotations relative to rest, converted to parent space at bake time."""
    def __init__(self, rest):
        self.rest = rest
        self.delta = {'Root': angles()}

    def body(self, position, pelvis, spine, chest, neck, head):
        self.position = position
        for name, triple in zip(('Pelvis', 'Spine', 'Chest', 'Neck', 'Head'),
                                (pelvis, spine, chest, neck, head)):
            self.delta[name] = angles(*triple)

    def arm(self, side, lift, reach, swing, spread, bend, sweep, wrist):
        suffix = '_R' if side == 1 else '_L'
        shoulder = angles(0, -side*reach, side*lift)
        self.delta['Clavicle'+suffix] = mul(self.delta['Chest'], shoulder)
        self.delta['UpperArm'+suffix] = angles(-swing, -side*sweep, side*spread)
        self.delta['Forearm'+suffix] = angles(-swing-bend, -side*sweep, side*(spread-6))
        self.delta['Hand'+suffix] = angles(-swing-bend+wrist, -side*(sweep+6), side*(spread-3))

    def leg(self, side, ankle, pitch, turn, splay=.12, roll=0, knee_up=0):
        """Two bone solve with an outward pole; never overextend or pop through straight."""
        suffix = '_R' if side == 1 else '_L'
        hip = add(self.position, rotate(self.delta['Pelvis'], (side*.115, -.013, -.009)))
        line = sub(ankle, hip)
        distance = length(line)
        direction = scale(line, 1/distance)
        pole = (side*splay, knee_up, 1-knee_up)
        bend = sub(pole, scale(direction, dot(direction, pole)))
        upper = (side*.011, -.342, .075)
        lower = (side*.035, -.379, -.075)
        a, b = length(upper), length(lower)
        d = min(a+b-.002, distance)
        along = (a*a-b*b+d*d)/(2*d)
        thigh = add(scale(direction, along), scale(bend, sqrt(a*a-along*along)/length(bend)))
        shin = sub(scale(direction, d), thigh)
        self.delta['Thigh'+suffix] = align(upper, thigh)
        self.delta['Shin'+suffix] = align(lower, shin)
        self.delta['Foot'+suffix] = angles(pitch, side*turn, side*roll)

    def local(self, name):
        parent, bind = self.rest[name]
        world = mul(self.delta[name], bind)
        return norm(mul(inverse(mul(self.delta[parent], self.rest[parent][1])), world))


def sole(pitch):
    # Ankle height at heel, midsole and toe contact on Adam's rebuilt shoes.
    return curve(pitch, (-40,.178), (-25,.166), (-14,.151), (-8,.141), (0,.129),
                 (10,.152), (20,.178), (30,.203), (40,.223), (50,.237),
                 (60,.244), (70,.244), (80,.236), (90,.221)) + .005


def step(u, run):
    # During stance the contact point moves back at the motor's authored speed.
    # After toe-off the heel overtakes the knee, then decelerates before landing.
    if run:
        tilt = curve(u, (0,-8), (.065,0), (.17,0), (.32,45), (.445,65),
                     (.65,36), (.81,4), (.93,-13), (1,-8))
        clearance = curve(u, (0,0), (.30,0), (.40,.100), (.51,.205),
                          (.68,.130), (.83,.072), (.95,.022), (1,0))
        forward = curve(u, (0,.311,-2.58), (.18,-.153,-2.58), (.32,-.365,-1.16),
                        (.412,-.432), (.56,-.323), (.755,.127), (.913,.426), (1,.311,-2.58))
    else:
        tilt = curve(u, (0,-12), (.085,0), (.385,0), (.56,29), (.641,39),
                     (.79,15), (.95,-15), (1,-12))
        clearance = curve(u, (0,0), (.555,0), (.695,.072), (.836,.049),
                          (.95,.018), (1,0))
        forward = curve(u, (0,.308,-1.25), (.39,-.1795,-1.25), (.56,-.303,-.65),
                        (.608,-.318), (.78,-.038), (.945,.343), (1,.308,-1.25))
    return forward, sole(tilt)+clearance, tilt


def locomotion(pose, phase, run):
    a = phase*tau
    weight = sin(a+.18)
    pivot = cos(a-.14)
    drop = cos(2*a-(1.85 if run else .82))
    height = .777-.057*drop if run else .826-.025*drop
    lean = 14 if run else 6
    twist = (13 if run else 9)*cos(a-.28)
    pose.body((weight*(.021 if run else .034), height, -.054),
              (5 if run else 2, -(11 if run else 8)*pivot, 3.4*weight),
              (lean*.67+1.6*drop, 1.8*pivot, -1.6*weight),
              (lean+1.7*cos(2*a-1.6), twist, -3.1*weight),
              (lean+2.6*cos(2*a-1.9), .52*twist, -2.2*sin(a-.15)),
              (2.5+1.5*cos(2*a-2.2), .18*twist, -1.7*sin(a-.4)))
    for side in (-1, 1):
        u = (phase+(.5 if side < 0 else 0)) % 1
        z, y, angle = step(u, run)
        x = (.113 if run else .127)+.015*sin(tau*u-.2)**2
        pose.leg(side, (side*x, y, z-.054), angle, 1 if run else 3)
        # Both hands trail the shoulder reversal. A slight asymmetry avoids marching.
        wave = -side*cos(a-.26+.045*side)
        trailing = -side*cos(a-.61)
        pose.arm(side, 2.8+1.6*wave, 4*wave,
                 (-10+34*wave if run else -4+20*wave)+side*1.6,
                 (5 if run else 0)+2.5*trailing,
                 56+12*trailing if run else 14+6*trailing,
                 12+7*wave if run else 4+5*wave, 6-7*side*sin(a-.57))


def scream(pose, t):
    # Short intake, the voice breaks through, then chest and wrists recoil in sequence.
    intake = pulse(t, .062, .043)
    thrust = pulse(t, .170, .069)
    breath = pulse(t, .238, .126)
    recoil = pulse(t, .350, .086)
    settle = pulse(t, .49, .136)
    force = .65*thrust+.55*breath
    twist = -4*intake+6*force-2*recoil
    pose.body((0,.87,-.054), (0,0,0),
              (-4*intake+12*force-4*recoil, twist*.47, -1.3*force),
              (-7*intake+23*force-7*recoil+3*settle, twist, -3*force),
              (2*intake+9*force-9*recoil+5*settle, .45*twist, -3.2*force),
              (9*intake-9*force-6*recoil+6*settle, -twist*.22, -4.5*force))
    for side in (-1, 1):
        cast = pulse(t, .208+side*.014, .102)
        trail = pulse(t, .258+side*.013, .105)
        pose.arm(side, 10*intake+7*force-3*recoil, 7*intake-13*force,
                 12*intake-(36+side*7)*cast+8*settle, 3*intake+(18+side*4)*cast,
                 25*intake+(12-side*7)*cast+21*recoil, 13*intake-6*cast,
                 -7*intake+14*trail-9*recoil)


def death(pose, t):
    # Buckle at the knees. Hips take the first impact, then the back, then the head.
    def at(*keys):
        return curve(t, *keys)

    fall = at((0,0), (.135,.03), (.30,.29), (.46,1))
    back = at((0,0), (.23,0), (.46,.36), (.633,1), (.68,.963), (.78,1))
    slack = at((.475,0), (.85,1))
    shock = pulse(t,.112,.063)
    fold = pulse(t,.335,.106)
    rise = pulse(t,.491,.032)
    height = at((0,.865), (.12,.837), (.235,.734), (.35,.48), (.451,.183),
                (.493,.213), (.563,.176), (.735,.169), (.98,.169))
    z = at((0,-.054), (.12,-.092), (.27,-.119), (.451,-.286), (.66,-.317), (.96,-.333))
    head = at((0,0), (.108,-18), (.274,16), (.408,0), (.54,-41),
              (.595,-70), (.628,-78), (.69,-94), (.738,-82), (.83,-94), (.98,-95))
    rest = at((.64,0), (.76,1))
    pose.body((.036*shock+.063*fall-.028*back, height, z),
              (-5*shock-53*fall-29*back-15*fold, 8*shock-7*fall, -5*fold+4*slack),
              (-10*shock+7*fold-7*fall-81*back-4*rest+2.5*pulse(t,.612,.048), -8*shock+6*fold, 6*fold+2*back),
              (-14*shock+14*fold-92*back-3*rest+3.4*pulse(t,.612,.042)+6*rise, -11*shock+10*fold-6*back, 9*fold-2*back),
              (-17*shock+23*fold-90*back-11*rest+7*pulse(t,.61,.038)+2.5*pulse(t,.77,.038)+7*rise, -6*shock+6*fold-5*back, 6*fold+10*slack),
              (head, -9*shock+5*fold-4*back, 6*fold+15*slack))
    slide = at((0,0), (.121,0), (.25,.44), (.448,.83), (.627,1))
    knees = at((.11,0), (.44,1))
    for side in (-1, 1):
        right = side > 0
        tilt = (-26 if right else -9)*slide+(10 if right else 5)*slack
        turn = (7 if right else 2)*slide+(31 if right else 16)*slack
        y = sole(tilt)+(.076 if right else .002)*pulse(t,.252,.07)
        x = .161+(.106 if right else .172)*slide+.032*slack
        foot = -.063+(.415 if right else .216)*slide+.041*slack
        pose.leg(side, (side*x,y,foot), tilt, turn, .12+(.12 if right else .5)*knees,
                 0, knees)
        # One arm tries to catch the fall. The opposite forearm folds across the ribs.
        reach = pulse(t,.375 if right else .32,.131)
        flop = at((.37,0), (.565,.7), (.684,1), (.742,.938), (.886,1))
        if right:
            swing = -17*shock-26*reach+82*flop-1.6*rest+3.5*pulse(t,.773,.052)+10*pulse(t,.566,.070)
            spread = 12*shock+36*reach
            flex = 22*shock+9*reach-8*flop
            sweep = -14*reach-39*flop
        else:
            swing = -7*shock+22*reach+103*flop+10*pulse(t,.578,.085)+5*pulse(t,.764,.068)
            spread = 8*shock+7*reach
            flex = 38*shock+52*reach+13*flop
            sweep = 22*reach-21*flop
        pose.arm(side, 8*shock+7*reach-4*slack, -8*shock+9*reach, swing, spread,
                 flex, sweep, 9*reach-11*pulse(t,.71,.082)+5*slack)

        if not right:
            pose.delta['Forearm_L'] = angles(-swing-flex, sweep+91*flop, -spread+6)
            pose.delta['Hand_L'] = angles(-swing-flex+23*slack, sweep+110*flop, -spread+2)
