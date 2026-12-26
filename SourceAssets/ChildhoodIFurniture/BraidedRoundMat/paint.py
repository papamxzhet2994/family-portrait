"""Paint original textile fibers: yarn twist, broad multi-color rag strips,
hand-sewn herringbone plaits, dusty variable thread colors and worn edging."""
from PIL import Image,ImageFilter
import numpy as np
from pathlib import Path
import sys
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(6004)
N=2048;ROWS=15;R=.645
Y,X=np.mgrid[0:N,0:N].astype(np.float32)
x=((X/(N-1)-.5)/.486)*R;y=((.5-Y/(N-1))/.486)*R
a=np.arctan2(y,x);r=np.sqrt(x*x+y*y);t=np.clip(r/R,0,1.05)
w=np.pi*2/22;q=np.abs((a+w/2)%w-w/2);edge=R*np.cos(w/2)/np.cos(w/2-q)
# invert the mesh radial waviness and polygon compression
for _ in range(4):
    warped=t*(R+(edge-R)*t**10)+.0023*np.sin(5*a+.8)*np.sin(np.pi*t)+.0018*np.sin(9*a-.5)*np.sin(np.pi*t)**2
    t=np.clip(t+(r-warped)/R,0,1.06)
b=t*ROWS;row=np.clip(b.astype(int),0,ROWS-1);phase=b%1
# Original softly faded brick/cream/sage/brown rag colors.
palette=np.array([(135,106,82),(124,147,132),(170,159,127),(142,113,82),(162,87,74),
 (132,155,145),(180,164,137),(141,110,81),(155,86,74),(128,150,137),
 (167,154,124),(140,110,81),(159,91,78),(125,148,136),(158,125,94)],dtype=np.float32)
color=palette[row]*.66
# Woven braid: each of two staggered herringbone plaits comprises actual
# shaped folded cloth segments. Rounded ends tuck beneath their neighbours
# with a narrow low-contrast channel between the raised rag ribbons.
along=a*np.maximum(r,.012)
s=along/.022;u=phase
half=np.where(u<.5,2*u,2*(1-u))
warp=s+1.00*half+.07*np.sin(14*a+row)
cell=np.floor(warp);alongf=warp-cell
# weave crossover seam, rounded twisted textile surface
cross=np.abs(alongf-.5)
pill=np.sqrt(np.clip(1-(cross/.5)**4,0,1))*np.sqrt(np.clip(1-((half-.5)/.56)**4,0,1))
rounding=15.0*(pill-.65)
seams=np.exp(-((cross-.5)/.061)**2)*18
# longitudinal microfibres / thread bundles following the braided strips,
# with a second diagonal fine weave to give recognizable textile at close up
fiber_coord=half*23 + alongf*2.7
fibers=3.0*np.sin(2*np.pi*fiber_coord)+1.4*np.sin(2*np.pi*(fiber_coord*1.52+cell*.29))
warp_threads=2.3*np.sin(2*np.pi*(alongf*12-half*2.5))
coarse=np.array(Image.fromarray(rng.integers(30,225,(44,44),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC)).astype(np.float32)-127
fuzz=rng.normal(0,3.0,(N,N)).astype(np.float32)
pale=7.5*np.sin(cell*2.614+row*.61)+4*np.sin(cell*.99-row*.7)
weave=rounding-seams+fibers+warp_threads+pale+coarse*.085+fuzz
# Narrow hem stitches at coil midline and touching adjacent coil edges.
weave-=np.exp(-((u-.5)/.036)**2)*8
seam=1.0-np.clip(np.minimum(phase,1-phase)*16,0,1)
weave-=seam*21
# Soft lighter interlacing seam, in an alternating cadence.
weave+=np.exp(-((alongf-.17)/.09)**2)*np.sin(np.pi*half)*5
# Wear and palette variation at compressed edge. Retain all edge pixels for
# UV safety, with soft natural strand color rather than artificial halo.
weave+=np.clip((t-.945)*70,0,4)
rgb=np.clip(color+weave[:,:,None],0,255).astype(np.uint8)
Image.fromarray(rgb).resize((1024,1024),Image.Resampling.LANCZOS).save(out/'MatAlbedo.png',optimize=True)
surface=np.zeros((N,N,4),np.uint8);surface[:,:,1]=255;surface[:,:,3]=np.clip(28+weave*.26,17,48).astype(np.uint8)
Image.fromarray(surface).resize((512,512),Image.Resampling.BOX).save(out/'MatSurface.png',optimize=True)

# Physical tangent-space weave relief (meters). The braided broad textile
# rolls across each strand; thread bundles soften it rather than embossing
# hard blocks. Direct gradient in XY, +Y tangent-space (OpenGL convention).
height=.0015*pill-.00038*np.exp(-((cross-.5)/.08)**2)-.00038*np.exp(-((u-.5)/.052)**2)-.00045*seam
height+=.00010*np.sin(2*np.pi*fiber_coord)+.00006*np.sin(2*np.pi*(alongf*12-half*2.5))+.00004*coarse/60
spacing=R/(.486*(N-1))
dy,dx=np.gradient(height,spacing,spacing)
nx=-dx;ny=dy;nz=np.ones_like(nx)
norm=np.sqrt(nx*nx+ny*ny+nz*nz)
normal=np.clip((np.stack([nx/norm,ny/norm,nz/norm],axis=2)*.5+.5)*255,0,255).astype(np.uint8)
normal=np.array(Image.fromarray(normal).resize((1024,1024),Image.Resampling.BOX)).astype(np.float32)/127.5-1
normal/=np.linalg.norm(normal,axis=2,keepdims=True)
Image.fromarray(np.clip((normal*.5+.5)*255,0,255).astype(np.uint8)).save(out/'MatNormal.png',optimize=True)
