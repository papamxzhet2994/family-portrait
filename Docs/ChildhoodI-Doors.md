# CHILDHOOD I doorway art

Four original styles: apartment wood (ordinary), barred reinforced door (boss), green counter-door (shop), warm decorated door (treasure). Each has separate full and cutaway leaf/frame FBX, a shared original PBR atlas, and the original door hinge pivot and full visual envelope. No procedural geometry is introduced into the aperture, and all physical prefabs remain intact.

The runtime assigns a consistent look to both endpoints of the real graph edge (Boss > Treasure > Shop > Ordinary, with concealed secret edges ordinary). Only the first Childhood floor replaces mesh and material slots. Existing lock indicators, colliders, swing, entry, camera, door lighting and bedroom transition are unchanged. The FBX importer stores unit conversion on the visual mesh child; the installer preserves that scale after comparing both metric envelopes.

Source and exact Blender FBX round-trip geometry audit: `SourceAssets/ChildhoodIDoors/`. Rebuild geometry with Blender's `--background --python build.py -- <resource-directory>`, rebuild atlas with `python paint.py <resource-directory>`, then verify the 16 models with `verify.py` via Blender. The `meta.py` helper accepts the template material directory, legacy FBX directory, and resource directory. No third-party artwork.

Native regression: imported full and cut door modules, all four cardinal orientations and exact visual/physical envelopes; 256 generated graphs; real room combat lock, clearance, open travel and reverse identity; later-floor visual isolation.
