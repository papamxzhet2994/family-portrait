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


spec=[([82,49,30],0,.25),([121,78,43],0,.30),([45,48,46],.62,.36),
      ([153,115,53],.72,.44),([55,86,66],0,.28),([69,94,91],.12,.62),
      ([39,66,79],0,.30),([95,64,43],.38,.33)]
for k,(tint,me,sm) in enumerate(spec):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    tint=np.array(tint)
    wear=7*lo+4.5*med+3*hi+1.4*grit
    h=med*.006+hi*.003+grit*.003
    if k in [0,1,4,6]:
        warp=noise(8,5)*10+3*np.sin(Y*.014)
        grain=np.sin((X+warp)*.24)+.45*np.sin((X+warp)*.85)+.32*np.sin((X+warp)*1.8)
        wear+=grain*5+noise(190,13)*3
        h+=grain*.005
        chip=(med>.45)&(hi>.32)&(grit>.15)
        if k in [4,6]:wear[chip]+=19;h-=chip*.013
    elif k in [2,3,7]:
        wear+=noise(70)*4
        chip=(med>.47)&(hi>.24)&(grit>.06);wear[chip]+=12
        h-=chip*.014
        if k==3:wear+=10*(lo>.5)-10*(med>.65)
    else:
        rr=np.sqrt(((X-N/2)/(N/2))**2+((Y-N/2)/(N/2))**2)
        wear=6*lo+2*med+3*np.cos(rr*np.pi)
        h*=.34
        stipple=np.sin(X*.98+med*2)*np.sin(Y*1.04+med)
        wear+=2.5*stipple
        h+=.004*stipple
    color=tint[None,None,:]+wear[...,None]
    iy=(1-k//4)*N;ix=(k%4)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'DoorAlbedo.png',base);png(out/'DoorNormal.png',normal);png(out/'DoorMetallic.png',metal[::2,::2])
