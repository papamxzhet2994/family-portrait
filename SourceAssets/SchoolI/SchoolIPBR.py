"""Original periodic 512px School I material surfaces and URP Lit packed masks.
No external images, mesh or geometry edits. The native School Art mesh vertex
stream has no tangent channel; don't enable tangent-space normal sampling here.
Mask RGB: R metallic, G occlusion, B unused; alpha=smoothness (linear texture).
"""
import math,random,re,struct,zlib
from pathlib import Path
from SchoolITextures import SURFACES

N=512
# Existing art palette remains recognisable, with distinctly less chalky wood
# and grounded warm/cool tile/paint finishes. Tile counts are calibrated to
# existing authored BaseMap tiling (and no UVs or mesh bytes are changed).
# Preserve readable diffuse shading on worn painted steel, and lift only the
# deepest service/stage surfaces: keep the rest of the palette unchanged.
TARGETS={
 'lino':((114,126,108),'lino',0.66,0),
 'gym':((151,108,66),'parquet',0.47,0),
 'stageWood':((119,87,58),'parquet',0.67,0),
 'floorTile':((147,156,147),'tile',0.54,0),
 'labTile':((124,143,150),'tile',0.52,0),
 'mealTile':((157,140,111),'tile',0.54,0),
 'serviceTile':((86,110,101),'tile',0.56,0),
 'wash':((180,179,156),'paint',0.80,0),
 'mint':((86,126,101),'paint',0.71,0),
 'blue':((77,111,132),'paint',0.69,0),
 'rustRed':((113,62,54),'paint',0.75,0),
 'wood':((140,99,65),'wood',0.63,0),
 'varnish':((122,76,48),'wood',0.51,0),
 'enamel':((181,175,148),'enamel',0.46,0),
 'metal':((84,96,88),'metal',0.66,0.28),
 'chrome':((149,155,153),'metal',0.43,0.82),
}
TILES={'floorTile':(8,8),'labTile':(6,6),'mealTile':(4,4),'serviceTile':(4,3)}

def clamp(v,lo=0.,hi=1.):return min(hi,max(lo,v))
def smooth(v):v=clamp(v);return v*v*(3-2*v)
def byte(v):return max(0,min(255,round(v)))
def png(raw,channels):
    row=N*channels;scan=b''.join(b'\0'+raw[y:y+row] for y in range(0,len(raw),row))
    def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',N,N,8,2 if channels==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(scan,9))+chunk(b'IEND',b'')

def field(rng,nx,ny):
    """Periodic bicubic-style interpolated random field on a torus, sampled
    in pixel centers. No edge copying or non-periodic image-space scratches."""
    v=[[rng.uniform(-1,1) for x in range(nx)] for y in range(ny)]
    rx=[];ry=[]
    for i in range(N):
        x=(i+.5)*nx/N;k=int(x);rx.append((k%nx,(k+1)%nx,smooth(x-k)))
        y=(i+.5)*ny/N;k=int(y);ry.append((k%ny,(k+1)%ny,smooth(y-k)))
    out=[]
    for y0,y1,t in ry:
        for x0,x1,u in rx:
            a=v[y0][x0]*(1-u)+v[y0][x1]*u;b=v[y1][x0]*(1-u)+v[y1][x1]*u;out.append(a*(1-t)+b*t)
    return out

