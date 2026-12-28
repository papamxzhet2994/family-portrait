"""School I floor surfaces, generation V2. Original deterministic materials.
The native room meshes have UV0 and normals, but no tangents; relief is
stored in the blue channel of the URP surface map for world-space shading.
No lighting baked into the texture.
512 px repeated at existing UV scales: more texels than the gameplay camera
resolves; stable authored GUIDs and importer settings are preserved.
Run: python SourceAssets/SchoolI/SchoolFloorTexturesV2.py --write
If the legacy mixed material bake is run, run this script afterward for floors.
--audit checks generator data; --verify checks exact shipped bytes and Unity bindings.
"""
import argparse, base64, hashlib, json, math, random, re, struct, zlib
from pathlib import Path

N = 512
TAU = math.tau
# All surfaces are intentionally related but have different material identities.
TILES = {
    # nominal face tint, grout, number of tiles in one repeat, satin roughness
    "floorTile": ((165, 165, 145), (114, 110, 93), 8, 8, .69),
    "labTile": ((150, 164, 161), (106, 115, 113), 6, 6, .59),
    "mealTile": ((170, 143, 111), (116, 100, 79), 4, 4, .72),
    "serviceTile": ((135, 147, 133), (91, 98, 89), 4, 3, .76),
}
WOOD = {
    # old varnished maple sports court vs. darker aged stained pine
    "gym": ((168, 126, 84), .53, 12, 4),
    "stageWood": ((141, 103, 70), .70, 12, 3),
}
NAMES = ("lino", *TILES, *WOOD)

def clamp(x, lo=0.0, hi=1.0): return max(lo, min(hi, x))
def smooth(x):
    x = clamp(x); return x*x*(3-2*x)
def byte(x): return round(clamp(x, 0, 255))
def mix(a, b, t): return a + (b-a)*t

def noise_field(rng, nx, ny):
    data = [[rng.uniform(-1, 1) for _ in range(nx)] for _ in range(ny)]
    def at(u, v):
        x, y = u*nx, v*ny
        ix, iy = math.floor(x), math.floor(y)
        s, t = smooth(x-ix), smooth(y-iy)
        a = mix(data[iy%ny][ix%nx], data[iy%ny][(ix+1)%nx], s)
        b = mix(data[(iy+1)%ny][ix%nx], data[(iy+1)%ny][(ix+1)%nx], s)
        return mix(a, b, t)
    return at

def scratches(rng, count, wood):
    """Sparse narrow genuine wear, tapered and wrapped through opposite edge."""
    out = [0.] * (N*N)
    for _ in range(count):
        x, y = rng.randrange(N), rng.randrange(N)
        length = rng.randrange(8, 48)
        angle = rng.uniform(-.13, .13) if wood else rng.uniform(-math.pi, math.pi)
        strength = rng.uniform(.25, .75)
        dx, dy = math.cos(angle), math.sin(angle)
        for k in range(length):
            px, py = (x+dx*k)%N, (y+dy*k)%N
            ix, iy = int(px), int(py)
            s = strength*math.sin(math.pi*(k+.5)/length)
            for ox, oy in ((0,0), (1,0), (0,1), (1,1)):
                w = max(0, 1-abs(px-ix-ox))*max(0, 1-abs(py-iy-oy))
                i = ((iy+oy)%N)*N+(ix+ox)%N
                out[i] = max(out[i], s*w)
    return out

def pack_png(raw, channels):
    row = channels*N
    # Sub filter compresses the broad continuous fields without changing pixels.
    scan = bytearray()
    for pos in range(0,len(raw),row):
        data = raw[pos:pos+row]
        scan.append(1)
        scan.extend((value-(data[i-channels] if i>=channels else 0))%256 for i,value in enumerate(data))
    def chunk(tag, data): return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR",struct.pack(">IIBBBBB",N,N,8,2 if channels==3 else 6,0,0,0))
            + chunk(b"IDAT",zlib.compress(bytes(scan),9)) + chunk(b"IEND",b""))

