"""Static architectural finishes, independent of doors, collisions and run RNG."""
import math
import random


def gym_details(mesh, wide):
    """Local wear and a caged work light for the two normal gym sizes."""
    rng = random.Random(729)
    paint = mesh.by_material['courtPaint']
    # Each original stripe or arc chord is a box. Split along its longer
    # edge, leaving irregular gaps and narrowing the surviving paint.
    tops = [face for face in paint if face[0][4] > .99]
    assert len(tops)*6 == len(paint)
    paint.clear()
    for top in tops:
        x, y, z = (sum(p[k] for p in top)/4 for k in range(3))
        edges = [(p[0]-top[0][0],p[2]-top[0][2]) for p in (top[1],top[-1])]
        short, (dx,dz) = sorted(edges,key=lambda v: math.hypot(*v))
        length, width = math.hypot(dx,dz), math.hypot(*short)
        dx /= length
        dz /= length
        yaw = -math.degrees(math.atan2(dz,dx))
        t = rng.uniform(0,.084)
        while length-t > .035:
            piece = min(length-t,rng.uniform(.09,.54))
            u = t + piece*.5 - length*.5
            wear = rng.uniform(.32,.96)
            bias = width*(1-wear)*rng.uniform(-.45,.45)
            mesh.box('courtPaint',x+u*dx-bias*dz,y-.006,z+u*dz+bias*dx,
                     piece,.012,width*wear,yaw)
            t += piece + rng.uniform(.005,.15)

    # A bent steel bracket, flared reflector and amber glass inside a guard.
    # Follow the existing light ray from the wall towards the mat / bench.
    x,y,z = (-7.92,1.66,6.74) if wide else (-7.06,1.44,-3.31)
    mount = (x,y+.48,7.36) if wide else (-7.72,y+.48,z)
    mesh.tube('metal',mount,(x,y+.48,z),.035)
    mesh.tube('metal',(x,y+.48,z),(x,y+.17,z),.039)
    mesh.tube('metal',(x,y+.25,z),(x,y+.125,z),.085,16,.255)
    mesh.cylinder('enamel',x,y+.12,z,.263,.028,16)
    mesh.cylinder('gymBulb',x,y,z,.171,.224,16)
    mesh.cylinder('metal',x,y-.125,z,.195,.022,16)
    for i in range(8):
        a = i*math.tau/8
        mesh.cylinder('metal',x+.184*math.cos(a),y,z+.184*math.sin(a),.009,.24,6)

# Profiles separate the room's use from its presentation. Lights stay static,
# shadowless, and exactly two per room, including the deliberately uneven hall.
PROFILES = {
    "corridor": ("mint", "lino", ((.71,.89,.82), (.66,.81,.94)), (2.24,2.14)),
    "class": ("mint", "lino", ((.81,.92,.78), (.72,.86,.82)), (2.30,2.07)),
    "lab": ("blue", "labTile", ((.65,.83,.97), (.70,.88,.92)), (2.38,2.20)),
    "wash": ("blue", "floorTile", ((.74,.90,.96), (.80,.94,.88)), (2.34,2.28)),
    "meal": ("mint", "mealTile", ((.83,.93,.74), (.83,.90,.71)), (2.42,2.11)),
    "sport": ("blue", "gym", ((.72,.87,.96), (.70,.87,.89)), (2.35,2.22)),
    "stage": ("rustRed", "stageWood", ((.90,.92,.75), (.67,.80,.93)), (2.39,1.96)),
    "paper": ("varnish", "stageWood", ((.86,.94,.75), (.77,.88,.78)), (2.35,2.05)),
    "service": ("metal", "lino", ((.70,.86,.80), (.65,.79,.92)), (2.18,2.13)),
}
FAMILIES = {
    "corridor": ("vestibule", "long-corridor", "returning-corridor", "glass-corridor", "back-stairs", "cloakroom"),
    "class": ("classroom", "two-blackboards", "biology", "staff-room"),
    "lab": ("computer-lab", "chemistry"),
    "wash": ("medical", "toilets"),
    "meal": ("canteen", "counter"),
    "sport": ("gym", "gym-trial"),
    "stage": ("assembly-hall",),
    "paper": ("reading-room", "locked-library", "yearbook", "principal", "mirror"),
    "service": ("workshop", "service-closet", "janitor-annex", "records-cage", "supply-trunk"),
}
ROOM_PROFILE = {name: profile for profile, rooms in FAMILIES.items() for name in rooms}


def quad(mesh, mat, x,z,w,d, height=.036, thickness=.018):
    # The Unity player drops completely flat floor submeshes in this bake.
    # Give each finish a small, non-colliding thickness, as for the stock inlays.
    mesh.box(mat,x,height,z,w,thickness,d)


def painted_arc(mesh, mat, x, z, radius, width, start, end, steps):
    """Short, overlapping chords with a visible worn low-poly silhouette."""
    half_step=(end-start)/(2*steps)
    length=2*radius*math.sin(half_step)+width*.25
    for i in range(steps):
        angle=start+(2*i+1)*half_step
        r=radius*math.cos(half_step)
        mesh.box(mat,x+r*math.cos(angle),.041,z+r*math.sin(angle),length,.018,width,
                 90-math.degrees(angle))


def finish(mesh, room):
    profile = ROOM_PROFILE[room]
    _,floor,_,_ = PROFILES[profile]
    if floor != "lino":
        quad(mesh,floor,0,0,15.48,11.50,height=.023,thickness=.014)
    if profile == "sport":
        # Complete court graphic. Different from the assembly hall, even when empty.
        painted_arc(mesh,"courtPaint",0,0,1.03,.078,0,math.tau,24)
        for side in (-1,1):
            # Centre line starts at the circle, not under it.
            quad(mesh,"courtPaint",side*1.98,0,1.78,.075)
            quad(mesh,"courtPaint",0,side*3.86,1.64,.075)
            for x in (-.81,.81):
                quad(mesh,"courtPaint",x,side*3.21,.075,1.24)
    elif profile == "stage":
        # Two sections of red runner beside the aisle and a brass-edged apron.
        # Nothing crosses the real arrival or portal lane.
        for x in (-3.98,3.98):
            quad(mesh,"stageRunner",x,.48,1.58,7.26,height=.049)
            for edge in (-1,1):
                quad(mesh,"stageTrim",x+edge*.72,.48,.034,7.14,height=.050)
            quad(mesh,"stageTrim",x,4.30,2.58,.075)
    elif profile == "lab":
        # Faded inlaid service tape below the benches, not a directional HUD.
        for side in (-1,1):
            for z in (-3.92,3.42):
                quad(mesh,"courtPaint",side*4.82,z,1.46,.050)
    elif profile == "paper" and room != "reading-room":
        # Edge inlay on varnished strips behind the desks and book carts.
        for side in (-1,1):
            quad(mesh,"stageTrim",side*3.46,0,.044,8.35)
    elif profile == "meal":
        for side in (-1,1):
            quad(mesh,"courtPaint",side*3.32,0,.095,9.24)
