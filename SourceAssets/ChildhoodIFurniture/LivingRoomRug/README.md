# LivingRoomRug — CHILDHOOD I
Original worn vintage apartment rug with muted wine, navy, teal and flax medallion pattern, small floral border motifs, woven thread relief normal map, hand-shaped irregular edges and individual short cotton tassels on both legacy short ends. One continuous woven rug body preserves all original pile-support heights without overlapping plates or raised ornamental clutter. One mesh and opaque URP Lit atlas/material with 2K albedo, metallic/smoothness and tangent-space weave normal maps.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/LivingRoomRug
python SourceAssets/ChildhoodIFurniture/LivingRoomRug/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/LivingRoomRug/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/LivingRoomRug/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-living-rug-proof
```

Actual legacy source is Z-up in Blender. Bounds (-1.6100000143,-1.23141002655,-.00060834305) to (1.6100000143,1.23138523102,.0260001272). Underlying body has true top support levels .018/.0245/.026 meters; they are recreated exactly in one continuous fabric surface. The actual old/new FBX pass 403 support-grid probes (including grouped sofa, armchair and coffee-table anchors) and 13 additional distinct zone checks.

6,628 triangles, 19,884 UV loops, minimum area 3.60e-7m². Twelve original Layer 9 non-collider Floor placements: nine nonboss (photo-event, challenge-rehearsal, gift-room, living-after, photographs-wall×2, playroom-rabbit, living-set, sonya-window), three boss arenas outside the art scope; scale and legacy local min-height compensation unchanged. No room prefabs edited.

Matched renders use actual legacy and authored FBX with identical lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
