"""Original 4-tile blue-green cast-iron / cream porcelain / brushed steel / dark cast iron atlas."""
import numpy as np,sys,zlib,struct
from pathlib import Path
out=Path(sys.argv[1]);N=512
rng=np.random.default_rng(479134)
Y,X=np.mgrid[0:N,0:N].astype(float)
def noise(n,m=None):
    if m is None:m=n
    a=rng.uniform(-1,1,(m,n));x=np.linspace(0,n-1,N);y=np.linspace(0,m-1,N)
    mid=np.array([np.interp(x,np.arange(n),r) for r in a])
    return np.array([np.interp(y,np.arange(m),r) for r in mid.T]).T
def png(path,arr):
    arr=np.uint8(np.clip(arr,0,255));h,w,c=arr.shape
    def chunk(t,p):return struct.pack('>I',len(p))+t+p+struct.pack('>I',zlib.crc32(t+p)&0xffffffff)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in arr),6))+chunk(b'IEND',b''))
base=np.zeros((N*2,N*2,3));normal=np.zeros_like(base);metal=np.zeros((N*2,N*2,4))

for k in range(4):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    if k==0:
        tint=np.array([110,133,126])
        wear=11*lo+7*med+3*hi+2*grit
        chip=(med>.5)&(hi>.32)&(grit>.22)
        wear[chip]-=26
        h=med*.005+hi*.007-grit*.002-chip*.015
        me=.08;sm=.36
    elif k==1:
        # Pale yellowed enamel with fine crazing and sparse mineral/water trails.
        tint=np.array([208,195,169])
        wear=8*lo+5*med+1.6*hi+1.1*grit
        stains=np.zeros_like(Y)
        for i in range(25):
            x=rng.uniform(0,N);y=rng.uniform(N*.4,N*.91)
            width=rng.uniform(1.0,4.0);length=rng.uniform(12,75)
            line=np.exp(-((X-x-.9*np.sin((Y-y)*.06))/width)**2)*np.exp(-((Y-y)/length)**2)
            stains+=line*rng.uniform(3,10)
        chip=(med>.64)&(hi>.26)&(grit>.23);wear[chip]-=29
        wear-=np.clip(lo+.13,0,.7)*2
        h=grit*.003+med*.002-chip*.009-stains*.0003
        me=.03;sm=.48
    elif k==2:
        tint=np.array([145,142,127])
        wear=8*lo+6*med+2*hi+3*np.sin(X*.49)
        ox=np.clip(-med-.18,0,.55);wear-=ox*18
        h=np.sin(X*.49)*.002+hi*.003+med*.004
        me=.73;sm=.49
    else:
        tint=np.array([77,73,62])
        wear=10*lo+6*med+3*hi+2*grit
        h=med*.006+hi*.005+grit*.003
        me=.35;sm=.31
    color=tint[None,None,:]+wear[...,None]
    if k==1: color-=stains[...,None]*np.array([.65,1,1.3])
    iy=(1-k//2)*N;ix=(k%2)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'TubAlbedo.png',base);png(out/'TubNormal.png',normal);png(out/'TubMetallic.png',metal[::2,::2])
