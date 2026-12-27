using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class CombatProjectile
    {
        private enum FamilyShot { None, Porcelain, Bobbin, Mirror, VacuumTube, Knuckle }
        private FamilyShot familyShot;

        private void BindFamilyShot()
        {
            familyShot = FamilyShot.None;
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
                familyShot = boss.Variant switch
                {
                    0 => FamilyShot.Bobbin,
                    1 => FamilyShot.Mirror,
                    2 => FamilyShot.Knuckle,
                    _ => FamilyShot.None
                };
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
            if (motion == Motion.Impact)
            {
                float t = Mathf.Clamp01(phase/ImpactTime);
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
                // Three curled knuckles push out of the boards, shedding small chips.
                for (int i=-1; i<=1; i++)
                {
                    float lift = .19f*Mathf.Sin(phase*17f+i*1.2f);
                    var p = right*(i*.62f)+up*lift;
                    form.Arc(p-nose*1.23f-up*.48f,p+up*1.47f,p+nose*(1f-.21f*Mathf.Abs(i))-up*.34f,
                        radius*.39f,dark,light,1.14f,7);
                }
            }
            else if (familyShot == FamilyShot.VacuumTube)
            {
                form.Ring(-nose*1.44f,Vector3.forward,radius*.48f,dark,true,false);
                form.Ring(-nose*.73f,Vector3.forward,radius*.87f,mid,false,false);
                form.Ring(nose*.41f,Vector3.forward,radius*.93f,light,false,false);
                form.Ring(nose*1.06f,Vector3.forward,radius*.49f,mid,false,true);
                for (int i=-1;i<=1;i++)
                    form.Arc(right*i*.33f-nose, right*i*.6f-nose*1.73f, right*i*.63f-nose*2.5f,
                        radius*.12f,light,mid,1f,4);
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
    }
}
