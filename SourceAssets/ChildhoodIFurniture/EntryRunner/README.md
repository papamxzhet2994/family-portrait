# Entry runner / CHILDHOOD I
Original worn Soviet-apartment woven corridor runner. Legacy burgundy central field, dark brown binding and two ochre-gold longitudinal stripes are preserved; new faded traditional stepped medallions, quiet geometric end/border bands, actual directional wool weave and softened carpet edges. Real irregular cotton fringe bundles at each end replace the old sparse straight rods. Single continuous closed low-height textile surface; no collider, scripts or behavior. All authored texture/geometry made for this asset, no external artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/EntryRunner/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/EntryRunner/make_runner.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/EntryRunner/audit_runner.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/EntryRunner/render_comparison.py -- before /tmp/fp-runner-before.png` (and equivalent after command; add `detail` after output path for same-camera close end/fringe comparison).
- `python SourceAssets/ChildhoodIFurniture/EntryRunner/make_metadata.py` reproduces stable Unity metadata and material remap from the existing templates.

One static mesh 5,148 triangles, 15,444 finite valid UV corners, one explicit URP fabric material, 1024x2048 original albedo and normal with correct 2048px texture maximum in importer. Reimport of actual old/new FBXs verified exact legacy evaluated bounds within 2.71e-7m, no degenerate triangles (minimum area 1.80e-6m²), no open/nonmanifold edges after 0.1µm weld. Thirty-one ray samples cover central field, border and original raised longitudinal stripes, max old/new height delta 2.24e-8m. Original support surfaces .0245m (field), .018m (border) and .028m (stripe peak) unchanged; five backing floor probes within .15µm of zero. Fringe lowest point and total original .74 x 3.402286m bounds retained.

Seven serialized ordinary room uses: exchange, hall-clock, hall-shoes, living-set, televisions-single, televisions-twins, wardrobes (one dedicated floor slot each). None has added colliders/components; original FBX root Y=.00060850196m and parent transforms are untouched. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
