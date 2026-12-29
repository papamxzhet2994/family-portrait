"""Original 4-tile old ticking / creased quilt / rusted iron / dark oak atlas."""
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
    if k==0 or k==1:
        weave=np.sin(X*2*np.pi/4.7)+np.sin(Y*2*np.pi/4.3)
        tint=np.array([165,145,111] if k==0 else [72,86,96])
        wear=11*lo+7*med+3*hi+2*grit+weave*1.2
        if k==0: wear+=3.8*np.cos(X*2*np.pi/28)+1.5*np.cos(X*2*np.pi/7)
        else:
            wear+=7*np.cos(X*2*np.pi/124)+5*np.cos(Y*2*np.pi/102)
            # Mottled worn centre, delicately visible period weave.
            wear-=np.clip(lo+.19,0,.7)*7
        h=weave*.003+hi*.007+med*.004
        me=.0;sm=.14
    elif k==2:
        tint=np.array([52,50,45])
        wear=12*lo+9*med+5*hi+3*grit
        oxide=(med>.25)&(hi>.14)
        chip=(med>.60)&(hi>.22)&(grit>.15)
        wear[oxide]-=3;wear[chip]+=28
        h=med*.012+grit*.008+hi*.009-chip*.02
        me=.48;sm=.38
    else:
        warp=noise(10,4)*10 + 3*np.sin(Y*.014)
        grain=np.sin((X+warp)*.25)+.38*np.sin((X+warp)*.9)+.48*np.sin((X+warp)*2.1)
        pores=noise(220,13)
        tint=np.array([78,49,32])
        wear=8*lo+6*med+3*hi+grain*6+pores*4
        h=grain*.006+pores*.009+med*.007
        me=.0;sm=.19
    color=tint[None,None,:]+wear[...,None]
    if k==1:
        border=np.exp(-((X-34)/4.3)**2)+np.exp(-((X-(N-35))/4.3)**2)
        thin=np.exp(-((X-44)/1.9)**2)+np.exp(-((X-(N-45))/1.9)**2)
        ends=np.exp(-((Y-26)/5.5)**2)+np.exp(-((Y-(N-27))/5.5)**2)
        color+=border[...,None]*np.array([29,26,17])+thin[...,None]*np.array([17,15,12])+ends[...,None]*np.array([17,16,12])
    if k==2:
        color[oxide]+=np.array([36,13,-1]);color[chip]+=np.array([4,8,12])
    iy=(1-k//2)*N;ix=(k%2)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'TwistedBedAlbedo.png',base);png(out/'TwistedBedNormal.png',normal);png(out/'TwistedBedMetallic.png',metal[::2,::2])
