"""Offline audit of tileable School assets and URP Lit mask bindings."""
import json,re,struct,subprocess,zlib,hashlib
from pathlib import Path
import SchoolIAuthor as a
from SchoolIPBR import TARGETS,N,texture_pair,bind,importer
BASE='cf7d7e6dfe6450a35e58f9af8d1b1b915c4b1b28';REPO=a.ROOT.parents[3];folder=a.ROOT/'Materials'
def old(path):return subprocess.check_output(['git','show',BASE+':'+str(path.relative_to(REPO))],cwd=REPO)
def guid(text):return re.search(r'(?m)^guid: (\w+)$',text)[1]
def decode(data):
    assert data[:8]==b'\x89PNG\r\n\x1a\n';n=8;chunks=[]
    while n<len(data):
        size=struct.unpack('>I',data[n:n+4])[0];tag=data[n+4:n+8];payload=data[n+8:n+8+size]
        assert zlib.crc32(tag+payload)==struct.unpack('>I',data[n+8+size:n+12+size])[0]
        if tag==b'IHDR':w,h,depth,kind,*_=struct.unpack('>IIBBBBB',payload)
        elif tag==b'IDAT':chunks.append(payload)
        n+=12+size
    c={2:3,6:4}[kind];assert (w,h,depth)==(N,N,8)
    scan=zlib.decompress(b''.join(chunks));row=w*c+1;assert len(scan)==h*row
    assert all(scan[i]==0 for i in range(0,len(scan),row))
    return c,b''.join(scan[i+1:i+row] for i in range(0,len(scan),row))
def stats(c,data):
    ranges=[[min(data[i::c]),max(data[i::c])] for i in range(c)]
    def delta(p,q):return sum(abs(data[p*c+k]-data[q*c+k]) for k in range(c))/c
    x=sum(delta(y*N,y*N+N-1) for y in range(N))/N
    y=sum(delta(x,x+N*(N-1)) for x in range(N))/N
    return ranges,[round(x,3),round(y,3)]
res=[]
for name in TARGETS:
    tex=folder/f'{name}.png';packed=folder/f'{name}-Surface.png';mat=folder/f'{name}.mat'
    texmeta=tex.with_name(tex.name+'.meta');packmeta=packed.with_name(packed.name+'.meta');s=mat.read_text();b=texmeta.read_text();p=packmeta.read_text()
    assert guid(b)==guid(old(texmeta).decode())==a.guid('Materials/'+tex.name)
    assert guid(p)==a.guid('Materials/'+packed.name)
    assert mat.with_name(mat.name+'.meta').read_bytes()==old(mat.with_name(mat.name+'.meta'))
    assert re.search(r'(?m)^    sRGBTexture: 1$',b) and re.search(r'(?m)^    sRGBTexture: 0$',p)
    for meta in (b,p):
        for check in ('enableMipMap: 1','filterMode: 2','aniso: 8','maxTextureSize: 512','textureCompression: 1','alphaIsTransparency: 0','wrapU: 0','wrapW: 0','wrapV: 0'):
            assert check in meta,(name,check)
    assert 'alphaSource: 1' in p
    for slot in ('MetallicGlossMap','OcclusionMap'):
        assert re.search(fr'(?m)    - _{slot}:\n        m_Texture: .*guid: {guid(p)}',s),(name,slot)
    assert '_METALLICSPECGLOSSMAP' in s and '_OCCLUSIONMAP' in s and '_NORMALMAP' not in s
    assert '    - _Smoothness: 1\n' in s and '    - _WorkflowMode: 1\n' in s
    # Shader, all other properties and existing material identity preserved.
    derived=bind(old(mat).decode(),guid(p),a.MATERIALS[name][3]);assert s==derived,name
    assert importer(old(texmeta).decode(),guid(b))==b and importer(old(texmeta).decode(),guid(p),True)==p
    c1,data1=decode(tex.read_bytes());c2,data2=decode(packed.read_bytes());assert c1==3 and c2==4
    ranges1,edge1=stats(c1,data1);ranges2,edge2=stats(c2,data2)
    # Alpha has meaningful smoothness diversity; AO is slight variation and
    # B unused. Edge differences bounded so repeat seams are not harsh.
    assert ranges2[3][1]-ranges2[3][0]>=10 and ranges2[1][0]>150 and ranges2[2]==[0,0]
    assert max(edge1)<16 and max(edge2)<8,(name,edge1,edge2)
    atex,amask=texture_pair(name);assert atex==tex.read_bytes() and amask==packed.read_bytes(),name
    res.append(dict(material=name,size=[N,N],albedo_ranges=ranges1,mask_ranges_RGBA=ranges2,albedo_wrap_mean_delta=edge1,mask_wrap_mean_delta=edge2,albedo_sha256=hashlib.sha256(atex).hexdigest(),mask_sha256=hashlib.sha256(amask).hexdigest()))
# All 29 base, 8 format, 3 shape room bakes and prefabs, library meshes,
# scene and gameplay files remain exactly untouched by the material pass.
for sub in ('Art','Rooms','Layout','Library'):
    assert subprocess.run(['git','diff','--quiet',BASE,'--',str((a.ROOT/sub).relative_to(REPO))],cwd=REPO).returncode==0,sub
print(json.dumps(dict(materials=len(res),textures=len(res)*2,format='512 RGB albedo sRGB + RGBA linear packed metallic/occlusion/smoothness',mesh_bakes_unchanged=40,estimated_win_bc1_bc3_mip_MiB=round(len(res)*N*N*(.5+1)*4/3/(1024**2),2),materials_detail=res),indent=2))
