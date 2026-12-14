"""Bake repeatable hand-knit swatches for the weighted childhood clothes."""
from pathlib import Path
import math
import struct
import zlib

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Assets/_Game/Resources/FamilyAlbumCut/ChildActors"
SIZE = 384

def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag+data))

def segment(x, y, start, end):
    ax, ay = start
    dx, dy = end[0]-ax, end[1]-ay
    t = max(0, min(1, ((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)))
    return math.hypot(x-ax-t*dx, y-ay-t*dy)

def yarn(u, v, columns, rows, rib):
    # Stagger the seam between courses. Repeat the column offsets every
    # pair of rows, including at the edges of the texture.
    yy = v*rows
    i = math.floor(yy)
    shade = .47
    for j in (i-1, i, i+1):
        x = (u*columns + .19*(j % 2)) % 1 - .5
        y = yy-j
        w = abs(x)
        left = segment(w, y, (.025,.25), (.29,.91))
        offset = segment(abs(x-.045), y, (.025,.25), (.29,.91))
        strand = math.exp(-(left/.14)**2)
        relief = math.exp(-(offset/.10)**2)
        twist = math.cos((y*5.0+w*5.3)*2*math.pi)*.024
        shade = max(shade, .49 + .26*strand + .12*relief + strand*twist)
    waviness = math.sin(2*math.pi*u*3)*math.cos(2*math.pi*v*4)*.024
    lint = .018*math.sin(2*math.pi*(u*131+v*113))*math.sin(2*math.pi*(u*187-v*143))
    channel = math.cos(2*math.pi*u*columns)*(.064 if rib else .013)
    return bytes([round(max(0,min(1,shade+waviness+lint+channel))*255)]*3)

def write(name, columns, rows, rib):
    pixels = b"".join(b"\0" + b"".join(yarn((x+.5)/SIZE,(y+.5)/SIZE,columns,rows,rib)
                                       for x in range(SIZE)) for y in range(SIZE))
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR",struct.pack(">IIBBBBB",SIZE,SIZE,8,2,0,0,0))
    png += chunk(b"IDAT",zlib.compress(pixels,9)) + chunk(b"IEND",b"")
    (OUT / (name+".png")).write_bytes(png)

if __name__ == "__main__":
    write("ChildRaglanYarn", 23, 24, False)
    write("ChildCardiganYarn", 18, 22, True)