def texture(name):
    rng = random.Random("Family Portrait | school floor v2 | "+name)
    fine = noise_field(rng, 121, 127)
    wear = noise_field(rng, 8, 7)
    middle = noise_field(rng, 29, 23)
    grain = noise_field(rng, 7 if name in WOOD else 8, 139)
    long = noise_field(rng, 5, 49) if name in WOOD else None
    scratch = scratches(rng, 46 if name in WOOD else 29, name in WOOD)
    tiles = []
    boards = []
    knots = []
    if name in TILES:
        base, grout, nx, ny, rough_base = TILES[name]
        # Close tone variations rather than alternating artificial checkerboards.
        tiles = [rng.uniform(-10,10) for _ in range(nx*ny)]
    elif name in WOOD:
        base, rough_base, rows, cols = WOOD[name]
        boards = [(rng.uniform(-9,9),rng.uniform(-.4,.4),rng.uniform(-.018,.018)) for _ in range(rows*cols)]
        for row in (1,4,8):
            knots.append((rng.random(),(row+rng.uniform(.25,.75))/rows,rng.uniform(.010,.019)))
    rgb, mask = bytearray(), bytearray()
    for y in range(N):
        v = (y+.5)/N
        for x in range(N):
            u = (x+.5)/N
            f, m, broad = fine(u,v), middle(u,v), wear(u,v)
            s = scratch[y*N+x]
            metal, ao = 0, .99
            if name in TILES:
                a,b=u*nx,v*ny
                j,i=int(a),int(b)
                tx,ty=a-j,b-i
                # 3-5mm grout (roughly two texels in a repeated surface).
                # Rounded corners only within that thin seam. Avoid procedural
                # bump-dark squares or a heavy bevel painted into the tile.
                dx=min(tx,1-tx); dy=min(ty,1-ty)
                seam=min(dx/nx,dy/ny)
                edge_jitter=.00038*f
                grout_weight=1-smooth((seam-.0021+edge_jitter)/.0019)
                edge=1-smooth((seam-.0032)/.0030)
                tile_tone=tiles[i*nx+j]
                polishing=smooth((broad+.15*m-.18)/.77)
                small_pits=smooth((-f-.56)/.44)
                # Worn inset lozenges at the corners of the old foyer tiles.
                corner = dx+dy+.012*f
                inlay = 0
                if name in ("floorTile","mealTile"):
                    inlay = 1-smooth((corner-.135)/.028)
                    inlay += .48*(1-smooth(abs(corner-.195)/.021))
                chip = smooth((edge+.46*m+.42*f-1.10)/.52)
                q=tile_tone + 5.2*m + 3.5*f - 4*small_pits + 6*polishing - 3*edge+9*s-18*chip
                clay=(base[0]+q+1.3*m,base[1]+q,base[2]+q-1.6*m)
                if inlay:
                    pigment = (47,31,24) if name=="floorTile" else (24,43,38)
                    clay=tuple(c-inlay*d for c,d in zip(clay,pigment))
                # Warm grey grout, only dirtier inside the joint itself.
                concrete = tuple(c + 3*f + 2*m for c in grout)
                color=tuple(mix(clay[k],concrete[k],grout_weight) for k in range(3))
                rough=mix(rough_base-.07+.065*m+.16*s-.11*polishing+.19*chip,.92,grout_weight)
                ao=1-.19*grout_weight-.022*edge-.055*chip
                height=.79-.52*grout_weight-.16*edge-.20*chip+.038*m+.018*f-.07*s
            elif name in WOOD:
                row=int(v*rows); cross=(v*rows)%1
                shifted=(u*cols+row*.5)%cols
                col=int(shifted); along=shifted-col
                tone,phase,hue=boards[row*cols+col]
                side=min(cross,1-cross)/rows
                end=min(along,1-along)/cols
                joint=1-smooth((min(side,end)-.00125)/.0017)
                wear_strip=smooth((broad+.20*m-.04)/.92)
                strip=grain(u,v); curl=long(u,v)
                knot=0; warp=0
                for ku,kv,size in knots:
                    dx=(u-ku+.5)%1-.5; dy=(v-kv+.5)%1-.5
                    k=(dx/(size*2.7))**2+(dy/size)**2
                    if k<9:
                        knot=max(knot,math.exp(-k*1.35))
                        warp+=.35*math.exp(-k*.25)*(1 if dy>0 else -1)
                # Elongated, fine rings run with the planks along U; never
                # circles or random noise smeared across an assembled board.
                rings=math.sin(TAU*(v*79+.72*curl+.16*strip+.15*math.sin(TAU*u*2)+phase+warp))
                pores=math.sin(TAU*(v*173+.5*curl+.27*strip+.10*m+phase+warp))
                q=1.35*tone+6*strip+6*rings+2.3*pores+5*curl+3*m+8*wear_strip-23*knot+14*s
                face=(base[0]+q+5*hue,base[1]+q,base[2]+q-5*hue)
                recess=(base[0]-36+tone*.4,base[1]-31+tone*.4,base[2]-27+tone*.4)
                color=tuple(mix(face[k],recess[k],joint) for k in range(3))
                rough=mix(rough_base-.06+.065*strip+.065*m+.15*s+.14*wear_strip,.91,joint)
                ao=1-.18*joint-.025*knot
                height=.68-.48*joint+.052*rings+.034*strip-.039*pores-.15*knot-.19*s
            else:
                # Fine mineral inclusions in grey sage homogeneous linoleum.
                # No square noise/stains, no simulated dramatic lighting.
                mineral=f+0.32*m
                pellet=smooth((mineral-.43)/.60)-smooth((-mineral-.55)/.43)
                smooth_wear=smooth((broad-.12)/.80)
                # Pressed streaks in two welded lengths of mottled linoleum.
                vein=grain(u,v+.019*broad+.006*m)
                weld=1-smooth((abs((u*2)%1-.5)-.003)/.008)
                q=6*m+3*f+10*pellet+8*smooth_wear+10*s+9*vein-19*weld
                color=(129+q+3*m,137+q,116+q-3*m)
                rough=.63+.07*m+.17*s-.14*smooth_wear+.09*weld
                height=.56+.07*pellet+.045*vein+.032*m-.32*weld-.17*s
                ao=1-.10*weld
            rgb.extend(byte(c) for c in color)
            mask.extend((0,byte(255*clamp(ao,.74,1)),byte(255*height),byte(255*(1-clamp(rough,.32,.94)))))
    return pack_png(rgb,3),pack_png(mask,4),bytes(rgb),bytes(mask)

