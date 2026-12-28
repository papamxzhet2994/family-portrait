using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class CombatProjectile
    {
        private enum FamilyShot { None, Porcelain, Bobbin, Mirror, VacuumTube, Knuckle }
        private FamilyShot familyShot;
        private bool bossMirrorShot;

        private void BindFamilyShot()
        {
            familyShot = FamilyShot.None;
            bossMirrorShot = false;
            if (!hostile || usesMouthArt || pool == null) return;
            if (source.TryGetComponent<Stage02Enemy>(out var actor))
            {
                familyShot = actor.EnemyType switch
                {
                    Stage02Enemy.Archetype.Hollow => FamilyShot.Porcelain,
                    Stage02Enemy.Archetype.Twins => FamilyShot.Bobbin,
                    Stage02Enemy.Archetype.Reflection => FamilyShot.Mirror,
                    _ => FamilyShot.None
                };
            }
            else if (source.TryGetComponent<NoSignalBoss>(out _)) familyShot = FamilyShot.VacuumTube;
            else if (source.GetComponentInParent<Stage04BossEncounter>() is { } boss)
            {
                familyShot = boss.Variant switch
                {
                    0 => FamilyShot.Bobbin,
                    1 => FamilyShot.Mirror,
                    2 => FamilyShot.Knuckle,
                    _ => FamilyShot.None
                };
                bossMirrorShot = boss.Variant == 1;
            }
            if (familyShot != FamilyShot.None) meshView.sharedMaterial = AttackSolids.Finish;
        }

        // All offsets are in projectile space. The opaque core remains on the swept
        // collision centre through turns, slow time and reduced-effects settings.
        private void DrawFamilyShot()
        {
            var form = drawBuffer.Solids;
            form.Frame = Matrix4x4.identity;
            form.Strength = CombatVisuals.Flash(.49f);
            var ink = familyShot switch
            {
                FamilyShot.Mirror => new ShotInk(new Color(.2f,.17f,.29f),new Color(.57f,.44f,.74f),
                    new Color(.92f,.84f,1f)),
                FamilyShot.Bobbin => new ShotInk(new Color(.24f,.08f,.1f),new Color(.78f,.21f,.27f),
                    new Color(1f,.72f,.60f)),
                FamilyShot.Porcelain => new ShotInk(new Color(.18f,.31f,.29f),new Color(.45f,.73f,.65f),
                    new Color(.89f,.99f,.85f)),
                _ => OriginalInk
            };
            Color dark = CombatVisuals.Hazard(ink.Shadow);
            Color mid = CombatVisuals.Hazard(ink.Core);
            Color light = CombatVisuals.Hazard(ink.Edge);
            float detail = CombatVisuals.Density;
            float radius = size*(1f+.09f*CombatVisuals.DangerEdge);
            if (bossMirrorShot)
            {
                DrawBossMirror(form, radius, dark, mid, light);
                return;
            }
            if (motion == Motion.Impact)
            {
                float t = Mathf.Clamp01(phase/ImpactTime);
                if (familyShot==FamilyShot.VacuumTube)
                {
                    ReceiverParts.BurstTube(form,t,radius,hitBody,mid,light);
                    return;
                }
                float floor = -Mathf.Min(.35f,radius*.85f);
                form.Debris(Vector3.zero,t,radius*2.9f,radius*1.95f,radius*.36f,flightAge*7.9f,
                    CombatVisuals.Details(10,3),dark,light,floor);
                return;
            }

            var right = Vector3.right*radius;
            var up = Vector3.up*radius;
            var nose = Vector3.forward*radius;
            float rotation = phase*(ReducedFlashes ? 3f : 7f);
            if (familyShot == FamilyShot.Knuckle)
            {
                // A disembodied hand claws along the floor. Its palm is the swept core.
                float curl=.49f+.42f*Mathf.Sin(phase*18f);
                UninvitedProps.Hand(form,Vector3.zero,Vector3.forward,Vector3.right,radius,curl,1);
                if (detail>.01f)
                {
                    for (int i=0;i<CombatVisuals.Details(7);i++)
                    {
                        float t=Mathf.Repeat(phase*4.6f+i*.273f,1);
                        var p=right*((i%2==0?1:-1)*(.68f+t*.47f))-nose*(.3f+t*3.4f)+up*(3.25f*t*(1-t)-.86f);
                        form.Chip(p,right*(.23f*(1-t)),up*.14f,nose*.38f,dark,light);
                    }
                }
                return;
            }
            else if (familyShot == FamilyShot.VacuumTube)
            {
                var spin=Quaternion.AngleAxis(70+rotation*48f,Vector3.forward);
                ReceiverParts.Tube(form,Vector3.zero,spin,radius,mid,light);
                if (detail>.01f)
                {
                    var cathode=spin*right*.52f;
                    ReceiverParts.Spark(form,-nose*1.72f-cathode,-nose*1.72f+cathode,
                        phase*29,radius*.116f,light);
                }
                return;
            }
            else
            {
                bool mirror = familyShot==FamilyShot.Mirror;
                bool thread = familyShot==FamilyShot.Bobbin;
                var spin = Quaternion.AngleAxis(rotation*Mathf.Rad2Deg,Vector3.forward);
                form.Chip(Vector3.zero,spin*right*(mirror?1f:.79f),spin*up*(mirror?.67f:.85f),
                    nose*(thread ? 1.08f : 1.36f),dark,light);
                int count = mirror ? 3 : thread ? 2 : 4;
                for (int i=0; i<count; i++)
                {
                    float a = rotation+i*Mathf.PI*2/count;
                    Vector3 spoke = right*Mathf.Cos(a) + up*Mathf.Sin(a);
                    Vector3 tangent = up*Mathf.Cos(a) - right*Mathf.Sin(a);
                    if (mirror)
                        form.Chip(spoke*.82f-nose*.38f,tangent*.46f,spoke*.23f,nose*.85f,dark,mid);
                    else if (thread)
                    {
                        for (int j=0; j<=12; j++)
                        {
                            float u = j/12f;
                            float twist = a+u*5.2f;
                            var p = right*Mathf.Cos(twist)+up*Mathf.Sin(twist);
                            var dir = up*Mathf.Cos(twist)-right*Mathf.Sin(twist);
                            form.Ring(p*(.88f-.3f*u)+nose*(.64f-2.1f*u),dir-nose*.56f,radius*.14f,
                                Color.Lerp(light,mid,u),j==0,j==12);
                        }
                    }
                    else form.Arc(nose*.92f,spoke*1.15f-nose*.2f,spoke*.87f-nose*1.56f,
                        radius*.29f,light,mid,.71f,6);
                }
            }
            if (detail>.15f)
                for (int j=0;j<CombatVisuals.Details(5,0);j++)
                {
                    float t = Mathf.Repeat(phase*4.1f+j*.212f,1);
                    float a = 2.4f*j+rotation;
                    var offset = up*Mathf.Sin(a)+right*Mathf.Cos(a);
                    var p = offset*(.61f+.35f*t) - nose*(.89f+2.42f*t);
                    float s = .17f*Mathf.Sin(t*Mathf.PI);
                    form.Chip(p,right*s,up*s,nose*(s*2.3f),mid,light);
                }
        }
        // The boss throws a broad, faceted mirror splinter with a bright fracture line.
        // Its opaque core stays at the swept collision centre; secondary glass is decorative.
        private void DrawBossMirror(AttackSolids form, float r, Color dark, Color mid, Color light)
        {
            Vector3 right = Vector3.right * r, up = Vector3.up * r, forward = Vector3.forward * r;
            if (motion == Motion.Impact)
            {
                float t = Mathf.Clamp01(phase / ImpactTime);
                form.Strength *= Mathf.Lerp(1f, .08f, t);
                float spread = Mathf.Lerp(.42f, 2.65f, 1f - (1f - t) * (1f - t));
                int count = CombatVisuals.Details(9, 3);
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2.399963f + .37f;
                    Vector3 dir = new(Mathf.Cos(angle), .34f + .16f * (i % 3), Mathf.Sin(angle));
                    Vector3 spinAxis = Vector3.Cross(Vector3.up, dir).normalized;
                    Quaternion spin = Quaternion.AngleAxis((76f + i * 22f) * t, spinAxis);
                    Vector3 p = dir * (r * spread * (.66f + .10f * (i % 4))) +
                        up * (2.7f * t * (1f - t) - .62f * t * t);
                    float shrink = 1f - .74f * t;
                    form.Chip(p, spin * right * (.24f * shrink), spin * up * (.12f * shrink),
                        spin * forward * ((.42f + .12f * (i % 3)) * shrink), dark, light);
                }
                return;
            }

            // Restrained roll, rather than a flicker or unreadable spinning pixel.
            float roll = Mathf.Sin(phase * (ReducedFlashes ? 3f : 5f)) * 21f;
            Quaternion tilt = Quaternion.AngleAxis(roll, Vector3.forward);
            Vector3 across = tilt * right, ridge = tilt * up;
            form.Chip(Vector3.zero, across * 1.06f, ridge * .49f, forward * 1.38f, dark, light);
            form.Chip(across * .23f + ridge * .23f - forward * .12f,
                across * .36f, ridge * .15f, forward * 1.01f, mid, light);
            form.Arc(-across * .61f + ridge * .31f - forward * .78f,
                across * .16f + ridge * .36f, across * .63f + ridge * .15f + forward * .70f,
                r * .052f, mid, light, .7f, 5);
            // Jagged glints trail only behind the actual shot and never behind its muzzle.
            int flecks = CombatVisuals.Details(4);
            for (int i = 0; i < flecks; i++)
            {
                float back = r * (1.55f + i * .88f);
                if (back > travel) continue;
                float sign = (i & 1) == 0 ? -1f : 1f;
                Vector3 p = -Vector3.forward * back + across * (sign * (.46f + .09f * i)) +
                    ridge * (.18f * Mathf.Sin(i * 2.4f + phase * 3f));
                float fade = 1f - i / 5f;
                form.Chip(p, across * (.18f * fade), ridge * (.09f * fade),
                    forward * (.34f * fade), dark, mid);
            }
        }

    }
}