def texture_pair(name):
    base,mode,rough_base,metal_base=TARGETS[name];rng=random.Random('FamilyPortrait.SchoolI.PBR.2026:'+name)
    broad=field(rng,5,5);mid=field(rng,13,11);fine=field(rng,77,81)
    grain=field(rng,9,112);patina=field(rng,21,17)
    plank_colors=[rng.uniform(-12,10) for _ in range(12*3)]
    tile_cols,tile_rows=TILES.get(name,(1,1));tile_colors=[rng.uniform(-7,7) for _ in range(tile_cols*tile_rows)]
    # A sparse set of tapered, wrap-aware scratches: deliberately organic
    # old varnish and linoleum rather than repeating new-looking wood grains.
    scratches=[0.]*(N*N)
    if mode in ('parquet','wood','lino','paint','enamel','metal'):
        count=48 if mode in ('parquet','wood','lino') else 23
        for _ in range(count):
            sx=rng.randrange(N);sy=rng.randrange(N);length=rng.randint(9,65)
            ang=rng.choice((-.18,.1,.35,-.52,.68)) if mode in ('parquet','wood') else rng.uniform(-math.pi,math.pi)
            dx,dy=math.cos(ang),math.sin(ang);strength=rng.uniform(.36,1.)
            for k in range(length):
                x=(sx+round(dx*k))%N;y=(sy+round(dy*k))%N
                v=strength*math.sin(math.pi*(k+.5)/length)**.7
                scratches[y*N+x]=max(scratches[y*N+x],v)
                scratches[((y+1)%N)*N+x]=max(scratches[((y+1)%N)*N+x],v*.32)
    rgb=bytearray();mask=bytearray();tau=math.tau
    for y in range(N):
        V=(y+.5)/N
        for x in range(N):
            i=y*N+x;U=(x+.5)/N;B=broad[i];M=mid[i];F=fine[i];P=patina[i];G=grain[i]
            # Subtle, spatially nonuniform polished wear, scratches and pores.
            q=5*B+3*M+1.6*F;rough=rough_base+.075*B+.045*M+.026*F;ao=.99;metal=metal_base;scr=scratches[i]
            tint=(1.,1.,1.)
            if mode=='parquet':
                row=int(V*12);p=(V*12)%1;u=(U*3+(row%3)/3)%3;col=int(u);v=u%1
                side=min(p,1-p);end=min(v,1-v);seam=1-smooth(min(side/.032,end/.013))
                bevel=(1-smooth(min(side/.064,end/.027)))-seam
                long_grain=math.sin(tau*(V*97 + .24*math.sin(tau*U*3)+.50*G))
                pore=math.sin(tau*(V*143+.28*G+.12*M))
                wear=smooth((B+.50*P-.18)/.59);damp=smooth((-B-.45*M-.20)/.57)
                q+=plank_colors[row*3+col]+4.2*long_grain+2.2*pore+5.0*G-36*seam+4*bevel+10*wear-(17 if name=='stageWood' else 10)*damp+8*scr
                rough+=.22*seam-.04*bevel+.05*G+.11*wear+.12*damp+.17*scr;ao-=.22*seam+.03*damp
                # Boards vary slightly warmer/cooler without recolouring tone.
                tint=(1+.024*P,1.,1-.028*P)
            elif mode=='wood':
                rings=math.sin(tau*(V*48+.18*math.sin(tau*U*2)+.55*G))
                pore=math.sin(tau*(V*121+.26*G+.22*M))
                worn=smooth((B+.58*M-.28)/.56)
                q+=5.8*rings+2.4*pore+6.6*G+12*worn+12*scr;rough+=.13*worn+.04*G+.22*scr
                ao-=.025*max(0,-G);tint=(1+.026*P,1.,1-.025*P)
            elif mode=='tile':
                u=U*tile_cols;v=V*tile_rows;dx=min(u%1,1-u%1);dy=min(v%1,1-v%1)
                # Real thin grout measured in the repeated texel domain, not
                # huge grid bars. The grout roughens and recesses at edges.
                seam=1-smooth(min(dx/(tile_cols*.005),dy/(tile_rows*.005)))
                lip=(1-smooth(min(dx/(tile_cols*.012),dy/(tile_rows*.012))))-seam
                q+=tile_colors[int(v)*tile_cols+int(u)]-25*seam+4.0*lip+3*M
                rough=rough*(1-seam)+.91*seam+.04*lip;ao-=.23*seam
                tint=(1+.016*P,1.,1-.018*P)
            elif mode=='lino':
                # Worn resilient linoleum, not polished stone: faint marbling
                # and tiny flecks, no repetitive fake tile lines.
                veins=math.sin(tau*(3*U+4*V+.42*M+.15*G))*2.2
                scuff=smooth((P+.30*M-.34)/.58)
                q+=veins+2.3*G-10*scuff+8*scr;rough+=.18*scuff+.17*scr
                ao-=.015*scuff;tint=(1+.024*P,1.,1-.035*P)
            elif mode=='paint':
                # Roller stippling, moisture-darkened patches, sparse worn
                # paint flakes with no high contrast grime/noise blanket.
                abrasion=smooth((P+.42*M-.66)/.34)
                stain=smooth((-B-.45*M-.32)/.72)
                stip=math.sin(tau*(V*87+U*3+.25*G))
                q+=4.5*M+3.1*F+1.8*stip+10*abrasion-18*stain+6*scr
                rough+=.13*abrasion+.12*stain+.05*stip+.13*scr;ao-=.035*stain
                tint=(1+.034*abrasion,1.,1-.048*stain)
            elif mode=='enamel':
                chip=smooth((P+.36*F-.76)/.26);dull=smooth((-B-.42*M-.20)/.63)
                q+=4*G-45*chip-8*dull-15*scr;metal=.59*chip;rough+=.17*dull+.25*chip+.16*scr;ao-=.065*chip
                tint=(1+.035*chip,1.,1-.07*chip)
            elif mode=='metal':
                brushed=math.sin(tau*(V*108+.25*G))
                oxide=smooth((-B-.51*P-.38)/.58)
                q+=2.7*brushed+4.3*G-13*oxide+6*scr;metal*=1-.76*oxide;rough+=.22*oxide+.13*scr
                tint=(1+.13*oxide,1.,1-.10*oxide);ao-=.035*oxide
            rgb.extend(byte((value+q)*factor) for value,factor in zip(base,tint))
            mask.extend((byte(255*clamp(metal)),byte(255*clamp(ao,.66,1)),0,byte(255*(1-clamp(rough,.24,.94)))))
    return png(bytes(rgb),3),png(bytes(mask),4)

