using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class CombatProjectile
    {
        private enum FamilyShot { None, Porcelain, Bobbin, Mirror, VacuumTube, Knuckle, Lens }
        private FamilyShot familyShot;
        private bool bossMirrorShot;
        private static readonly float[] BobbinZ={-.96f,-.79f,-.52f,-.39f,.39f,.52f,.79f,.96f};
        private static readonly float[] BobbinR={.92f,1f,1f,.57f,.57f,1f,1f,.92f};
        private static readonly float[] LensZ={-.78f,-.65f,-.48f,.35f,.48f,.66f,.84f};
        private static readonly float[] LensR={.63f,.93f,.96f,.96f,.89f,.72f,.42f};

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
                    Stage02Enemy.Archetype.Viewfinder => FamilyShot.Lens,
                    _ => FamilyShot.None
                };
            }
            else if (source.TryGetComponent<NoSignalBoss>(out _)) familyShot = FamilyShot.VacuumTube;
            else if (source.GetComponentInParent<Stage04BossEncounter>() is { } boss)
            {
                familyShot = boss.Variant switch
                {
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
                FamilyShot.Lens => new ShotInk(new Color(.18f,.19f,.20f),new Color(.25f,.56f,.76f),
                    new Color(.78f,.94f,.99f)),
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
                // Three physical objects and the camera's optical slug: all retain a
                // closed solid core on the actual projectile's collision centre.
                if (familyShot==FamilyShot.Bobbin)
                {
                    // Wooden flanges, thick wound red yarn and a short loose thread
                    // instead of the earlier shared octahedral shard silhouette.
                    for(int i=0;i<BobbinZ.Length;i++)
                        form.Ring(nose*BobbinZ[i],Vector3.forward,radius*BobbinR[i],i is 3 or 4 ? mid : dark,
                            i==0,i==BobbinZ.Length-1);
                    for(int i=0;i<2;i++)
                    {
                        int steps=16;
                        for(int j=0;j<=steps;j++)
                        {
                            float u=j/(float)steps,a=rotation+i*Mathf.PI+u*5f*Mathf.PI;
                            Vector3 p=(right*Mathf.Cos(a)+up*Mathf.Sin(a))*.69f+nose*(.51f-1.02f*u);
                            Vector3 dir=up*Mathf.Cos(a)-right*Mathf.Sin(a)-nose*.14f;
                            form.Ring(p,dir,radius*.14f,Color.Lerp(mid,light,.48f),j==0,j==steps);
                        }
                    }
                    if(detail>.1f)
                    {
                        float back=Mathf.Min(radius*2.3f,travel);
                        if(back>.03f)
                            form.Arc(-nose*.71f,right*.42f-Vector3.forward*back*.56f,
                                -Vector3.forward*back, radius*.11f,mid,light,1f,8);
                    }
                }
                else if (familyShot==FamilyShot.Lens)
                {
                    // Brass camera lens with a thick blue glass centre. The glass itself
                    // flies as a little cylinder rather than the old generic flash sprite.
                    for(int i=0;i<LensZ.Length;i++)
                        form.Ring(nose*LensZ[i],Vector3.forward,radius*LensR[i],
                            i>=5?light:i is 1 or 4?mid:dark,i==0,i==LensZ.Length-1);
                    form.Chip(nose*.55f,right*.43f,up*.43f,nose*.38f,mid,light);
                }
                else if (familyShot==FamilyShot.Porcelain)
                {
                    // Hollow throws a heavy, irregular ceramic tooth with a glossy
                    // broken tip and raised cracks. Distinct from Reflection's glass.
                    var tilt=Quaternion.AngleAxis(Mathf.Sin(rotation)*24f,Vector3.forward);
                    form.Chip(Vector3.zero,tilt*right*.89f,tilt*up*.77f,nose*1.38f,dark,light);
                    form.Chip(nose*.22f+tilt*right*.27f,tilt*right*.41f,tilt*up*.42f,nose*.83f,mid,light);
                    for(int i=0;i<3;i++)
                    {
                        float a=rotation+i*2.0944f;
                        Vector3 spoke=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                        form.Arc(nose*.63f+spoke*.38f,spoke*.91f-nose*.10f,
                            spoke*.53f-nose*.81f,radius*.095f,dark,mid,.71f,7);
                    }
                }
                else
                {
                    // A wide, thin shard has both faces and a ragged bevel; the
                    // raised split is visible without bloom or screen-space glints.
                    float roll=Mathf.Sin(rotation*.74f)*.53f;
                    var tilt=Quaternion.AngleAxis(roll*Mathf.Rad2Deg,Vector3.forward);
                    Vector3 wide=tilt*right, ridge=tilt*up;
                    form.Chip(Vector3.zero,wide*1.10f,ridge*.54f,nose*1.37f,dark,light);
                    form.Chip(wide*.30f-ridge*.18f-nose*.22f,wide*.39f,ridge*.25f,nose*.96f,dark,mid);
                    form.Arc(-wide*.55f+ridge*.25f-nose*.63f,ridge*.42f,
                        wide*.57f+ridge*.16f+nose*.72f,radius*.078f,mid,light,.70f,7);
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
