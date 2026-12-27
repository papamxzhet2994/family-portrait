using UnityEngine;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private static readonly Color AshCeramic = new(.76f,.93f,.84f);
        private static readonly Color SignalEnamel = new(.52f,.80f,1f);
        private static readonly Color ColdGlass = new(.73f,.64f,.99f);

        private void RenderChildhoodII(Matrix4x4 frame, in Burst burst, float t)
        {
            float density = CombatVisuals.Density;
            if (density <= .001f) return;
            float fade = 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1f,t));
            float weight = Mathf.Lerp(.38f,1f,density);
            var shape = inkMesh.Solids(frame,fade*weight*CombatVisuals.Flash(.39f));
            float reach = burst.Span;
            float scale = burst.Size;
            float seed = burst.Variation;
            float width = fade*weight;
            if (burst.Kind < EnemyAttackFx.IIDollSpring && reach < .08f) return;
            var hand = burst.Socket ? Quaternion.Inverse(burst.Rotation)*(burst.Socket.position-burst.Position)
                : new Vector3(-.2f,.57f,.12f);

            switch (burst.Kind)
            {
                case EnemyAttackFx.IIPuppetCut:
                {
                    // Taut, twisted copper strings recoil towards the wrist after each cut.
                    float side = hand.x<0 ? -1 : 1;
                    float end = reach*(1f-.76f*t*t);
                    for (int i=0; i<CombatVisuals.Details(3,1); i++)
                    {
                        float offset = (i-1)*.063f;
                        Vector3 wrist = hand+Vector3.right*(.34f*offset);
                        Vector3 bend = new(side*(.33f+.19f*t),.43f+offset+.34f*t,end*.62f);
                        Vector3 tip = new(offset*1.6f,.06f+offset+.31f*t,end);
                        shape.Arc(wrist,bend,tip,(i==0?.028f:.017f)*width,
                            i==0 ? Soot : Copper,i==0 ? Ivory : Ceramic);
                    }
                    shape.Debris(new Vector3(0,.09f,end*.86f),t,.25f,.31f,.031f,seed,
                        CombatVisuals.Details(6,1),Copper,Ivory,-.39f);
                    break;
                }
                case EnemyAttackFx.IITwinStriker:
                {
                    // Loose red fibres follow the fist, with a knot at the end of the lash.
                    float end = reach*(1-.64f*t*t);
                    for (int i=0; i<CombatVisuals.Details(3,1); i++)
                    {
                        float side = i==0 ? 1f : -.6f+i*.12f;
                        var p = new Vector3(.14f*side,.17f-.16f*t,end);
                        shape.Arc(hand,
                            new Vector3(side*(.33f-.21f*t),.42f+.18f*i,end*.56f),p,
                            (i==0?.052f:.023f)*width,Plum,Rose,.73f);
                        if (i==0) shape.Chip(p,Vector3.right*.074f*width,Vector3.up*.067f*width,
                            Vector3.forward*.14f*width,Plum,Ceramic);
                    }
                    break;
                }
                case EnemyAttackFx.IIGrudgeWake:
                {
                    // A broken plank springs from each footfall. Fragments settle under gravity.
                    int count = CombatVisuals.Details(11,3);
                    for (int i=0; i<count; i++)
                    {
                        float lane = (i+.5f)/count;
                        float side = (i%2==0 ? 1 : -1);
                        float f = Mathf.Clamp01((t-.072f*lane)*1.13f);
                        float a = seed+2.39996f*i;
                        float radius = scale*width*(.049f+.045f*Mathf.Abs(Mathf.Cos(a)));
                        float bounce = Mathf.Max(0,f-.74f)/.26f;
                        float lift = Mathf.Max(0,4f*f*(.74f-f))+.063f*4*bounce*(1-bounce);
                        var p = new Vector3(side*scale*(.29f+.61f*f),.024f+lift*(.41f+.29f*Mathf.Cos(a)),lane*reach);
                        Quaternion spin = Quaternion.Euler(185f*f+a*19f,34f*side*f,100f*a+200f*f);
                        shape.Chip(p,spin*Vector3.right*radius,spin*Vector3.up*(radius*.47f),
                            spin*Vector3.forward*(radius*3.1f),Soot,i%3==0 ? Ceramic : Ash);
                    }
                    break;
                }
                case EnemyAttackFx.IIHollowPulse:
                case EnemyAttackFx.IITwinReceiver:
                case EnemyAttackFx.IIReflectionBreak:
                {
                    bool mirror = burst.Kind == EnemyAttackFx.IIReflectionBreak;
                    bool twin = burst.Kind == EnemyAttackFx.IITwinReceiver;
                    Color light = mirror ? ColdGlass : twin ? SignalEnamel : AshCeramic;
                    Color dark = mirror ? Plum : twin ? Rose : new Color(.22f,.39f,.35f);
                    float radius = scale*(.22f+.58f*t);
                    int n = CombatVisuals.Details(mirror ? 9 : 6,2);
                    for (int i=0; i<n; i++)
                    {
                        float a = seed+i*2.39996f+t*(twin ? 3f : 1.1f);
                        var radial = new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
                        float z = Mathf.Min(reach,.12f+t*(.24f+.46f*(i%3)));
                        var center = radial*radius + Vector3.forward*z - Vector3.up*(.44f*t*t);
                        float r = scale*width*(mirror ? .105f : .087f);
                        var spin = Quaternion.AngleAxis(150*t,radial);
                        shape.Chip(center,spin*Vector3.Cross(radial,Vector3.forward)*r,radial*r*.63f,
                            spin*Vector3.forward*r*(twin ? 3.3f : 2f),dark,light);
                        if (twin && i<2)
                            shape.Arc(-radial*.06f,radial*.34f+Vector3.forward*z*.5f,center,
                                .017f*width,Plum,Rose);
                    }
                    break;
                }
                default:
                    float coil = scale*(burst.Kind==EnemyAttackFx.IIDollMark ? .38f : .68f);
                    int steps = CombatVisuals.Details(27,16);
                    for (int i=0;i<=steps;i++)
                    {
                        float u = (float)i/steps;
                        float a = 4.5f*Mathf.PI*u+seed+3*t;
                        var p = Ray(a)*(coil*(.55f+.4f*t)) + Vector3.up*(.06f+u*coil*(.56f+.54f*Mathf.Sin(t*Mathf.PI)));
                        shape.Ring(p,Ray(a+Mathf.PI*.5f)+Vector3.up*.12f,width*.041f,
                            Color.Lerp(Copper,Ivory,u),i==0,i==steps);
                    }
                    break;
            }
        }
    }
}
