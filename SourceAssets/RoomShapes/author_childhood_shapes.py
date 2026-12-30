#!/usr/bin/env python3
"""Author alternate Childhood room arrangements, preserving the original prefab IDs.
Run from project root. The shared RoomShapeShell clips the real inherited modular
shell at runtime, using the corner rectangle list stored on each RoomTemplate.
The copies below preserve every existing component, child, GUID dependency and
seedable dressing slot; select groups move as units rather than resize furniture.
"""
from pathlib import Path
import hashlib
import re

ROOT = Path('Assets/_Game/Floors')
CORNERS = {
    'NW': (-8, 2.75, -4, 6), 'NE': (4, 2.75, 8, 6),
    'SW': (-8, -6, -4, -2.75), 'SE': (4, -6, 8, -2.75),
}
# Local native Transform ids and nested PrefabInstance ids are stable in the
# source prefabs. Record original X/Z in review if a source redesign changes a slot.
RECIPES = {
    ('ChildhoodI','hall-shoes'): (['NW'], {
        8235101941919906612: (-2.85, 4.93), # move doorway belongings as a complete group
    }, {}),
    ('ChildhoodI','hall-clock'): (['SW','SE'], {
        5008588419969227655: (5.22, -1.62), # bench clear of clipped front wing
        8706571088209779581: (2.78, -4.02), # newspaper
        9068760585378226483: (-2.83, -4.64), # folding chair
        5848009392218466548: (-2.70, -3.64), # rug below left vignette
    }, {}),
    ('ChildhoodII','ch2-stretched-hall'): (['NW','NE','SW','SE'], {
        3897915605613742338: (-5.35, 1.65), # original local lamp near recessed wall
    }, {
        1129151154763824649: (4.70, 2.42), # radiator parallel to retained return, inherits approved yaw
        1194959352660917387: (-6.55, 2.32), # key rail at inner return
        2025100456017034863: (-2.88, 4.87), # rear frame stays in north wing
        2773380016717265090: (-2.86, -1.9), # torn insulation
        3112648530692766457: (2.55, -1.30), # water path
        5369479786188082437: (-2.4, -1.48), # rug wholly in retained floor
        6117440529322351690: (-4.65, 2.06), # sequence meter
        6767777056196102875: (5.6, 1.45), # soft toy off new cutaway
        6868823030302764211: (2.55, 4.10), # shutters and collider stay inside north wing
        7404965238063681931: (6.20, 2.40), # frame against return
        8396464601487491663: (-5.35, 2.40), # frame against return
    }),
    ('ChildhoodII','ch2-unwound-toyroom'): (['NE','SW'], {}, {
        3449208582742407324: (-5.10, -1.72), # chair within west wing
        6394467987001504649: (2.60, 4.65), # puppet booth with its solid body
        6773125991533266509: (5.15, 1.47), # chest lid inside east wing
        8701106229379036713: (-2.66, -4.40), # ribbon crate in southern wing
    }),
}

def guid(path):
    return hashlib.sha256(('FamilyPortrait:shape:' + str(path)).encode()).hexdigest()[:32]

def ref(fileid, gid):
    return f'{{fileID: {fileid}, guid: {gid}, type: 3}}'

def rewrite_native(doc, x, z):
    return re.sub(r'(m_LocalPosition: \{x: )[^,]+(, y: [^,]+, z: )[^}]+',
        lambda m: f'{m[1]}{x}{m[2]}{z}', doc, count=1)

def rewrite_instance(doc, x, z):
    doc,n = re.subn(r'(propertyPath: m_LocalPosition.x\n\s+value: )[^\n]+', lambda m:f'{m[1]}{x}',doc,count=1)
    assert n == 1
    doc,n = re.subn(r'(propertyPath: m_LocalPosition.z\n\s+value: )[^\n]+',lambda m:f'{m[1]}{z}',doc,count=1)
    assert n == 1
    return doc

for (floor, name), (corners, native, instances) in RECIPES.items():
    base = ROOT / floor
    source = base / 'Rooms' / (name+'.prefab')
    dest = base / 'Rooms' / (name+'-shape.prefab')
    s = source.read_text()
    count = set()
    def move(m):
        kind, ident, body = int(m[1]), int(m[2]), m[3]
        if ident in native:
            assert kind==4
            body2=rewrite_native(body,*native[ident]); count.add(ident)
        elif ident in instances:
            assert kind==1001
            body2=rewrite_instance(body,*instances[ident]); count.add(ident)
        else: return m[0]
        return m[0][:-len(body)] + body2
    result=re.sub(r'--- !u!(\d+) &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)',move,s,flags=re.S)
    assert count == set(native)|set(instances),(name,count)
    dest.write_text("\n".join(line.rstrip() for line in result.splitlines()) + "\n")
    gid=guid(dest)
    dest.with_suffix('.prefab.meta').write_text(f'fileFormatVersion: 2\nguid: {gid}\nPrefabImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    layout=base/'Layout'/(name+'.asset')
    text=layout.read_text()
    original=re.search(r'^  environment: \{fileID: (-?\d+), guid: ([a-f0-9]{32}), type: 3\}$',text,re.M)
    assert original
    fields='\n  shapeEnvironment: '+ref(original[1],gid)+'\n  shapeCutouts:\n' + '\n'.join('  - {x: %s, y: %s, z: %s, w: %s}' % CORNERS[c] for c in corners)
    text=re.sub(r'\n  shapeEnvironment: [^\n]+\n  shapeCutouts:(?:\n  - [^\n]+)+','',text)
    text=text.replace(original[0],original[0]+fields,1)
    layout.write_text(text)
    print(name,gid,','.join(corners),'moves',len(count))
