"""Original 4-tile eight original dual tape editor material atlas tiles atlas."""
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
base=np.zeros((N*2,N*4,3));normal=np.zeros_like(base);metal=np.zeros((N*2,N*4,4))


spec=[([190,145,128],0,.72),([157,116,79],0,.16),([210,178,142],0,.16),
      ([39,31,27],0,.48),([106,65,37],0,.30),([79,47,30],0,.25),
      ([104,92,67],.35,.35),([179,115,103],0,.65)]
for k,(tint,me,sm) in enumerate(spec):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    tint=np.array(tint)
    wear=7*lo+4.5*med+3*hi+1.4*grit
    h=med*.006+hi*.003+grit*.003
    if k==0 or k==7:
        # Aged glaze: subtle mottling and isolated hairline crazing, not a dirty
        # monster. Glaze itself remains smooth enough for real specular highlights.
        d1=np.full((N,N),1e20);d2=np.full((N,N),1e20)
        for cx,cy in rng.uniform(0,N,(42,2)):
            d=(X-cx)**2+(Y-cy)**2
            d2=np.minimum(d2,np.maximum(d1,d));d1=np.minimum(d1,d)
        edge=(np.sqrt(d2)-np.sqrt(d1))<.8
        edge &= (lo+.3*med>.10)
        wear=9*lo+4*med+1.5*hi-edge*8
        h=med*.0015+hi*.0006-edge*.0007
    elif k in [1,2]:
        pore=(hi>.44)&(grit>.19)
        wear+=7*hi+4*grit+pore*(-8)
        h+=hi*.008+grit*.005-pore*.008
    elif k in [4,5]:
        warp=noise(8,5)*11+3*np.sin(Y*.011)
        grain=np.sin((X+warp)*.23)+.48*np.sin((X+warp)*.85)+.32*np.sin((X+warp)*1.8)
        wear+=grain*6+noise(190,13)*3
        h+=grain*.005
    elif k==6: wear+=noise(80)*4
    else:
        wear=2*lo+med
        h*=.05
    color=tint[None,None,:]+wear[...,None]
    iy=(1-k//4)*N;ix=(k%4)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'PiggyAlbedo.png',base);png(out/'PiggyNormal.png',normal);png(out/'PiggyMetallic.png',metal[::2,::2])
