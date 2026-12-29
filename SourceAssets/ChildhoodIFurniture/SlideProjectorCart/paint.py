"""Original 4-tile eight original projector/cart material atlas tiles atlas."""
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

spec=[([128,91,54],0,.29),([66,49,39],.03,.30),([82,101,93],.23,.38),
      ([39,40,37],.0,.16),([130,129,114],.71,.48),([139,106,65],.65,.46),
      ([37,69,76],.30,.88),([117,91,63],0,.19)]
for k,(tint,me,sm) in enumerate(spec):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    tint=np.array(tint)
    wear=7*lo+4.5*med+3*hi+1.4*grit
    h=med*.006+hi*.003+grit*.003
    if k==0:
        warp=noise(8,5)*10+3*np.sin(Y*.014)
        grain=np.sin((X+warp)*.24)+.45*np.sin((X+warp)*.85)+.32*np.sin((X+warp)*1.8)
        wear+=grain*5+noise(190,13)*3
        h+=grain*.005
    elif k==1:
        wear+=noise(70)*4
        chip=(med>.51)&(hi>.32)&(grit>.15);wear[chip]+=11
        h-=chip*.014
    elif k==2:
        chip=(med>.55)&(hi>.15)&(grit>.12);wear[chip]+=20
        wear+=noise(80)*4;h-=chip*.019
    elif k==3:
        wear+=noise(220)*2
        h+=np.sin(X*2*np.pi/17)*.002
    elif k in (4,5):
        wear=6*lo+5*med+2*hi+2.6*np.sin(X*.46)
        h+=np.sin(X*.46)*.002
        # Narrow scratches and aged metal wear rather than clean chrome.
        for i in range(24):
            cx,cy=rng.uniform(8,N-8,2);length=rng.uniform(8,34)
            mark=(abs(Y-cy)<.7)&(abs(X-cx)<length)
            wear[mark]+=rng.uniform(8,24)
    elif k==6:
        wear=4*lo+2*med
        # Dark real lens finish with gentle radial tint, no fake beam/glow.
        rr=np.sqrt(((X-N/2)/(N/2))**2+((Y-N/2)/(N/2))**2)
        wear+=5*np.cos(rr*np.pi);h*=.05
    else:
        wear+=1.2*np.sin(Y*2*np.pi/5)
        h+=np.sin(Y*2*np.pi/5)*.003
    color=tint[None,None,:]+wear[...,None]
    iy=(1-k//4)*N;ix=(k%4)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'ProjectorAlbedo.png',base);png(out/'ProjectorNormal.png',normal);png(out/'ProjectorMetallic.png',metal[::2,::2])
