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


def cycle(u, controls):
    """Periodic cubic B-spline. Match position, velocity and acceleration at the seam."""
    phase = (u % 1) * len(controls)
    index = int(phase)
    t = phase-index
    a, b, c, d = (controls[(index+i) % len(controls)] for i in (-1, 0, 1, 2))
    return (a*(1-t)**3 + b*(4-6*t*t+3*t**3) + c*(1+3*t+3*t*t-3*t**3) + d*t**3)/6


def step(u, run):
    # During stance the contact point moves back at the motor's authored speed.
    # After toe-off the heel overtakes the knee, then decelerates before landing.
    if run:
        # Twenty evenly spaced control points. The first four lose .129 m each
        # (2.58 m per cycle). Roll onto the toe, then tuck the heel for recovery.
        forward = cycle(u, (.250,.121,-.008,-.137,-.252, -.328,-.387,-.435,-.461,-.450,
                            -.410,-.352,-.268,-.165,-.044, .093,.224,.338,.397,.379))
        tilt = cycle(u, (-6,0,0,0,5, 19,38,53,62,64,
                         61,54,44,32,20, 10,1,-9,-15,-13))
        clearance = cycle(u, (0,0,0,0,0, 0,.006,.040,.109,.173,
                              .208,.208,.182,.148,.118, .093,.071,.058,.050,.026))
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
    drop = cos(2*a-(1.55 if run else .82))
    height = .779-.037*drop if run else .826-.025*drop
    lean = 15 if run else 6
    twist = (10.5 if run else 9)*cos(a-.28)
    pose.body((weight*(.025 if run else .034), height, -.054),
              (5 if run else 2, -(9.5 if run else 8)*pivot, 3.4*weight),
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
                 (-8+32*wave+2.7*sin(2*a-.52) if run else -4+20*wave)+side*1.6,
                 (3.2 if run else 0)+2.5*trailing,
                 61+9*trailing+2*side if run else 14+6*trailing,
                 11+8*wave if run else 4+5*wave, (10 if run else 6)-6*side*sin(a-.73))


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


def idle(pose, phase):
    """Two breaths of different depth, a listen and a glance at the floor."""
    a = phase * tau
    inhale = -.5*cos(2*a) + .5
    breath = inhale * (1 + .21*sin(a))
    settle = .5 - .5*cos(2*a-.55)
    weight = sin(a-.48) + .14*sin(2*a-.7)
    glance = curve(phase, (0,0), (.17,0), (.217,1), (.265,.9), (.337,0),
                   (.66,0), (.707,-.69), (.77,-.62), (.852,0), (1,0))
    listen = pulse(phase, .253, .068)
    down = pulse(phase, .737, .07)
    inspect = curve(phase, (0,0), (.624,0), (.668,.12), (.715,1),
                    (.752,.96), (.783,.86), (.842,.06), (.879,0), (1,0))
    turn = pulse(phase, .76, .027)
    sway = sin(a-.85)
    pose.body((.036*weight, .842+.013*breath-.007*cos(2*a-.92), -.055+.006*settle),
              (2, -3*weight, 2.8*weight),
              (6-3*breath, .8*weight+2*glance, -.85*weight),
              (9-5*breath+2*down, 3*sway+5*glance, -2.6*sway),
              (10-3*settle+11*down, 3*sway+12*glance, -2*sway+3*listen),
              (6-3.5*settle+22*down-4*listen, 2*sway+22*glance, -1.6*sway+5*listen-3*down))
    for side in (-1, 1):
        # Both ankles stay in the same place as the weight shifts between the feet.
        pose.leg(side, (side*.154, .134, -.063+.035*side), 0, 3)
        trail = sin(a-1.08+side*.22)
        lift = inspect if side < 0 else 0
        pose.arm(side, 3.5*breath+side*1.1*weight+1.6*listen+4*lift,
                 3.1-2.8*breath+side*glance+8*lift, -4+2.6*side*trail+2*settle+29*lift,
                 1.8*breath+side*1.2*sway+3*lift, 7+side*2+3.4*settle+5*listen+76*lift,
                 4+2.2*side*trail+14*lift, 4+side*3*sin(2*a-1.15)-5*down)
        if side < 0:
            # Supinate along the forearm while the shoulder is already settling.
            pose.delta['Hand_L'] = mul(pose.delta['Hand_L'], axis_q(1, -56*lift+24*turn))


def hurt(pose, t, source):
    """Impulse away from the contact, protective curl and a trailing release."""
    side = {'Left': -1, 'Right': 1}.get(source, 0)
    front = {'Front': 1, 'Back': -1}.get(source, 0)
    twist = side if side else (.53 if front > 0 else -.42)
    hit = curve(t, (0,0), (.033,.49), (.083,1), (.145,.68), (.255,0))
    lag = curve(t, (0,0), (.048,.32), (.113,1), (.21,.41), (.305,0))
    guard = pulse(t, .233, .105)
    exhale = pulse(t, .345, .122)
    recover = pulse(t, .508, .105)
    pitch = -front*19*hit+17*guard+6*exhale-3*recover
    roll = twist*(18*hit+6*guard-3*recover)
    turn = twist*(-15*hit+9*guard+2*exhale)
    pose.body((0,.87,-.054), (0,0,0),
              (.56*pitch, .48*turn, .55*roll),
              (pitch, turn, roll),
              (.6*pitch-6*front*lag+6*guard, .72*turn, .58*roll+9*twist*lag),
              (.45*pitch-12*front*lag+11*guard+6*exhale,
               twist*(-18*lag+8*guard), twist*(21*lag+4*guard-2*recover)))
    for arm in (-1, 1):
        near = .5*(1+arm*twist)
        catch = pulse(t, .246+.031*arm*twist, .116)
        release = pulse(t, .432+.026*arm*twist, .105)
        pose.arm(arm, (5+7*near)*hit+5*guard, -7*front*hit+10*guard,
                 14*front*lag-8*lag*(1-near)+(5+7*near)*catch-6*release,
                 (5+11*(1-near))*lag-3*catch+3*release,
                 13*lag+(22+25*near)*catch+12*release, 5*lag+(14+20*near)*catch,
                 14*lag-12*catch+7*release)