def audit(name, a, b, rgb, mask):
    """Check the tangent-free packed mask, seam continuity and output identity."""
    assert len(rgb)==N*N*3 and len(mask)==N*N*4
    assert max(mask[0::4])==0 and max(mask[2::4])-min(mask[2::4])>60
    assert min(mask[1::4])>=189 and max(mask[1::4])<=255
    assert max(mask[3::4])-min(mask[3::4])>=8
    def seam(raw,c):
        diff=lambda p,q:sum(abs(raw[p*c+k]-raw[q*c+k]) for k in range(c))/c
        return round(sum(diff(y*N,y*N+N-1) for y in range(N))/N,3),round(sum(diff(x,x+N*(N-1)) for x in range(N))/N,3)
    rgb_seam,mask_seam=seam(rgb,3),seam(mask,4)
    assert max(rgb_seam)<16 and max(mask_seam)<8, (name,rgb_seam,mask_seam)
    def blob_sha(data): return hashlib.sha1(b"blob "+str(len(data)).encode()+b"\x00"+data).hexdigest()
    return dict(name=name,albedo_wrap=rgb_seam,mask_wrap=mask_seam,albedo_sha=blob_sha(a),surface_sha=blob_sha(b),smoothness_range=[min(mask[3::4]),max(mask[3::4])])

def verify(name, folder, a, b):
    # The V2 process intentionally doesn't edit importer GUIDs, materials,
    # repeat values, shader/mesh assets or any other texture.
    rgb=folder/(name+".png"); packed=folder/(name+"-Surface.png")
    assert rgb.read_bytes()==a and packed.read_bytes()==b, name
    color_meta=Path(str(rgb)+".meta").read_text()
    mask_meta=Path(str(packed)+".meta").read_text()
    for data in (color_meta,mask_meta):
        for key in ("enableMipMap: 1","filterMode: 2","aniso: 8","maxTextureSize: 512","textureCompression: 1","wrapU: 0","wrapV: 0"):
            assert key in data, (name,key)
    assert "sRGBTexture: 1" in color_meta and "sRGBTexture: 0" in mask_meta
    assert "alphaSource: 1" in mask_meta and "alphaIsTransparency: 0" in mask_meta
    mat=(folder/(name+".mat")).read_text()
    assert "_NORMALMAP" not in mat and "_BumpMap:\n        m_Texture: {fileID: 0}" in mat
    assert "_METALLICSPECGLOSSMAP" in mat and "_OCCLUSIONMAP" in mat
    color_guid=re.search(r"(?m)^guid: (\w+)$",color_meta)[1]
    mask_guid=re.search(r"(?m)^guid: (\w+)$",mask_meta)[1]
    expected={"BaseMap":color_guid,"MetallicGlossMap":mask_guid,"OcclusionMap":mask_guid}
    scales=[]
    for slot,guid in expected.items():
        match=re.search(fr"    - _{slot}:\n        m_Texture: .*guid: {guid}.*\n        m_Scale: (.*)",mat)
        assert match, (name,slot)
        scales.append(match[1])
    assert len(set(scales))==1,(name,scales)

def run(folder=None, *, write=True, check_shipped=False):
    """Regenerate only these seven existing floor maps in the given Materials folder."""
    if folder is None and (write or check_shipped):
        folder=Path(__file__).resolve().parents[2]/"Assets/_Game/Floors/SchoolI/Materials"
    if folder is not None: folder=Path(folder)
    results=[]
    for name in NAMES:
        a,b,rgb,mask=texture(name)
        result=audit(name,a,b,rgb,mask)
        if write:
            (folder/(name+".png")).write_bytes(a)
            (folder/(name+"-Surface.png")).write_bytes(b)
        if check_shipped:
            verify(name,folder,a,b)
        results.append(result)
    return results

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write",action="store_true",help="Replace authored textures, never material metadata.")
    parser.add_argument("--export",choices=NAMES,help="Return binary textures as base64 JSON for offline review.")
    parser.add_argument("--audit",action="store_true",help="Validate generated textures in memory.")
    parser.add_argument("--verify",action="store_true",help="Validate generated and checked-in textures and Unity import bindings.")
    args=parser.parse_args()
    if args.export:
        a,b,_,_=texture(args.export)
        print(json.dumps([base64.b64encode(x).decode() for x in (a,b)]))
        return
    if not (args.write or args.audit or args.verify):
        parser.error("Choose --write, --audit, --verify or --export.")
    for result in run(write=args.write,check_shipped=args.verify):
        print(json.dumps(result))
if __name__=="__main__":
    main()
