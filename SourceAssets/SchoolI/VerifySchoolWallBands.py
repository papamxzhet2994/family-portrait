"""Offline regression for seated wall finishes on all school geometry variants.
Run from any directory: python SourceAssets/SchoolI/VerifySchoolWallBands.py.
Checks actual authoring path, generated native meshes and collision contract;
not a substitute for in-engine gameplay screenshots.
"""
from collections import Counter
from math import isclose
import SchoolIAuthor as a
import SchoolIRoomFormats as formats
import SchoolIRoomShapes as shapes
import SchoolIWallBands as bands
from SchoolIMeshIndex import decode_native_mesh
from RebakeSchoolIComposition import docs,materials
import re

records=[]
class Recorder:
    def __init__(self):self.boxes=[]
    def box(self,mat,x,y,z,w,h,d):self.boxes.append((mat,x,y,z,w,h,d))

def check_strip(axis,bound,inward,center,width,full,shaped,rec,kind):
    assert width>0 and inward in (-1,1)
    tangent=1 if axis=='x' else 3
    normal=3 if axis=='x' else 1
    extent_t=4 if axis=='x' else 6
    extent_n=6 if axis=='x' else 4
    first=rec.boxes[0]
    rear=inward*(first[normal]-bound)-first[extent_n]/2
    assert isclose(rear,.001 if shaped else -.006,abs_tol=1e-8),(kind,axis,bound,rear)
    for box in rec.boxes:
        # Every strip has width, height, volume and lies on the occupied side
        # except the intentional six-millimetre backing overlap.
        assert min(box[4:])>0
        assert inward*(box[normal]-bound)-box[extent_n]/2>=rear-1e-8
        assert abs(box[tangent]-center)+box[extent_t]/2<=width/2+1e-8
        if not full:assert box[2]+box[5]/2<=.431+1e-8,(kind,axis,bound,box)
        # No planar depth seam exactly coincides with the backing's front.
        if box is not first:assert not isclose(inward*(box[normal]-bound)+box[extent_n]/2,inward*(first[normal]-bound)+first[extent_n]/2,abs_tol=1e-7)
    records.append((kind,full,len(rec.boxes)))

old_dado,old_upper=bands.dado,bands.upper

def dado(mesh,axis,bound,inward,u,width,full,panel,skirting,cap,shaped=False):
    assert full==((axis=='x' and inward<0) or (axis=='z' and inward>0))
    rec=Recorder();old_dado(rec,axis,bound,inward,u,width,full,panel,skirting,cap,shaped)
    check_strip(axis,bound,inward,u,width,full,shaped,rec,'dado')
    old_dado(mesh,axis,bound,inward,u,width,full,panel,skirting,cap,shaped)

def upper(mesh,axis,bound,inward,u,width,frame,inner,mullions=False,shaped=False):
    assert (axis=='x' and inward<0) or (axis=='z' and inward>0),('upper panel on cutaway',axis,bound,inward)
    rec=Recorder();old_upper(rec,axis,bound,inward,u,width,frame,inner,mullions,shaped)
    check_strip(axis,bound,inward,u,width,True,shaped,rec,'upper')
    old_upper(mesh,axis,bound,inward,u,width,frame,inner,mullions,shaped)

bands.dado,bands.upper=dado,upper
for half in (4.25,5,6,7.6,8,10):
    for center,width in bands.spans(half):
        assert isclose(abs(center)-width/2,bands.DOOR_CLEARANCE,abs_tol=1e-8)
        assert isclose(abs(center)+width/2,half-bands.CORNER_CLEARANCE,abs_tol=1e-8)

checked=[]
def compare(path,data,kind,file_id=None):
    if path.startswith('Art/'):
        norm='\n'.join(line.rstrip() for line in data.splitlines())+'\n'
        asset=(a.ROOT/path).read_text()
        assert norm==asset,('non-reproducible wall mesh',path)
        mesh=decode_native_mesh(asset)
        assert mesh.vertex_count<65536 and len(mesh.indices)//3<=45000
        checked.append(path)
    elif path.startswith('Rooms/'):
        actual=docs((a.ROOT/path).read_text());generated=docs(data)
        # All published gameplay collider docs and original material ordering
        # exactly match the regenerated visual art recipe.
        physics=lambda d:{k:s for k,s in d.items() if 20000<=k<30000}
        assert physics(actual)==physics(generated),path
        assert materials(actual[10006])==materials(generated[10006]),path

a.write=compare;a.extraction=lambda *args: ''
for i,(room,_,kind,*_) in enumerate(a.ROOMS):a.art(room,i,kind)
for room in formats.FORMATS:formats.export(room)
for room,cutouts in shapes.CUTOUTS.items():
    mesh=shapes.build(room)
    for mat,faces in mesh.by_material.items():
        for face in faces:
            points=[(v[0],v[2]) for v in face]
            points.append(tuple(sum(v[k] for v in points)/len(points) for k in range(2)))
            for x,z in points:
                assert not any(l+1e-5<x<r-1e-5 and b+1e-5<z<t-1e-5 for l,b,r,t in cutouts),(room,mat,x,z)
    shapes.export(room)
assert len(set(checked))==40
print('Verified all',len(checked),'School room mesh assets; no shape art in voids; exact collider/slot recipes')
print('Wall band checks:',dict(Counter((kind,'full' if full else 'cutaway') for kind,full,n in records)), 'visual solids checked:',sum(n for _,_,n in records))
