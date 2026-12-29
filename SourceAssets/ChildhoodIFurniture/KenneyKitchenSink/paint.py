"""Original 4-tile oak / cream enamel / brushed steel / dark wood atlas."""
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
    if k in (0,3):
        warp=noise(10,4)*10 + 3*np.sin(Y*.014)
        grain=np.sin((X+warp)*.25)+.38*np.sin((X+warp)*.9)
        grain+=.48*np.sin((X+warp)*2.1)
        pores=noise(220,13)
        tint=np.array([117,83,49] if k==0 else [62,40,27])
        # knots and soft varnished highlights, scratches on old timber.
        wear=8*lo+5*med+3*hi+grain*(4 if k==0 else 2)+pores*3
        h=grain*.006+pores*.009+med*.007
        me=.0;sm=.29 if k==0 else .19
    elif k==1:
        tint=np.array([202,185,151])
        wear=13*lo+7*med+1.7*hi+1.1*grit
        # tiny chipped enamel and dull limescale flecks, low contrast.
        chip=(med>.61)&(hi>.10)&(grit>.15);wear[chip]-=32
        wear-=np.clip(lo+.13,0,.7)*2
        h=grit*.003+med*.002-chip*.009
        me=.04;sm=.46
    else:
        tint=np.array([145,142,127])
        wear=8*lo+6*med+2*hi+3*np.sin(X*.49)
        ox=np.clip(-med-.18,0,.55);wear-=ox*18
        h=np.sin(X*.49)*.002+hi*.003+med*.004
        me=.73;sm=.49
    color=tint[None,None,:]+wear[...,None]
    iy=(1-k//2)*N;ix=(k%2)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'SinkAlbedo.png',base);png(out/'SinkNormal.png',normal);png(out/'SinkMetallic.png',metal[::2,::2])
