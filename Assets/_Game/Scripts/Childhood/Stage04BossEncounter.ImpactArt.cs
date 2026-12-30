using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private enum Flourish { Hand, Voice, Wave, Summon, Phase }
        private struct Mark
        {
            public Flourish Kind;
            public Vector3 Position, Heading;
            public float Start, Length, Opacity, Salt, Reach;
        }

        private readonly Mark[] impactMarks = new Mark[12];
        private int impactCursor;
        private AttackEffectMesh impactArt;
        private Transform impactRoot;

        private static readonly Color[] Surface = { new(.82f, .52f, .23f), new(.54f, .73f, .94f), new(.91f, .53f, .37f) };
        private static readonly Color[] Inner = { new(.98f, .77f, .46f), new(.92f, .81f, 1f), new(.94f, .77f, .64f) };

        private void Burst(Flourish kind, Vector3 position, Vector3 heading, float strength = 1f, float reach = 0f)
        {
            int index = impactCursor;
            impactCursor = (impactCursor + 1) % impactMarks.Length;
            impactMarks[index] = new Mark
            {
                Kind = kind, Position = position, Heading = heading.sqrMagnitude < .01f ? Vector3.forward : heading.normalized,
                Start = variant==2 ? clock : Time.time, Length = kind switch { Flourish.Phase => .50f,
                    Flourish.Wave => .39f, Flourish.Voice => .28f, _ => .37f },
                Opacity = Mathf.Clamp01(strength), Salt = (index + 1) * 2.399963f, Reach = reach
            };
        }

        private void ClearBossArt()
        {
            System.Array.Clear(impactMarks, 0, impactMarks.Length);
            impactArt?.Hide();
        }

        // Render only the portion of the thread that the swept damage test has reached.
        // Nothing leads the live hit, including at a clipped wall or short lane.
        private static void DrawTravelingThread(AttackSolids form, Lane lane, float progress)
        {
            Vector3 axis = Direction(lane.From, lane.To);
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            float span = Flat(lane.To - lane.From).magnitude;
            float half = lane.Width * .5f;
            float traveled = span * Mathf.Clamp01(progress);
            if (traveled < .025f || half <= .01f) return;
            Color dark = CombatVisuals.Hazard(new Color(.30f, .12f, .095f));
            Color silk = CombatVisuals.Hazard(new Color(.85f, .43f, .26f));
            Color bright = CombatVisuals.Hazard(Inner[0]);
            float thickness = Mathf.Min(.041f, Mathf.Min(half * .22f, traveled * .14f));
            float tail = Mathf.Max(thickness, traveled - span * .46f);
            float tip = traveled - thickness;
            if (tip <= tail) return;
            int strands = CombatVisuals.Details(3, 1);
            for (int strand = 0; strand < strands; strand++)
            {
                float offset = strands == 1 ? 0f : (strand / (float)(strands - 1) - .5f) * half * .78f;
                const int steps = 18;
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    float wave = Mathf.Sin(u * Mathf.PI * 10f + strand * 2.09f + progress * 9f);
                    float lateral = offset + wave * half * .18f * Mathf.Sin(Mathf.PI * u);
                    Vector3 p = lane.From + axis * Mathf.Lerp(tail, tip, u) + side * lateral +
                        Vector3.up * (.105f + .15f * Mathf.Sin(Mathf.PI * u) + .05f * wave * (1f - u));
                    float r = thickness * Mathf.Lerp(.38f, 1f, u);
                    form.Ring(p, axis, r, Color.Lerp(dark, strand % 2 == 0 ? bright : silk, .2f + .8f * u),
                        i == 0, i == steps, .86f);
                }
            }
            // An elongated snag at the swept head reads as the cutting thread itself, not another shot.
            float needle = Mathf.Min(.085f, traveled * .18f);
            Vector3 head = lane.From + axis * (traveled - needle) + Vector3.up * .13f;
            form.Chip(head, side * half * .48f, Vector3.up * Mathf.Min(.085f, half * .55f),
                axis * needle, dark, bright);
        }

        private void DrawBossArt()
        {
            float now = variant==2 ? clock : Time.time;
            bool anything = false;
            foreach (Mark mark in impactMarks)
                anything |= mark.Length > 0 && now - mark.Start < mark.Length;
            bool thread = threadLive && clock >= threadAt;
            // Other Me uses this existing volume-only impact mesh even during the real clone pose.
            // Do not create the shared ground tell mesh for this boss.
            float density = CombatVisuals.Density;
            bool mirrorAccents = variant == 1 && density > .01f &&
                ((rushing && Flat(body.position - rushFrom).sqrMagnitude > .0144f) ||
                    (echoesUntil > clock && echoBodies != null));
            if (!anything && !thread && !mirrorAccents)
            {
                impactArt?.Hide();
                return;
            }

            if (impactArt == null)
            {
                impactRoot = new GameObject("Boss impact effects", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                impactRoot.SetParent(transform, false);
                impactArt = new AttackEffectMesh(impactRoot, "Authored Childhood II boss accents", 1088);
            }

            impactArt.Begin();
            foreach (Mark mark in impactMarks)
            {
                if (mark.Length <= 0 || now - mark.Start >= mark.Length) continue;
                float age = Mathf.Clamp01((now - mark.Start) / mark.Length);
                float alpha = mark.Opacity * (1f - age) * (.28f + .32f * density);
                Vector3 p = mark.Position, forward = mark.Heading;
                var edge = CombatVisuals.Informative(AttackEffectMesh.Ink(Surface[variant], alpha * .72f));
                var vein = CombatVisuals.Informative(AttackEffectMesh.Ink(Inner[variant], alpha));
                if (density <= .001f) continue;
                var frame = impactRoot.worldToLocalMatrix * Matrix4x4.TRS(p,Quaternion.LookRotation(forward),Vector3.one);
                var shape = impactArt.Solids(frame,alpha*CombatVisuals.Flash(.4f));
                float size = (1f-age*age)*Mathf.Lerp(.48f,1f,density);
                if (variant == 2)
                {
                    float lift = mark.Kind switch
                    {
                        Flourish.Wave => .09f, Flourish.Phase => .92f, _ => .21f
                    };
                    shape.Debris(Vector3.up*lift,age,.84f,.51f,.079f,mark.Salt,
                        CombatVisuals.Details(mark.Kind==Flourish.Wave ? 4 : 11,2),edge,vein);
                    continue;
                }
                Vector3 up = Vector3.up, right = Vector3.right, outwards = Vector3.forward;
                if (mark.Kind==Flourish.Hand)
                {
                    float reach = mark.Reach > 0 ? mark.Reach : 1.24f;
                    var start = up*1.14f+outwards*.38f;
                    var tip = outwards*reach+up*.115f;
                    for (int j=0; j<7; j++)
                    {
                        float u = (j+1)/7f;
                        Vector3 pike = Vector3.Lerp(start,tip,u)+up*(.44f*Mathf.Sin(Mathf.PI*u));
                        Vector3 blade = Quaternion.Euler(0,0,66f*j+age*90f)*right;
                        shape.Chip(pike,blade*(size*.18f),Vector3.Cross(outwards,blade)*(.077f*size),
                            outwards*(size*.42f),edge,vein);
                    }
                    shape.Debris(tip,age,.78f,.51f,.071f,mark.Salt,CombatVisuals.Details(10,3),edge,vein);
                }
                else if (mark.Kind==Flourish.Voice)
                {
                    var center = up*.89f+outwards*(.29f+age*.64f);
                    for (int j=0; j<6; j++)
                    {
                        var spoke = Quaternion.Euler(0,0,j*60f+age*39f)*up;
                        var cross = Vector3.Cross(outwards,spoke);
                        var shard = center+spoke*(.16f+.33f*age);
                        shape.Chip(shard,cross*(.095f*size),spoke*(.14f*size),outwards*(.27f*size),edge,vein);
                    }
                }
                else
                {
                    float y = mark.Kind==Flourish.Phase ? 1.1f : .26f;
                    shape.Debris(up*y,age,.98f,.7f,.092f,mark.Salt,CombatVisuals.Details(14,3),edge,vein);
                }
            }

            if (thread)
            {
                var form = impactArt.Solids(impactRoot.worldToLocalMatrix,CombatVisuals.Flash(.6f));
                DrawTravelingThread(form, threadLane, threadProgress);
            }
            if (mirrorAccents) DrawOtherMeVolumeAccents(density);
            impactArt.Upload();
        }

        private void DrawOtherMeVolumeAccents(float density)
        {
            // A real, short three-dimensional wake limited to already-traversed space.
            // No rushTo, predicted endpoints, strips, or projected ground hazard shapes.
            if (rushing)
            {
                Vector3 travel = Flat(body.position - rushFrom);
                float distance = travel.magnitude;
                if (distance > .12f)
                {
                    Vector3 axis = travel / distance, side = Vector3.Cross(Vector3.up, axis);
                    float tail = Mathf.Min(.68f, distance);
                    var form = impactArt.Solids(impactRoot.worldToLocalMatrix,
                        density * CombatVisuals.Flash(.4f) * .46f);
                    Color dark = CombatVisuals.Informative(new Color(.29f, .22f, .33f));
                    Color glass = CombatVisuals.Informative(Surface[1]);
                    int count = CombatVisuals.Details(5, 2);
                    for (int i = 0; i < count; i++)
                    {
                        float u = (i + 1f) / (count + 1f);
                        float back = tail * Mathf.Lerp(.25f, .88f, u);
                        float axial = Mathf.Min(.075f, Mathf.Min(back, distance - back) * .36f);
                        if (axial <= .008f) continue;
                        float lateral = rushWidth * .19f * ((i & 1) == 0 ? -1f : 1f);
                        Vector3 at = body.position - axis * back + side * lateral +
                            Vector3.up * (.25f + .19f * (1f - u));
                        form.Chip(at, side * Mathf.Min(.082f, rushWidth * .12f),
                            Vector3.up * (.06f + .045f * (1f - u)), axis * axial, dark, glass);
                    }
                }
            }
            // Reflections shed a few glass fragments attached to their shoulder/head silhouette.
            // The real warm headset and the cold copies remain the identity clue; no rings or floor bars.
            if (echoesUntil <= clock || echoBodies == null) return;
            float fade = Mathf.Clamp01((echoesUntil - clock) / .30f);
            Color shadow = CombatVisuals.Informative(new Color(.16f, .22f, .31f));
            Color silver = CombatVisuals.Informative(new Color(.56f, .76f, .91f));
            var chips = impactArt.Solids(impactRoot.worldToLocalMatrix,
                fade * density * CombatVisuals.Flash(.30f) * .44f);
            foreach (Transform echo in echoBodies)
            {
                if (!echo.gameObject.activeSelf) continue;
                int count = CombatVisuals.Details(4, 2);
                for (int i = 0; i < count; i++)
                {
                    float wave = Mathf.Sin(clock * 5.2f + i * 2.4f);
                    float handed = (i & 1) == 0 ? -1f : 1f;
                    Vector3 at = echo.position + echo.right * handed * (.48f + .055f * wave) -
                        echo.forward * (.08f + .05f * (i % 3)) + Vector3.up * (.88f + .26f * i + .07f * wave);
                    chips.Chip(at, echo.right * (.055f + .025f * (i % 2)),
                        Vector3.up * (.10f + .025f * (i % 3)), echo.forward * .046f, shadow, silver);
                }
            }
        }
    }
}
