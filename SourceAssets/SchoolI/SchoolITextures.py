"""Original tileable School I surfaces (no photo sources; standard Python)."""
import math
import random
import struct
import zlib

# base RGB, generator, tint, UV repeat. Room shell uses large repeating tiles.
SURFACES = {
    "lino": ((123, 132, 112), "lino", (1,1,1), (6,5)),
    "wash": ((193, 194, 169), "wash", (1,1,1), (3,1)),
    "mint": ((93, 139, 113), "paint", (1,1,1), (2,1)),
    "blue": ((92, 130, 151), "paint", (1,1,1), (2,1)),
    "chalkboard": ((55, 87, 67), "chalk", (1,1,1), (2,1)),
    "wood": ((159, 117, 81), "wood", (1,1,1), (1,1)),
    "gym": ((168, 126, 87), "parquet", (1,1,1), (6,5)),
    "paper": ((208, 192, 154), "paper", (1,1,1), (1,1)),
    "ink": (None, '', (.14,.17,.16), (1,1)),
    "chalk": (None, '', (.72,.76,.64), (1,1)),
    "metal": ((84, 99, 95), "metal", (1,1,1), (1,1)),
    "brick": ((129, 83, 68), "paint", (1,1,1), (1,1)),
    "lamp": (None, '', (.72,.86,.75), (1,1)),
    "enamel": ((195, 190, 160), "metal", (1,1,1), (1,1)),
    "rubber": ((63, 66, 59), "lino", (1,1,1), (1,1)),
    "rustRed": ((133, 77, 65), "paint", (1,1,1), (1,1)),
    "chrome": ((161, 170, 172), "metal", (1,1,1), (1,1)),
    "fabric": ((62, 92, 107), "fabric", (1,1,1), (1,1)),
    "ceramic": ((199, 205, 190), "ceramic", (1,1,1), (1,1)),
    "glassGreen": ((105, 156, 130), "glass", (1,1,1), (1,1)),
    "screen": ((85, 117, 104), "glass", (1,1,1), (1,1)),
    "floorTile": ((154, 166, 157), "tile", (1,1,1), (3,2)),
    "ceiling": ((204, 207, 183), "ceiling", (1,1,1), (3,2)),
    "labTile": ((143, 156, 162), "tile", (1,1,1), (5,4)),
    "mealTile": ((168, 155, 128), "tile", (1,1,1), (8,6)),
    "serviceTile": ((86, 108, 99), "tile", (1,1,1), (8,2)),
    "stageWood": ((119, 96, 73), "parquet", (1,1,1), (5,4)),
    "stageRunner": ((99, 62, 59), "fabric", (1,1,1), (1,6)),
    "stageTrim": (None, '', (.45,.34,.21), (1,1)),
    "courtPaint": (None, '', (.59,.62,.48), (1,1)),
    "varnish": ((136, 91, 65), "wood", (1,1,1), (1,1)),
    "felt": ((104, 100, 71), "fabric", (1,1,1), (1,1)),
}

def pixels(name, base, mode):
    n = 128
    rng = random.Random("school-I-surface:" + name)
    field = [[rng.uniform(-1,1) for _ in range(8)] for _ in range(8)]
    grit = [[rng.uniform(-1,1) for _ in range(n)] for _ in range(n)]
    flecks = [[0.] * n for _ in range(n)]
    # Hairline scratches and blunt, patchy use marks. Wrap at the tile boundaries.
    for _ in range(40 if mode in {"wood","metal","lino","paint","parquet"} else 13):
        X,Y = rng.randrange(n),rng.randrange(n)
        l = rng.randint(2, 20)
        slope = rng.choice((-0.18,-.045,.04,.16,.81)) if mode == "lino" else rng.choice((-.08,0,.06,.22))
        amount = rng.choice((-8,-5,4,8))
        for t in range(l):
            flecks[(Y+round(t*slope))%n][(X+t)%n] += amount * math.sin(math.pi*(t+1)/(l+1))

    def smooth(x,y):
        X,Y=x//16,y//16
        u,v=(x%16)/16,(y%16)/16
        u,v=u*u*(3-2*u),v*v*(3-2*v)
        a,b=field[Y][X],field[Y][(X+1)%8]
        c,d=field[(Y+1)%8][X],field[(Y+1)%8][(X+1)%8]
        return (a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v

    out=bytearray()
    for y in range(n):
        out.append(0)
        for x in range(n):
            f=smooth(x,y)
            g=grit[y][x]
            a,b=x*math.tau/n,y*math.tau/n
            q = f*8+g*3+flecks[y][x]
            if mode == "lino":
                # Mottled linoleum rather than a high-frequency checkerboard.
                q += 4*math.sin(3*a+5*b+f)+2*math.cos(7*a-4*b) + (g*10 if abs(g)>.94 else 0)
                q += -5 if y == 0 else 0
            elif mode in ("wood","parquet"):
                q += 6*math.sin(8*b+math.sin(2*a)*.8+1.6*f)+3*math.sin(23*b+1.4*math.cos(a))
                if mode == "parquet":
                    joint=(x+(y//32)*32)%64
                    q+= (-14 if y%32 == 0 or joint == 0 else 2 if y%32 == 1 or joint == 1 else 0)
                    q+=(3,-1,4,-3)[y//32]
            elif mode == "paint":
                q += g*2+9*max(0,f-.25)-17*max(0,-f-.38)
            elif mode == "wash":
                q += 4*math.sin(2*a)*math.cos(b)-13*max(0,-f-.32)
            elif mode in ("metal","glass"):
                q += (4*math.sin(17*b+f)+3*math.cos(3*a) if mode == "metal" else 7*math.sin(a+b)*math.cos(b))
            elif mode in ("tile","ceiling"):
                ed = min(x%64,y%64)
                q += (-20 if ed == 0 else 5 if ed == 1 else 0)+(g*6 if mode == "ceiling" else 2*math.cos(a-b))
            elif mode == "fabric":
                q += 7*math.sin(8*a)+3*math.cos(31*a)*math.cos(27*b)
            elif mode == "chalk":
                q += max(0,f+.15)*(8+4*math.cos(5*b))
            elif mode == "ceramic":
                q += 3*math.sin(a+b)+8*min(0,f+.3)
            else:
                q += 3*math.cos(13*a)*math.sin(11*b)
            out.extend(max(0,min(255,round(value+q))) for value in base)
    def chunk(tag, data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR",struct.pack(">IIBBBBB",n,n,8,2,0,0,0)) +
            chunk(b"IDAT",zlib.compress(bytes(out),9)) + chunk(b"IEND",b""))