def importer(source,guid,linear=False):
    """Keep the existing deterministic importer identity and update sampling.
    Base RGB is sRGB; the packed texture must be linear with input alpha."""
    s=re.sub(r'(?m)^guid: \w+',f'guid: {guid}',source)
    for key,val in {'sRGBTexture':0 if linear else 1,'filterMode':2,'aniso':8,'maxTextureSize':N,'textureCompression':1,'alphaIsTransparency':0,'enableMipMap':1}.items():
        s,count=re.subn(fr'(?m)^(\s*{key}: ).*$',lambda q:q[1]+str(val),s);assert count==1,(guid,key,count)
    if linear:
        if '  alphaSource:' in s:s=re.sub(r'(?m)^  alphaSource: .+$','  alphaSource: 1',s)
        else:s=s.replace('  alphaIsTransparency: 0','  alphaSource: 1\n  alphaIsTransparency: 0')
    return s

def bind(mat,mask_guid,tile):
    required=('_METALLICSPECGLOSSMAP','_OCCLUSIONMAP')
    keys=re.search(r'(?ms)^  m_ValidKeywords:(.*?)(?=^  m_InvalidKeywords:)',mat)[1]
    prior=re.findall(r'(?m)^  - (\S+)$',keys)
    assert '_NORMALMAP' not in prior,'School native meshes lack tangent stream'
    mat=re.sub(r'(?ms)^  m_ValidKeywords:.*?(?=^  m_InvalidKeywords:)', '  m_ValidKeywords:\n'+''.join('  - '+k+'\n' for k in sorted(set(prior)|set(required))),mat)
    for slot in ('MetallicGlossMap','OcclusionMap'):
        mat,n=re.subn(fr'(?m)(    - _{slot}:\n        m_Texture: ).*\n        m_Scale: .*',lambda q:q[1]+f'{{fileID: 2800000, guid: {mask_guid}, type: 3}}\n        m_Scale: {{x: {tile[0]}, y: {tile[1]}}}',mat);assert n==1,slot
    for key,val in {'Smoothness':1,'SmoothnessTextureChannel':0,'OcclusionStrength':.78,'WorkflowMode':1}.items():
        mat,n=re.subn(fr'(?m)^(    - _{key}: ).*$',lambda q:q[1]+str(val),mat);assert n==1,key
    return mat

def run():
    import SchoolIAuthor as a
    folder=a.ROOT/'Materials'
    for name in TARGETS:
        rgb,mask=texture_pair(name);base=folder/f'{name}.png';meta=base.with_name(base.name+'.meta');old=meta.read_text()
        base.write_bytes(rgb);meta.write_text(importer(old,a.guid(f'Materials/{name}.png')))
        packed=folder/f'{name}-Surface.png';packed.write_bytes(mask);g=a.guid(f'Materials/{name}-Surface.png')
        packed.with_name(packed.name+'.meta').write_text(importer(old,g,True))
        p=folder/f'{name}.mat';p.write_text(bind(p.read_text(),g,SURFACES[name][3]));print('512px PBR',name)
if __name__=='__main__':
    run()
    from RegenerateSchoolTexturesV2 import run as regenerate_v2
    regenerate_v2()
