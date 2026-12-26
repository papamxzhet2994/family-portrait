# RecordSleeve — CHILDHOOD I
Original worn household cardboard record jacket with actual slim open mouth, separately folded paper panels and three closed seams, a subtly sagged mouth lip and worn corners. The old Household atlas cover depicts an abstract slate/teal two-mountain silhouette, ochre sun and three cream graphic rules. The new authored high-resolution reprint retains that same abstract motif, color identity and original UV orientation, with subtle printed grain, ring rub and corner crease. No existing commercial album cover, artist name, recording or music is introduced. Original protruding dark vinyl disk and center label remain at their exact old positions, with authored concentric groove texture.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/RecordSleeve/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/RecordSleeve/make.py
python SourceAssets/ChildhoodIFurniture/RecordSleeve/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/RecordSleeve/verify.py
```

Matched before/after `render.py` imports actual legacy/new FBX with identical Blender camera/light; `render_opening.py` supplies matched lower opening-detail view. Native Unity run not performed. No runtime/gameplay changes.

Audit:
- 5,084 triangles, seven closed manifold welded components, one explicit URP material and non-degenerate UV atlas; no zero-area geometric or UV triangles.
- Exact legacy global X [-.224,.1575] m, Y ±.1575 m, Z [.0005,.0195] m, including exact support and broad top thickness. Five actual support rays; top panel at old maximum.
- Old protruding vinyl center (-.080,.008) and radius .144 m, Z .006–.010, and label radius .043 m, Z .010–.012, each actual component envelope separately matched. Side ray confirms original exposed vinyl edge at X=-.224.
- Three actual left-mouth rays above record/label pass through open sleeve to closed far spine; no fake solid cubic sleeve.
- Legacy source GUID 241ec9509e2f4f07af6a688af494ada7 used in 9 nonboss source instances: televisions-single (2), curse-faded-mirror (1), sonya-stacks (1), living-after (1), televisions-twins (2), lost-corner (1), living-set (1). Existing Floor/Surface variation and static fit preserved.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
