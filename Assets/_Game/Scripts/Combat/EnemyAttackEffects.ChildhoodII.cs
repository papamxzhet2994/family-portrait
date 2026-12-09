using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private static readonly Color LacquerGlow = new(.93f, .66f, .36f);
        private static readonly Color AshCeramic = new(.72f, .93f, .86f);
        private static readonly Color SignalEnamel = new(.52f, .80f, 1f);
        private static readonly Color ColdGlass = new(.71f, .62f, .99f);

        private void RenderChildhoodII(Matrix4x4 frame, in Burst burst, float t)
        {
            // Decorative meshes only; the precise floor warnings are a different renderer and remain enabled.
            float density = CombatVisuals.Density;
            if (density <= .001f)
                return;
            float age = 1f - t;
            float ink = (1f - t * t) * Mathf.SmoothStep(0f, 1f, 1.65f * age) * Mathf.Lerp(.38f, 1f, density);
            ink *= CombatVisuals.Flash(.40f);
            float reach = burst.Span;
            float scale = burst.Size;
            float seed = burst.Variation;
            switch (burst.Kind)
            {
                case EnemyAttackFx.IIPuppetCut:
                    if (reach > .08f) MarredStrings(frame, t, scale, reach, seed, ink);
                    break;
                case EnemyAttackFx.IIHollowPulse:
                    if (reach > .08f) CeramicEcho(frame, t, scale, reach, ink);
                    break;
                case EnemyAttackFx.IITwinStriker:
                    if (reach > .08f) TwinSeam(frame, t, scale, reach, ink);
                    break;
                case EnemyAttackFx.IITwinReceiver:
                    if (reach > .08f) TwinnedCall(frame, t, scale, reach, ink);
                    break;
                case EnemyAttackFx.IIGrudgeWake:
                    if (reach > .08f) CrushedRubble(frame, t, scale, reach, seed, ink);
                    break;
                case EnemyAttackFx.IIReflectionBreak:
                    if (reach > .08f) MirrorBurst(frame, t, scale, reach, seed, ink);
                    break;
                case EnemyAttackFx.IIDollSpring:
                case EnemyAttackFx.IIDollMark:
                    WoundSpring(frame, t, scale, seed, ink, burst.Kind == EnemyAttackFx.IIDollMark);
                    break;
            }
        }

        private void MarredStrings(Matrix4x4 frame, float t, float s, float reach, float seed, float fade)
        {
            int strands = CombatVisuals.Details(3, 1);
            const int steps = 10;
            float tip = reach * Mathf.Lerp(.50f, 1f, Mathf.Min(1f, t * 2.8f));
            float swing = Mathf.Lerp(-.77f, 1f, Mathf.Min(1f, t * 2.4f));
            for (int j = 0; j < strands; j++)
            {
                float band = j - (strands - 1f) * .5f;
                Vector3 Point(float u)
                {
                    float curve = Mathf.Sin(Mathf.PI * u);
                    return new Vector3(s * curve * (.64f * swing + band * .32f),
                        -.13f + curve * s * (.83f + band * .22f), u * tip);
                }

                for (int i = 0; i < steps; i++)
                {
                    Vector3 a = Point(i / (float)steps), b = Point((i + 1f) / steps);
                    float strength = Mathf.Lerp(.35f, .91f, i / (float)steps) * fade;
                    Ribbon(frame, a, b, .037f, .023f, Ink(Copper, .83f * strength), Ink(LacquerGlow, strength),
                        Vector3.up + .4f * Vector3.forward, Brush.Flat);
                    Ribbon(frame, a, b, .018f, .012f, Ink(LacquerGlow, strength), Ink(Ivory, strength),
                        Vector3.right, Brush.Flat);
                }
            }

            // Needle-like wooden splinters, not a lingering cloud or another danger marker.
            for (int i = 0; i < CombatVisuals.Details(5, 0); i++)
            {
                float z = reach * (.32f + .11f * i);
                float y = .11f + Mathf.Sin(t * Mathf.PI) * (.17f + .09f * (i % 3));
                Vector3 p = new(Mathf.Sin(i * 5.2f + seed) * s * (.22f + .47f * t), y, z);
                FacetedChip(frame, p, new(.023f, 0, 0), new(0, .041f, 0),
                    new(0, 0, Mathf.Min(.095f, reach * .07f)), Ink(Soot, .57f * fade), Ink(LacquerGlow, fade));
            }
        }

        private void CeramicEcho(Matrix4x4 frame, float t, float s, float reach, float fade)
        {
            int crowns = CombatVisuals.Details(3, 1);
            for (int i = 0; i < crowns; i++)
            {
                float dt = Mathf.Clamp01(t * 1.33f - i * .12f);
                float z = reach * Mathf.Lerp(.11f + i * .09f, .72f + i * .08f, dt);
                float r = s * (.44f + .64f * dt + .105f * i);
                float thickness = Mathf.Min(reach * .05f, .077f);
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Mathf.PI * .2f, b = a + .51f;
                    Vector3 A(float angle, float radius, float offset) =>
                        new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * .76f, z + offset);
                    Vector3 u = A(a,r,0), v = A(b,r,0);
                    Vector3 heel = A((a+b)*.5f,r*.70f,-thickness);
                    Vector3 tip = A((a+b)*.5f,r*1.04f,thickness);
                    float ink = fade * (.67f - i * .12f) * (1f - dt * .30f);
                    VolumeFace(frame,u,v,tip,Ink(AshCeramic,.91f*ink),Ink(SignalEnamel,ink));
                    VolumeFace(frame,v,u,heel,Ink(Jade,.76f*ink),Ink(AshCeramic,.22f*ink));
                    VolumeFace(frame,heel,u,tip,Ink(AshCeramic,.39f*ink),Ink(Jade,.85f*ink));
                }
            }
        }

        private void TwinSeam(Matrix4x4 frame, float t, float s, float reach, float fade)
        {
            // Two crossing folds rise off the cut; the rest of the plane stays empty.
            int lines = CombatVisuals.Details(2, 1);
            for (int j = 0; j < lines; j++)
            for (int k = 0; k < 9; k++)
            {
                float u = k / 9f, v = (k + 1f) / 9f;
                float sign = j == 0 ? 1f : -1f;
                Vector3 P(float f)
                {
                    float rise = Mathf.Sin(Mathf.PI * f);
                    return new Vector3(sign * (f - .29f) * s * .69f, rise * s * (.82f - .26f*t),
                        f * reach * Mathf.Lerp(.62f,.99f,t));
                }
                Vector3 a=P(u), b=P(v);
                Vector3 lip=(a+b)*.5f+new Vector3(sign * s * .19f,.19f * s,0);
                Vector3 back=lip+new Vector3(-sign * s * .12f,-.21f * s,0);
                VolumeFace(frame,a,b,lip,Ink(Plum,.46f*fade),Ink(Rose,.93f*fade));
                VolumeFace(frame,b,a,back,Ink(Rose,.80f*fade),Ink(Ivory,.60f*fade));
                VolumeFace(frame,back,lip,b,Ink(Plum,.54f*fade),Ink(Rose,.71f*fade));
            }
        }

        private void TwinnedCall(Matrix4x4 frame, float t, float s, float reach, float fade)
        {
            int traces=CombatVisuals.Details(2,1);
            for(int j=0;j<traces;j++)
            for(int k=0;k<12;k++)
            {
                float u=k/12f,v=(k+1f)/12f;
                Vector3 P(float f)
                {
                    float a=3.25f*Mathf.PI*f+5f*t+j*Mathf.PI;
                    float r=s*(.39f+.37f*f+.10f*t);
                    return new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,
                        reach * (.09f+f*.79f+ t*.075f));
                }
                Vector3 a=P(u),b=P(v);
                Vector3 lip=(a+b)*.5f + new Vector3(a.x,a.y,0).normalized*.093f;
                VolumeFace(frame,a,b,lip,Ink(SignalEnamel,.69f*fade),Ink(Ivory,.86f*fade));
                Ribbon(frame,a,b,.027f,.018f,Ink(SignalEnamel,.55f*fade),Ink(AshCeramic,.91f*fade),
                    Vector3.up,Brush.Flat);
            }
        }

        private void CrushedRubble(Matrix4x4 frame, float t, float s, float reach, float seed, float fade)
        {
            int count=CombatVisuals.Details(10,4);
            for(int i=0;i<count;i++)
            {
                float f=(i+.52f)/count;
                float age=Mathf.Clamp01(t*1.35f-.31f*f);
                float flip=(i%2==0?1f:-1f);
                float x=flip*s*(.21f+age*.47f+.06f*(i%3));
                float h=.075f+s*(.58f+.16f*(i%4))*4f*age*(1f-age);
                Vector3 p=new(x,h,reach*f);
                float spin=seed+t*4f+i*2.39f, r=s*(.11f+.045f*(i%4));
                // Keep the entire rock within the distance actually travelled; a wall does not spray a phantom charge.
                float z=Mathf.Min(reach*.034f,r);
                Vector3 across=new(Mathf.Cos(spin)*r,Mathf.Sin(spin)*r*.58f,0);
                Vector3 up=new(-Mathf.Sin(spin)*r*.58f,Mathf.Cos(spin)*r*1.3f,0);
                FacetedChip(frame,p,across,up,new(0,0,z),Ink(Soot,.91f*fade),Ink(Ash,.93f*fade));
            }
        }

        private void MirrorBurst(Matrix4x4 frame, float t, float s, float reach, float seed, float fade)
        {
            int count=CombatVisuals.Details(11,4);
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f+seed, q=a+t*(3.1f+i%3);
                float opened=.32f+.90f*t;
                Vector3 p=new(Mathf.Cos(a)*s*opened,Mathf.Sin(a)*s*opened*.72f,
                    reach*Mathf.Lerp(.2f+.044f*i,.49f+.043f*i,t));
                float w=s*(.14f+.065f*(i%4));
                Vector3 x=new(Mathf.Cos(q)*w,Mathf.Sin(q)*w,.028f*reach);
                Vector3 y=new(-Mathf.Sin(q)*w*.73f,Mathf.Cos(q)*w*.73f,0);
                Vector3 back=new(0,0,-.032f*reach), a0=p-x*.83f-y*.39f, a1=p+x*.67f-y*.54f, a2=p+y*1.82f;
                Color glass=Ink(ColdGlass,.76f*fade), dark=Ink(Plum,.63f*fade), edge=Ink(Ivory,.81f*fade);
                VolumeFace(frame,a0,a1,a2,glass,edge);
                VolumeFace(frame,a2+back,a1+back,a0+back,dark,glass);
                VolumeFace(frame,a0,a2,a2+back,edge,glass);
                VolumeFace(frame,a0,a2+back,a0+back,glass,dark);
                VolumeFace(frame,a1,a0,a0+back,glass,dark);
                VolumeFace(frame,a1,a0+back,a1+back,dark,glass);
            }
        }

        private void WoundSpring(Matrix4x4 frame, float t, float s, float seed, float fade, bool marking)
        {
            int edges=CombatVisuals.Details(22,12);
            float coilRadius=s*(marking?.56f:.72f)*Mathf.Lerp(.56f,1f,t);
            float coilRise=s*(marking?.34f:.89f)*Mathf.Sin(Mathf.PI*Mathf.Lerp(.16f,.86f,t));
            Vector3 Helix(float u,float band)
            {
                float a=4.5f*Mathf.PI*u+seed+8.5f*t;
                return Ray(a)*(coilRadius*(.64f+.31f*u)+band)
                    +Vector3.up*(.05f+u*coilRise+.024f*Mathf.Sin(a*1.3f));
            }

            for(int k=0;k<edges;k++)
            {
                float u=k/(float)edges,v=(k+1f)/edges;
                Vector3 a=Helix(u,-.049f),b=Helix(v,-.049f),c=Helix(v,.049f),d=Helix(u,.049f);
                VolumeFace(frame,a,b,c,Ink(LacquerGlow,.75f*fade),Ink(Ivory,.87f*fade));
                VolumeFace(frame,a,c,d,Ink(Copper,.55f*fade),Ink(Ivory,.87f*fade));
                VolumeFace(frame,d,c,c+Vector3.up*.034f,Ink(Plum,.77f*fade),Ink(Rose,.66f*fade));
                VolumeFace(frame,d,c+Vector3.up*.034f,d+Vector3.up*.034f,Ink(Rose,.62f*fade),Ink(Ivory,.65f*fade));
            }

            for(int i=0;i<CombatVisuals.Details(marking?3:8,0);i++)
            {
                float f=i*2.39996f+seed;
                Vector3 ray=Ray(f);
                Vector3 p=ray*s*(.30f+.48f*t)+Vector3.up*(.062f+s*(.34f+(i%3)*.10f)*4f*t*(1f-t));
                float r=s*(.05f+.018f*(i%3));
                FacetedChip(frame,p,Vector3.Cross(Vector3.up,ray)*r,Vector3.up*r*1.5f,ray*r*.56f,
                    Ink(Plum,.72f*fade),Ink(marking?Rose:Ivory,fade));
            }
        }
    }
}
