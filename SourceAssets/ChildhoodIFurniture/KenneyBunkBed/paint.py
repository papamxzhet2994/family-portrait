"""Generate a hand-authored, worn textile and enamel iron atlas, repeatable/no external assets."""
import struct,zlib
import numpy as np
from pathlib import Path
import sys
out=Path(sys.argv[1]);N=512
rng=np.random.default_rng(89413)
Y,X=np.mgrid[0:N,0:N].astype(float)
def noise(n,blur=0):
    a=rng.integers(10,246,(n,n)).astype(float)/255-.5
    coords=np.linspace(0,n-1,N)
    mid=np.array([np.interp(coords,np.arange(n),r) for r in a])
    return np.array([np.interp(coords,np.arange(n),c) for c in mid.T]).T
def png(path,arr):
    arr=np.asarray(arr,dtype=np.uint8)
    h,w,c=arr.shape
    def chunk(t,p):return struct.pack('>I',len(p))+t+p+struct.pack('>I',zlib.crc32(t+p)&0xffffffff)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in arr),6))+chunk(b'IEND',b''))
large=noise(6,10); medium=noise(26,2); fine=noise(128); small=noise(256)
base=np.zeros((N*2,N*2,3)); normals=np.zeros_like(base); metal=np.zeros((N*2,N*2,4))
def seam(t,width):
    return np.exp(-((np.sin(t)*width)**2))
for tile in range(4):
    if tile<2:
        # Undyed canvas, or faded pale grey-blue plaid quilt. Warp/weft and asymmetric age.
        weave=(np.cos(X*2*np.pi/4.7)+np.cos(Y*2*np.pi/4.3))*.014
        wear=large*.13+medium*.09+fine*.05+small*.03+weave
        if tile==0:
            stripe=.020*np.cos(X*2*np.pi/24)+.012*np.cos(X*2*np.pi/80)
            tint=np.array([172,154,124])
            color=tint*(1+(wear+stripe)[...,None]*2.05)
            h=weave*.028+.005*small+.006*medium
        else:
            # Thin period-appropriate plaid, soft contrast and broken by thread.
            warp=.035*np.cos(X*2*np.pi/127)+.014*np.cos(X*2*np.pi/18)
            weft=.023*np.cos(Y*2*np.pi/101)+.012*np.cos(Y*2*np.pi/19)
            stitch=seam(X*2*np.pi/128,18)+seam(Y*2*np.pi/103,18)
            tint=np.array([94,127,121])
            color=tint*(1+(wear+warp+weft-stitch*.020)[...,None]*1.8)
            h=weave*.04+.005*small+.006*medium-.013*stitch
        stain=np.clip(large*.7+medium*.23,0,.25)
        color-=stain[...,None]*np.array([8,14,18])
    elif tile==2:
        # old worn brown enamel (not plastic wood); shallow oxide and occasional chipped seam.
        tint=np.array([67,81,75]); gray=np.array([108,97,77]); pat=large*.18+medium*.15+fine*.13+small*.08
        color=tint*(1+pat[...,None]*2)
        chip=(medium+.12*fine>.30)&(small>-.15)
        color[chip]=.65*color[chip]+.35*gray
        # Narrow scratches and oxidized spots spaced irregularly instead of high contrast bands.
        for _ in range(36):
            x=int(rng.integers(10,N-65));y=int(rng.integers(6,N-6));l=int(rng.integers(5,43))
            color[y:y+1,x:x+l]+=rng.uniform(8,29)
        h=medium*.012+small*.006-chip*.020
    else:
        # aged brass caps and collars, brighter along handled shoulders, dark oxidation in pores.
        tint=np.array([137,107,79]);pat=large*.17+medium*.12+fine*.07+small*.025
        color=tint*(1+pat[...,None]*2)
        oxide=np.clip(-medium*.6+.02,0,.23)
        color-=oxide[...,None]*np.array([40,33,12]); h=medium*.007+small*.002
    ix=tile%2;iy=1-tile//2
    base[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=np.clip(color,0,255)
    smoothness=([.16,.22,.47,.59][tile]+medium*.06+small*.03).clip(.05,.75)
    metallic=np.zeros_like(Y)+[0,0,.26,.70][tile]
    if tile==2:metallic[chip]=.65
    metal[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=np.stack([metallic,metallic,metallic,smoothness],axis=-1)*255
    dy,dx=np.gradient(h)
    normal=np.stack([-dx*13,dy*13,np.ones_like(h)],axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    normals[iy*N:(iy+1)*N,ix*N:(ix+1)*N]=(normal*.5+.5)*255
png(out/'BedAlbedo.png',base)
png(out/'BedNormal.png',normals)
png(out/'BedMetallic.png',metal[::2,::2])
