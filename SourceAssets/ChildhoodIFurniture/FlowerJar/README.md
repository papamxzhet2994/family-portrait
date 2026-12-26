# FlowerJar — CHILDHOOD I
Original aged household turquoise glazed ceramic jar with actual hollow vessel wall, rounded foot, turned shoulder and rolled neck rim. The old opaque teal jar identity is retained rather than changing it to glass. Its three original spherical flower placeholders are now three individually cupped blossoms in their exact original colors and positions (coral, ochre, pale blue), with closed sculpted outer/inner petals, calyx and small pollen disk. Three curved stems enter the vessel and two understated small leaves add natural form within the old envelope. Original procedural glaze/petal texture, no imported assets, no new collider or runtime/gameplay changes.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/FlowerJar/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/FlowerJar/make.py
python SourceAssets/ChildhoodIFurniture/FlowerJar/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/FlowerJar/verify.py
```

Matched before/after `render.py` imports actual legacy/new FBX with identical Blender camera/light. Native Unity run not performed.

Audit:
- 7,056 triangles, 48 closed manifold welded components: 3 flowers ×14 parts, 3 stems, 2 small leaves, 1 vessel. One static renderer, one explicitly remapped URP material, one non-degenerate UV atlas; positive geometric and UV triangle areas. Petals and vessel use modest geometry and smooth shading.
- Exact legacy overall X [-.0855,.0705] m, Y ±.054 m, Z [0,.3485] m. Jar individual bounds X/Y ±.054, Z [0,.163] m; three blossom group envelopes matched separately. Colors maintain original spatial order.
- Five actual cavity rays reach recessed vessel floor at ~.010 m, rather than a fake opaque mouth cap. Five bottom support rays hit exact original zero tabletop contact.
- Legacy source GUID 14babf7a0b634593a8dbe07100a995e7 used in 8 nonboss Surface instances: photo-event (2), keepsake-room (2), gift-room (1), photographs-wall (3). Existing support heights .753/.953 m, slot rotations, selection and collisions unchanged.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
