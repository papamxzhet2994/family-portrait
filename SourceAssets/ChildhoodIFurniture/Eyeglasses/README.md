# Eyeglasses — CHILDHOOD I
Original intact household reading glasses, separate from the broken-glasses pickup. Continuous softly rounded warm tortoiseshell acetate eyewires, gently curved old brass bridge, two modeled small hinge connectors, integrated nose supports and dark acetate temples bent inward at their shaped ear tips. The original opened-back silhouette is retained, with a slight partial fold at the tips. Both intact optical lenses are individual closed mildly convex shapes, joined into a separate transparent renderer. No opaque fill, no excessive reflected glare, no new collider/gameplay/seed changes.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/Eyeglasses/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/Eyeglasses/make.py
python SourceAssets/ChildhoodIFurniture/Eyeglasses/metadata.py "$PWD"
blender -b -P SourceAssets/ChildhoodIFurniture/Eyeglasses/verify.py
```

Matched before/after `render.py` imports actual legacy/new FBX with identical Blender camera/light. Optional `--table-proof` places only a diagnostic patterned floor behind the lenses to demonstrate transparency. Native Unity run not performed.

Audit:
- Actual FBX global bounds match legacy X ±.097107604 m, Y [-.079490833,.065408692] m, Z [.006813903,.030292850] m, within 1.3e-8 m. Both real ear-tip supports at original minimum Z. Exact pivot and envelope maintained, preventing newly expanded neighboring prop bounds.
- 6,100 frame triangles and 2,552 lens triangles, two renderers, closed manifold welded geometry, positive geometric and UV triangle areas, explicit separate URP material remaps.
- Ten actual sight rays (five each lens aperture) clear the opaque frame entirely and meet only the convex optical lens. The clear material uses premultiplied transparent alpha .05, queue 3000, cull back, ZWrite off and disabled ShadowCaster/DepthOnly to avoid double-opacity or occluding other geometry. No reflection overlay.
- Legacy source GUID caca6d29cc3448598521f7c92192ef97 used in 13 nonboss Surface instances: hall-clock (1), televisions-single (1), photo-event (2), keepsake-room (2), gift-room (1), sonya-stacks (1), living-after (1), photographs-wall (3), hall-shoes (1). Existing variation groups are preserved.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
