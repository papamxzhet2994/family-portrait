"""Art-only SCHOOL I placement plans in metres (X right, Z transverse, Y up).

Model origin: floor/footprint center; default front -Z. No room kind, graph,
trigger, loot, or randomly selected encounter logic in this module.
"""
import math
import random
import zlib


def build(room, prop, floor, architecture):
    # A stable room-ID stream, independent of catalogue position and run RNG.
    plate_rng = random.Random(zlib.crc32(("school-decor:" + room).encode("ascii")))

    def put(name, x, z, y=0, yaw=0, scale=1, solid=False):
        prop(name, x, z, y=y, yaw=yaw, scale=scale, solid=solid)

    def model_rows(rows):
        for row in rows:
            put(*row)

    def long_line(x, color="blue"):
        floor(x, 0, .055, 9.85, color)

    def station(x,z,equipment,turn=0):
        put("double-desk",x,z,0,turn,1,True)
        a=math.radians(turn)
        for name,dx,dz,scale in equipment:
            put(name,x+math.cos(a)*dx+math.sin(a)*dz,z-math.sin(a)*dx+math.cos(a)*dz,
                .77,turn,scale)

    if room in ("vestibule", "long-corridor", "returning-corridor", "glass-corridor", "back-stairs"):
        for x in (-2.05,2.05):
            long_line(x,"mint" if room == "vestibule" else "blue")
        for i,x in enumerate((-6.15,-3.50,3.54,6.12)):
            number = "204" if room != "vestibule" else str(101+i)
            architecture("door",x,5.62,number)
        if room == "returning-corridor":
            for i,x in enumerate((-5.46,-3.83,3.80,5.44)):
                architecture("door",x,-5.62,"204",180, .84+i*.11)
            put("extra-hand-clock", 4.95, 4.92, 1.65, -22)
            put("wall-tube-light", 3.55,5.48,2.38)
            put("ceiling-panel-strip",4.35,5.16,2.63,0,.91)
        elif room == "vestibule":
            architecture("coat", -5.96,4.82)
            model_rows([
                ("gym-balance-bench",5.92,-3.44,0,90,1,True),
                ("glass-cupboard",5.87,4.76,0,0,1,True),
                ("empty-class-frame",4.02,5.66,1.90,0),
                ("utility-radiator",-6.61,-4.58,0,-90),
            ])
        elif room == "glass-corridor":
            model_rows([
                ("glass-cupboard",-6.13,3.29,0,90,1,True),
                ("glass-cupboard",6.13,3.29,0,-90,1,True),
                ("portrait",-5.30,-5.66,1.64,180),
                ("empty-class-frame",-4.01,-5.66,1.61,180),
                ("empty-class-frame",4.49,-5.66,1.68,180),
            ])
        elif room == "back-stairs":
            for s in (-1,1):
                architecture("steps",s*5.42,3.88)
            model_rows([
                ("utility-fusebox",6.72,-4.30,1.33,-90),
                ("utility-mop-bucket",-5.88,-3.71),
                ("gym-balance-bench",5.90,-3.59,0,90,1,True),
            ])
        else:
            model_rows([
                ("gym-balance-bench",-6.10,3.32,0,90,1,True),
                ("timetable",6.97,3.36,1.52,-90),
                ("portrait",-5.20,-5.66,1.69,180),
                ("utility-radiator",5.60,-5.52,0,180),
            ])
        return

    if room in ("classroom","two-blackboards","computer-lab","chemistry","biology"):
        reverse=room=="two-blackboards"
        # Continuous classroom floor needs no painted parallel stripes.
        if room in ('computer-lab','chemistry'):
            for x in (-3.76,3.76):
                long_line(x,"blue")
        put("green-board", -3.58, 5.57, 1.13, 0, 1.28 if reverse else 1)
        if reverse:
            put("grid-board", 3.66, -5.57, 1.41, 180, 1.31)
        put("teacher-desk",-5.91,3.82,0,-16,1.12 if reverse else 1,True)
        put("extra-hand-clock" if reverse else "day-clock",3.42,5.58,1.69,12 if reverse else 0)
        put("portrait",5.16,5.58,1.44,0)
        if room=="computer-lab":
            gear=(("CRTMonitor",-.25,.02,.94),("Keyboard",.10,-.27,.82),("BallMouse",.48,-.26,.75))
            # Face the pair nearest the upper wall into the play area so CRTs read from the stock camera.
            for x,z,turn in [(-5.86,-3.9,88),(3.79,4.36,9),(5.85,4.34,-10),(6.12,-3.64,-91)]:
                station(x,z,gear,turn)
                put("DesktopTower",x+.67*math.copysign(1,x),z+.34,0,turn,.85)
            floor(4.84,4.30,4.12,1.97,"blue",.004)
            put("DotMatrixPrinter",-5.92,3.8,.80,-15,.82)
            put("timetable",-6.99,2.50,1.35,90)
            put("certificate",5.45,5.58,1.46)
        elif room=="chemistry":
            station(-5.80,-3.65,(("TestTubeRack",-.29,.06,.94),("ErlenmeyerFlask",.32,-.02,1.05)),88)
            station(5.78,3.22,(("BunsenBurner",-.33,.01,1),("TripodGauze",.21,.06,1)), -92)
            station(5.91,-3.58,(("GlassBeakerSet",-.32,.03,.87),("RoundFlaskStand",.29,.08,.91)), -89)
            put("EnamelSink",6.90,4.55,0,-90)
            put("BenchPowerSupply",-6.16,3.88,.80,-16,.76)
            put("Oscilloscope",-5.53,3.80,.80,-16,.72)
            put("ResistanceBoard",-5.30,-3.64,.77,88,.78)
        elif room=="biology":
            station(-5.93,-3.64,(("Microscope",.11,.03,1),),86)
            station(5.85,3.65,(("TorsoModel",.04,.05,.90),),-87)
            station(5.72,-3.41,(("SlideProjector",-.24,.08,.81),("GlassBeakerSet",.34,.04,.69)), -94)
            put("SkeletonStand",6.45,4.75,0,-28,.96)
            put("wall-map",4.87,-5.51,1.17,180,1.14)
            put("globe",-5.95,3.86,.80,-16,1.0)
            put("EnamelSink",-6.58,4.85,0,75)
        else:
            for sign in (-1,1):
                for i,z in enumerate((-3.83,-2.16,2.97)):
                    wobble = (plate_rng.random()-.5)*(36 if reverse else 8)
                    x=sign*(5.32+(.18*i if reverse else 0))
                    turn = sign*(20+i*14) if reverse else 180
                    station(x,z,(("stacked-books",-.19,-.09,.70),) if i!=1 else (),turn+wobble)
                    # In the distorted room the empty chairs are turned to the open aisle.
                    put("pupil-chair", x+sign*.94,z-.15 if reverse else z-.73,0,
                        -90*sign if reverse else (turn+wobble),.87)
            put("OverheadProjector" if reverse else "CassetteRecorder",-5.79,3.83,.80,-16,.86)
            put("notebook",5.24,2.78,.78,178,.93)
            put("pencil-case",5.32,-3.80,.78,177,1)
            put("textbook",-5.33,-2.14,.78,178,.92)
            put("backpack",5.89,4.09,0,17,.91)
        return

    if room in ("cloakroom","staff-room","principal","medical","toilets"):
        if room=="cloakroom":
            for sign in (-1,1):
                for z in (-4.65,-3.37,3.24,4.55):
                    architecture("coat",sign*6.37,z,None,-90*sign,.91)
                put("gym-balance-bench",sign*4.12,-4.69,0,0,.91,True)
                long_line(sign*3.48)
            for x in (-4.05,4.05):
                floor(x,4.33,2.77,1.68,"felt",.004)
                put("gym-balance-bench",x,4.30,0,0,.91,True)
            put("extra-hand-clock",-4.47,5.53,1.75,3)
        if room=="staff-room":
            station(-5.85,-3.44,(("CassetteRecorder",.10,.03,.79),("stacked-books",-.41,.04,.77)),81)
            station(5.87,3.55,(("BallMouse",.38,.05,.87),("stacked-books",-.22,-.14,.91)), -86)
            model_rows([("teacher-desk",-5.72,3.38,0,15,1,True),("pupil-chair",-4.53,3.42,0,-116),
                ("tall-cupboard",6.11,-3.67,0,-90,1,True),("timetable",-4.12,5.56,1.32),
                ("folded-curtain",4.12,5.47,0,0,1.11),("desk-lamp",-5.91,3.41,.80,15)])
            floor(3.62,-3.32,1.58,2.12,"wood")
        if room=="principal":
            model_rows([("teacher-desk",4.58,3.79,0,9,1.20,True),
                ("pupil-chair",-3.49,3.22,0,-67,1),("pupil-chair",-5.26,3.54,0,-117,1),
                ("portrait",-4.44,5.62,1.25,8,1.35),("portrait",-5.77,5.63,1.52,23),
                ("empty-class-frame",-3.26,5.66,1.65,-11),("folded-curtain",4.66,5.48,0,0,1.15),
                ("extra-hand-clock",3.14,-5.63,1.67,180),("utility-radiator",6.90,-3.78,0,-90)])
            floor(4.62,3.54,3.07,2.63,"wood",.004)
        if room=="medical":
            model_rows([("ExaminationCouch",-6.15,3.76,0,90,1,True),
                ("MedicalScales",-5.86,-3.85,0,88,1,True),("EnamelSink",6.34,-3.91,0,-90),
                ("tall-cupboard",6.24,3.48,0,-90,1,True),("FirstAidBox",4.09,5.51,1.35),
                ("folded-curtain",-4.30,5.50),("teacher-desk",4.42,-3.8,0,-6,1,True),
                ("BloodPressureKit",4.04,-3.63,.90,-6),("SterilizerTray",4.61,-3.94,.90,-6)])
            for x in (-4.70,4.71):
                floor(x,0,.06,8.0,"chalk")
        if room=="toilets":
            for x in (-6.25,6.25):
                for z in (-4.44,3.95):
                    put("EnamelSink",x,z,0,-90*math.copysign(1,x))
                    architecture("partition",x,z+1.01)
                    architecture("toilet",x-.64*math.copysign(1,x),z+.53)
            put("radiator",-6.54,4.89,0,90)
            put("utility-mop-bucket",5.22,-3.84)
            for x in (-3.21,3.21):
                floor(x,0,.09,9.12,"blue")
        return

    if room in ("canteen","counter"):
        for x in (-5.89,5.87):
            for z in ((3.58,) if room=="counter" and x>0 else (-3.74,3.58)):
                station(x,z,(("canteen-enamel-dishes",.14,-.07,1.12),("canteen-tray-stack",-.41,.14,.97)), 0 if x>0 else 178)
                put("gym-balance-bench",x,z-1.10,0,0,.87)
        model_rows([("canteen-serving-hatch",-4.88,5.42,0,0,1.05),("canteen-stove",5.15,5.11,0,0,1),
            ("canteen-stockpot",5.27,5.06,.87),("canteen-drink-urn",-5.58,3.62,.77,178,.76),
            ("canteen-bread-crate",6.86,3.85),("canteen-washbasin",-6.5,-4.86,0,90)])
        if room=="counter":
            # Room logic locates its portable offer using the historical anchor.
            put("pupil-desk",4.84,5.11,0,180,.94)
            put("glass-cupboard",6.60,-3.95,0,-90,1.08,True)
            put("day-clock",-3.63,5.59,1.62)
            for x in (3.77,4.84,5.91):
                floor(x,2.01,.5,.055,"chalk")
            floor(4.84,3.08,.055,2.12,"chalk")
        return

    if room in ("gym","gym-trial","assembly-hall"):
        if room=="assembly-hall":
            for sign in (-1,1):
                put("folded-curtain",sign*4.36,5.54,0,0,1.24)
                put("portrait",sign*6.14,5.48,1.47,0,1.1)
                for i,z in enumerate((-3.86,-2.35,2.60)):
                    put("pupil-chair",sign*(4.59+.42*i),z,0,-91*sign+i*7,1.01)
                architecture("dais",sign*4.15,4.75)
            put("CassetteRecorder",-5.91,3.95,.36)
            put("lectern",3.88,3.59,0,-16,1.13,True)
        else:
            for x in (-2.99,2.99):
                floor(x,0,.068,8.51,"courtPaint")
            for z in (-4.29,4.29):
                floor(0,z,6.05,.068,"courtPaint")
            trial=room=="gym-trial"
            for sign in (-1,1):
                put("gym-wall-bars",sign*7.05,3.61,0,-90*sign,1)
                put("gym-basket-hoop",sign*5.91,5.18,0,0,.96)
                put("gym-crash-mat",sign*5.60,4.14,0,0,1)
                if not trial or sign>0:
                    put("gym-balance-bench",sign*6.15,-3.42,0,90,.93,True)
            if trial:
                put("gym-ball-rack",-5.66,-3.72,0,70,1,True)
                put("gym-vault-horse",5.61,3.75,0,-64,1.0,True)
                for x in (-2.30,-1.50,1.50,2.30):
                    floor(x,2.42,.51,.096,"rustRed")
                put("extra-hand-clock",-3.86,-5.56,1.49,180)
            else:
                put("gym-vault-horse",-5.61,3.75,0,28,1.0,True)
                put("gym-ball-rack",5.66,3.52,0,-18,1,True)
            put("gym-rope-coil",5.19,-3.46,0,0,1.13)
            put("gym-scoreboard",-3.50,5.48,1.66,11 if trial else 0,1.05)
        return

    if room in ("workshop","service-closet","janitor-annex","records-cage"):
        model_rows([("utility-fusebox",-6.94,3.76,1.40,90),
            ("utility-mop-bucket",5.19,3.57),("utility-radiator",6.74,-3.53,0,-90)])
        if room=="workshop":
            model_rows([("workshop-vice-bench",-5.88,3.65,0,14,1,True),
                ("workshop-vice-bench",5.82,-3.69,0,169,1,True),
                ("workshop-toolboard",-5.78,5.65,1.35),("workshop-timber-rack",6.11,3.76,0,-72,1,True),
                ("workshop-plane",-5.97,3.60,.91,17),("workshop-hand-drill",5.79,-3.73,.91,169)])
        elif room=="records-cage":
            architecture("grille",-6.52,4.30)
            architecture("grille",6.52,-4.30)
            put("library-shelf",-6.24,3.58,0,90,1,True)
            put("library-shelf",5.98,-3.53,0,-90,1,True)
            put("glass-cupboard",5.93,3.88,0,-18,1,True)
        elif room=="janitor-annex":
            model_rows([("tall-cupboard",-5.89,-3.63,0,92,1,True),
                ("canteen-washbasin",6.40,-4.75,0,-90),
                ("workshop-toolboard",-4.69,5.65,1.25),
                ("EnamelSink",-6.69,4.01,0,90)])
            floor(4.97,-3.29,1.60,1.67,"blue")
        else:
            put("workshop-timber-rack",-5.84,3.55,0,85,1,True)
            put("tall-cupboard",6.15,-3.42,0,-90,1,True)
            put("utility-mop-bucket",-5.43,-3.95,0,18)
        return

    if room in ("locked-library","supply-trunk","yearbook","mirror","reading-room"):
        shelves = {"locked-library":(-1,1),"supply-trunk":(-1,), "yearbook":(1,),
                   "mirror":(-1,), "reading-room":(-1,1)}[room]
        for s in shelves:
            for z in (-3.69,3.61):
                put("library-shelf",6.12*s,z,0,-90*s,1,True)
        if room=="locked-library":
            station(-4.81,4.51,(("stacked-books",.02,.08,.87),),-8)
            put("glass-cupboard",5.84,4.43,0,2,1.05)
        elif room=="supply-trunk":
            architecture("crate",0,2.47)
            put("tall-cupboard",5.66,-3.54,0,-90,1,True)
        elif room=="yearbook":
            put("glass-cupboard",-5.76,3.59,0,10,1,True)
            put("empty-class-frame",-4.22,5.58,1.36,-12,1.15)
            put("portrait",-5.79,5.61,1.36,4,1.15)
        elif room=="mirror":
            architecture("mirror",-2.42,2.21)
            put("folded-curtain",5.47,5.48)
            put("empty-class-frame",4.72,-5.57,1.64,180)
        else:
            station(-4.68,-3.81,(("stacked-books",.02,.08,.95),),-21)
            station(4.83,4.18,(("stacked-books",-.17,.04,.86),),180)
            put("pupil-chair",4.36,3.11,0,157)
            put("library-cart",-6.43,4.90,0,103,1,True)
        # Reading room rug is authored separately in ReadingRoomFixtures.py.
        if room == "locked-library":
            floor(0,-2.41,3.94,2.14,"felt")
        elif room == "yearbook":
            floor(-4.52,3.76,2.40,1.28,"felt",.004)
        elif room == "supply-trunk":
            floor(0,-2.41,3.94,2.14,"wood")
        return

    raise KeyError(f"No School I composition for {room}")
