using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private enum Flourish { Hand, Thread, Voice, Wave, Summon, Phase }
        private struct Mark
        {
            public Flourish Kind;
            public Vector3 Position, Heading;
            public float Start, Length, Opacity, Salt, Reach;
            public Transform Wrist;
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
            Transform wrist = null;
            if (kind == Flourish.Hand && rig is UninvitedSkin guest)
            {
                float side = Vector3.Dot(body.right,heading);
                wrist = guest.Wrist(Mathf.Abs(side)<.1f ? guest.LeadingSide : side<0 ? -1 : 1);
            }
            impactMarks[index] = new Mark
            {
                Kind = kind, Wrist = wrist, Position = position, Heading = heading.sqrMagnitude < .01f ? Vector3.forward : heading.normalized,
                Start = Time.time, Length = kind switch { Flourish.Phase => .50f,
                    Flourish.Wave => .39f, Flourish.Voice => .28f, Flourish.Thread => .31f, _ => .37f },
                Opacity = Mathf.Clamp01(strength), Salt = (index + 1) * 2.399963f, Reach = reach
            };
        }

        private void ClearBossArt()
        {
            System.Array.Clear(impactMarks, 0, impactMarks.Length);
            impactArt?.Hide();
        }

        private void DrawBossArt()
        {
            float now = Time.time;
            bool anything = false;
            foreach (Mark mark in impactMarks)
                anything |= mark.Length > 0 && now - mark.Start < mark.Length;
            bool thread = threadLive && clock >= threadAt;
            if (!anything && !thread)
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
            float density = CombatVisuals.Density;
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
                    if (mark.Kind == Flourish.Hand)
                    {
                        float reach = mark.Reach > 0 ? mark.Reach : 1.36f;
                        Vector3 anchor = mark.Wrist ? Quaternion.Inverse(Quaternion.LookRotation(forward)) *
                            (mark.Wrist.position-p) : new Vector3(0,1.33f,.54f);
                        // The three finger ridges collapse back along the committed lane.
                        for (int finger=-1; finger<=1; finger++)
                        {
                            float lane = finger*.155f;
                            Vector3 wrist = anchor+Vector3.right*(lane*.34f);
                            Vector3 knuckle = new(lane*.87f+anchor.x*.31f,.85f-.48f*age,reach*.68f);
                            Vector3 nail = new(lane,.084f,reach-.11f*Mathf.Abs(finger));
                            shape.Arc(Vector3.Lerp(wrist,knuckle,age),knuckle,nail,.079f*size,
                                new Color(.36f,.134f,.091f),vein,.73f);
                        }
                        shape.Debris(Vector3.forward*reach*.86f,age,.53f,.48f,.073f,mark.Salt,
                            CombatVisuals.Details(10,3),edge,vein);
                    }
                    else
                    {
                        float lift = mark.Kind switch
                        {
                            Flourish.Wave => .09f, Flourish.Phase => .92f, _ => .21f
                        };
                        shape.Debris(Vector3.up*lift,age,.84f,.51f,.079f,mark.Salt,
                            CombatVisuals.Details(mark.Kind==Flourish.Wave ? 4 : 11,2),edge,vein);
                    }
                    continue;
                }
                Vector3 up = Vector3.up, right = Vector3.right, outwards = Vector3.forward;
                if (mark.Kind==Flourish.Hand)
                {
                    float reach = mark.Reach > 0 ? mark.Reach : 1.24f;
                    var start = up*1.14f+outwards*.38f;
                    var tip = outwards*reach+up*.115f;
                    if (variant == 0)
                    {
                        // Three hinged hooks catch the boards and pull back towards the yoke.
                        for (int j=-1; j<=1; j++)
                        {
                            var offset = right*(j*.16f);
                            var joint = up*(.54f+.44f*age)+outwards*(reach*.72f)+offset;
                            var toe = Vector3.Lerp(tip+offset,joint,age*age);
                            shape.Arc(start,joint+up*.31f,joint,.079f*size,edge,vein,1,7);
                            shape.Arc(joint,joint+outwards*.84f,toe,.107f*size,edge,vein,.72f,7);
                        }
                    }
                    else
                    {
                        for (int j=0; j<7; j++)
                        {
                            float u = (j+1)/7f;
                            Vector3 pike = Vector3.Lerp(start,tip,u)+up*(.44f*Mathf.Sin(Mathf.PI*u));
                            Vector3 blade = Quaternion.Euler(0,0,66f*j+age*90f)*right;
                            shape.Chip(pike,blade*(size*.18f),Vector3.Cross(outwards,blade)*(.077f*size),
                                outwards*(size*.42f),edge,vein);
                        }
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
                else if (mark.Kind==Flourish.Thread)
                {
                    for (int j=-1; j<=1; j++)
                    {
                        var from = up*(.93f+.27f*j);
                        var knot = from+right*(.17f*j)+outwards*(.36f+age*.59f);
                        shape.Arc(from,from+right*(.36f*j)-up*(.51f*age),knot,.057f*size,edge,vein);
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
                var axis = Direction(threadLane.From,threadLane.To);
                var edge = Vector3.Cross(Vector3.up,axis)*(threadLane.Width*.5f);
                var hot = CombatVisuals.Hazard(Inner[0]);
                var cool = CombatVisuals.Hazard(Surface[0]);
                var head = Vector3.Lerp(threadLane.From,threadLane.To,threadProgress)+Vector3.up*.164f;
                var tail = Vector3.Lerp(threadLane.From,threadLane.To,Mathf.Max(0,threadProgress-.4f))+Vector3.up*.27f;
                for (int j=-1;j<=1;j++)
                {
                    form.Arc(tail,(tail+head)*.5f+edge*j+Vector3.up*.13f,head,.052f,cool,hot,1,6);
                    form.Arc(head-axis*.32f+edge*j,head+edge*j,head+axis*.08f,.072f,cool,hot,1,5);
                }
            }
            impactArt.Upload();
        }
    }
}
