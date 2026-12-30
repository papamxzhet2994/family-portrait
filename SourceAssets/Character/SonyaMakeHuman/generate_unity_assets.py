import sys,json,re,uuid,shutil
from pathlib import Path
v=Path(sys.argv[1]);repo=v.parent.parent;st=v/'Integration';manifest=json.loads((v/'Source'/'export_manifest.json').read_text());mats=st/'Assets/_Game/Art/Materials/SonyaMakeHuman';tex=mats/'Textures';source=repo/'Assets/_Game/Art/Materials/FamilyV42';fbx=st/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx.meta'
def stable(path):return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/sonya-makehuman-v5/'+path).hex
def save(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf8',newline='\n')
def replace_texture(s,name,guid):
 return re.sub(r'(    - '+re.escape(name)+r':\n        m_Texture: )\{[^}]*\}',lambda m:m.group(1)+('{fileID: 2800000, guid: '+guid+', type: 3}' if guid else '{fileID: 0}'),s)
def folder(p):save(p.with_name(p.name+'.meta'),'fileFormatVersion: 2\nguid: '+stable(str(p.relative_to(st)).replace('\\','/'))+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
folder(mats);folder(tex);remaps=[]
for m in manifest['materials']:
 name=m['name'];stem=m['base'];g=stable('material/'+name);texture_ids={}
 for typ,f in m['textures'].items():
  p=tex/f;assert p.is_file();tg=stable('texture/'+f);texture_ids[typ]=tg
  template=(repo/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SisterSkin.jpg.meta').read_text()
  template=re.sub(r'guid: [0-9a-f]{32}',f'guid: {tg}',template,count=1)
  if typ=='normal':template=template.replace('sRGBTexture: 1','sRGBTexture: 0').replace('textureType: 0','textureType: 1')
  if m['alpha_clip'] and typ=='base':template=template.replace('alphaIsTransparency: 0','alphaIsTransparency: 1').replace('mipMapsPreserveCoverage: 0','mipMapsPreserveCoverage: 1').replace('alphaTestReferenceValue: 0.5','alphaTestReferenceValue: 0.42')
  save(p.with_name(p.name+'.meta'),template)
 template=(source/('Sonya_Short layered hair.mat' if m['alpha_clip'] else 'Sonya_Skin.mat')).read_text();template=re.sub(r'  m_Name: Sonya_[^\n]+','  m_Name: '+name,template,count=1);template=replace_texture(template,'_BaseMap',texture_ids.get('base'));template=replace_texture(template,'_MainTex',texture_ids.get('base'));template=replace_texture(template,'_BumpMap',texture_ids.get('normal'))
 if 'normal' in texture_ids:
  template=template.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP');template=re.sub(r'    - _BumpScale: [^\n]+','    - _BumpScale: '+str(m.get('normal_strength',1)),template)
 # Preserve authored roughness and texture, shader expects smoothness not roughness.
 template=re.sub(r'    - _Smoothness: [^\n]+',f"    - _Smoothness: {1-m['roughness']:.5f}",template)
 c=m['color'];srgb=lambda x:12.92*x if x<=.0031308 else 1.055*x**(1/2.4)-.055;rgb='{{r: {:.6f}, g: {:.6f}, b: {:.6f}, a: {:.6f}}}'.format(*(srgb(x) for x in c[:3]),c[3]);template=re.sub(r'    - _BaseColor: \{[^}]*\}','    - _BaseColor: '+rgb,template);template=re.sub(r'    - _Color: \{[^}]*\}','    - _Color: '+rgb,template)
 save(mats/(name+'.mat'),template);save(mats/(name+'.mat.meta'),f'fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 2100000\n');remaps.append(f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {name}\n    second: {{fileID: 2100000, guid: {g}, type: 2}}')
old=(repo/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx.meta').read_text();old=re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n'+'\n'.join(remaps)+'\n',old,flags=re.S);old=old.replace('    optimizeBones: 1','    optimizeBones: 0');assert 'guid: c71db20501b049bfbf8a7fae6a1c8d60' in old;save(fbx,old)
license='''# Sonya MakeHuman V5 — source and asset credits

This is the adult Sonya model approved by the project owner. V6 was rejected and is not included.

* Human base topology, official parametric targets, Mixamo Unity compatible rig, system assets (skin, eyes, brows, lashes, teeth, tongue, hair, denim and tee, sneakers): **MakeHuman Community**, official MPFB 2.0.18 system asset pack, **CC0 1.0**. https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html ; https://creativecommons.org/publicdomain/zero/1.0/ . Source archive: https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip .
* **Elvaerwyn — Hooded Sweat Jacket 1** (`elvs_hooded_sweat_jacket1`, `ladieshoodiedown1`), 2018-04-17. **Creative Commons Attribution 2.5 Sweden (CC BY 2.5 SE)**, https://creativecommons.org/licenses/by/2.5/se/ . Source: http://www.makehumancommunity.org/node/1450 ; official asset pack https://files.makehumancommunity.org/asset_packs/shirts02/shirts02_ccby.zip . Adapted, recolored dusty rose, tailored to Sonya's adult anatomy and rigged for FAMILY PORTRAIT. License information: https://static.makehumancommunity.org/assets/assetpacks/faq.html .

The GPL MPFB add-on is an authoring tool only, not bundled in the game. Use Blender 5.2 and official MPFB 2.0.18 extension from https://extensions.blender.org/ ; source scripts describe local input assets. New source does not replace the old project until approved integration.

## Technical
`MouthOpen` and `Blink` retained on body; lashes include a corresponding `Blink`. Masks removed helper and obscured body vertices while remapping exact original indices. Generic animation rig with 64 bones; original bone names and rest matrices retained. FBX uses original portrait exporter Y-up/-Z forward, meter units; root offset grounds the evaluated shoe soles. Native Unity validation and animation retarget must be completed separately.
'''
save(st/'Docs/SonyaMakeHuman.md',license)
# Preserve source C# byte encoding exactly, only insert ASCII attribution.
cs=repo/'Assets/_Game/Scripts/UI/MainMenuController.Cover.cs';data=cs.read_bytes();nl=b'\r\n' if b'\r\n' in data else b'\n'
needle=b'        private void StyleSettingsPages(Font font, Button back, Button controls, Button accessibility)';assert data.count(needle)==1
method='''        private void AddSonyaModelCredits()
        {
            var attribution = creditsPanel.transform.Find("Album / Attribution") as RectTransform;
            if (attribution == null || attribution.GetComponent<Text>() is not Text label) return;
            attribution.anchoredPosition = new Vector2(0, 47);
            attribution.sizeDelta = new Vector2(410, 98);
            label.fontSize = 12;
            label.text += "\\nSonya: MakeHuman Community (CC0)" +
                "\\nHooded Sweat Jacket 1 - Elvaerwyn (modified)" +
                "\\nCC BY 2.5 SE: creativecommons.org/licenses/by/2.5/se/" +
                "\\nmakehumancommunity.org/node/1450";
        }

'''.replace('\n',nl.decode()).encode('ascii');already_present=b'private void AddSonyaModelCredits()' in data
if not already_present:data=data.replace(needle,method+needle)
needle=b'            if (firstCreditsControl is Button creditsBack)';assert data.count(needle)==1;
if not already_present:data=data.replace(needle,b'            AddSonyaModelCredits();'+nl+needle)
p=st/'Assets/_Game/Scripts/UI/MainMenuController.Cover.cs';p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data)
print('DONE',len(remaps),len(list(tex.glob('*.png'))),'textures')
