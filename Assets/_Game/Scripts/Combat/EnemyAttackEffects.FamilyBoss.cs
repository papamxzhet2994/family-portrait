using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        // Small actual-material bursts in world space, spawned from animated soles/paws.
        // No emissive geometry, not tied to flash settings and no fixed chest offset.
        // Closed, thin, deformed cloth pieces, not emissive planes or geometric rubble.
        // Tumble, bend and settle in 3D through the same pooled renderer as the rest of combat.
        private static void FoldedFabric(AttackSolids form,Vector3 center,Quaternion spin,float scale,float phase)
        {
            Color rim = new(.42f,.31f,.20f), thread = new(.77f,.66f,.49f);
            const int count = 6;
            for (int k=0;k<=count;k++)
            {
                float u = k/(float)count;
                float arch = Mathf.Sin(u*Mathf.PI);
                float bend = .28f*Mathf.Sin(u*5.7f+phase)+.42f*arch;
                Vector3 p = center+spin*new Vector3(scale*.16f*Mathf.Sin(u*4.2f+phase),
                    scale*bend,scale*(u-.5f)*2.8f);
                Vector3 axis = spin*new Vector3(.10f*Mathf.Cos(u*4.2f+phase),
                    .45f*Mathf.Cos(u*5.7f+phase),1f);
                float width = scale*(.09f+.58f*arch)*(1f+.12f*Mathf.Sin(k*3.1f+phase));
                form.Ring(p,axis,width,Color.Lerp(rim,thread,.28f+.50f*arch),
                    k==0,k==count,.16f);
            }
        }

        private void RenderCuddlesFabricImpact(Matrix4x4 frame,float t,float size,float seed,bool landing)
        {
            if (CombatVisuals.Density <= .001f) return;
            float fade = 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.58f,1f,t));
            var form = inkMesh.Solids(frame,fade*CombatVisuals.Density);
            int count=CombatVisuals.Details(landing ? 8 : 5,2);
            for (int j=0;j<count;j++)
            {
                float a=seed+j*2.399963f,r=.73f+.27f*Mathf.Sin(j*3.7f+seed);
                float land=.54f+.18f*r;
                float air=Mathf.Clamp01(t/land);
                float skid=Mathf.Clamp01((t-land)/(1f-land));
                Vector3 ray=Ray(a);
                float radius=size*(.18f+(landing ? 1.22f : .84f)*air*r+.16f*skid);
                float height=size*(landing ? .56f : .36f)*r*4f*air*(1f-air);
                float flutter=.075f*size*Mathf.Sin(skid*Mathf.PI)*(1f-skid);
                float clothSize=size*(.062f+.028f*r);
                Vector3 location=ray*radius+Vector3.up*(height+flutter+clothSize*.56f);
                Quaternion airborne=Quaternion.Euler(a*57.3f+air*420f,a*35f+air*210f,air*320f+j*26f);
                Quaternion settled=Quaternion.Euler(6f,a*57.3f,3f*Mathf.Sin(j));
                Quaternion spin=Quaternion.Slerp(airborne,settled,Mathf.SmoothStep(0f,1f,skid));
                FoldedFabric(form,location,spin,clothSize*(.62f+.38f*fade),air*6f+a);
                Stamp(frame,ray*radius+Vector3.up*.015f,Vector3.right*clothSize*1.6f,
                    Vector3.forward*clothSize,Ink(Soot,fade*.33f),Brush.Dust);
            }
        }

        private void RenderCuddlesContact(Matrix4x4 frame,float t,float size,float seed,bool cloth)
        {
            float fade = Mathf.SmoothStep(0f,1f,t/.12f) *
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,1f,t))) * CombatVisuals.Density;
            float drift = 1f-(1f-t)*(1f-t);
            Color dust = new(.60f,.53f,.44f), lint = new(.91f,.86f,.72f);
            int count = CombatVisuals.Details(cloth ? 6 : 4,1);
            var fragments = cloth ? inkMesh.Solids(frame,fade) : null;
            for (int j=0;j<count;j++)
            {
                float a = seed+j*2.39996f, jitter = .7f+.3f*Mathf.Sin(j*4.11f+seed);
                Vector3 ray = Ray(a);
                float rise = cloth ? .32f*Mathf.Sin(Mathf.PI*t)-.22f*t*t : .17f*drift;
                Vector3 center = ray*(size*(.07f+.62f*drift)*jitter) + Vector3.up*rise;
                if (!cloth) center += Vector3.back*(size*.56f*drift);
                float x = size*(.14f+.27f*drift)*jitter;
                float y = size*(cloth ? .12f+.09f*drift : .09f+.18f*drift);
                Vector3 tangent = Vector3.Cross(Vector3.up,ray);
                Stamp(frame,center,tangent*x,Vector3.up*y,Ink(cloth ? lint : dust,fade*.65f),Brush.Dust);
                Stamp(frame,center+Vector3.up*y*.2f,ray*x*.9f,Vector3.up*y,Ink(cloth ? lint : Soot,fade*.30f),Brush.PackSmoke);
                if (cloth && j%2==0 && CombatVisuals.Density>.45f)
                {
                    FoldedFabric(fragments,center,Quaternion.Euler(j*63f+t*195f,a*57.3f,t*220f),
                        size*.065f*(1f-.62f*t),a+t*7f);
                    Vector3 bend = center+ray*.10f+Vector3.up*.055f;
                    Ribbon(frame,center-ray*.07f,bend,.009f,.013f,Ink(lint,fade*.70f),Ink(lint,fade*.85f),Vector3.up);
                    Ribbon(frame,bend,bend+tangent*.08f-Vector3.up*.04f,.013f,.004f,Ink(lint,fade*.85f),Ink(dust,0f),Vector3.up);
                }
            }
        }

        // Splinters lift in sequence at the live wavefront. Their trailing ends
        // stay behind it so the quiet centre remains visually empty.
        private static void LiftFloor(AttackSolids form,float age,float seed,float inner,float outer)
        {
            const float duration = Enemies.CuddlesTiming.OuterWaveDuration;
            int count = CombatVisuals.Details(38,19);
            for (int i=0; i<count; i++)
            {
                float a = seed+6.283185f*(i+.22f*Mathf.Sin(2.94f*i))/count;
                var radial = Ray(a);
                var edge = Vector3.Cross(Vector3.up,radial);
                float variation = .5f+.5f*Mathf.Sin(5.41f*i+seed);
                float fall = Mathf.Clamp01((age-duration)/(.21f+.31f*variation));
                if (fall>=1) continue;
                float live = Mathf.Clamp01(age/duration);
                float lift = (.11f+.27f*variation+.19f*Mathf.Sin(Mathf.PI*live))*(1-fall*fall);
                float size = (.13f+.1f*variation)*(1-fall);
                float r = Mathf.Lerp(inner+.09f,outer-.16f,live)-.16f*fall;
                var basePoint = radial*(r-Mathf.Min(.43f*live,.13f+.26f*variation));
                var tip = radial*r+Vector3.up*lift;
                var axis = (tip-basePoint).normalized;
                Color grain = new(.52f,.31f,.18f);
                Color torn = new(.85f,.67f,.46f);
                form.Ring(basePoint,axis,size*.84f,grain*.54f,true,false,.28f);
                form.Ring(Vector3.Lerp(basePoint,tip,.72f),axis,size,grain,false,false,.35f);
                form.Ring(tip,axis,size*.57f,torn,false,true,.18f);
                if (i%2==0)
                {
                    var arc = tip+edge*.09f+Vector3.up*(.1f+.29f*variation)*Mathf.Sin((live+fall)*1.57f);
                    var spin = Quaternion.AngleAxis(variation*185f+fall*240,edge);
                    form.Chip(arc,edge*(.47f*size),spin*Vector3.up*size*.29f,spin*radial*size,grain,torn);
                }
            }
        }

        private void RenderFamilyBoss(Matrix4x4 frame, in Burst burst, float t, float alpha)
        {
            if (CombatVisuals.Density <= .001f && burst.Kind!=EnemyAttackFx.CuddlesOuterStomp) return;
            var form = inkMesh.Solids(frame,alpha);
            float size = burst.Size;
            float seed = burst.Variation;
            float width = (1-t*t)*Mathf.Lerp(.48f,1f,CombatVisuals.Density);
            if (burst.Kind == EnemyAttackFx.CuddlesHug)
            {
                if (burst.Span > 0f)
                {
                    RenderCuddlesContact(frame,t,size,seed,burst.Span > 1f);
                    return;
                }
                // Cotton and floor dust are released at the physical squeeze/stop, not
                // decorative chest arcs. The two small banks follow the closing paws.
                float rise = Mathf.SmoothStep(0f, 1f, t / .22f);
                float fade = alpha * rise;
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 paw = new(i * (.62f + .13f * t), .92f - .51f * t, .85f + .27f * t);
                    Stamp(frame, paw, Vector3.right * (.18f + .17f * t),
                        Vector3.up * (.15f + .14f * t), Ink(Ivory, fade * .66f), Brush.Dust);
                    Vector3 foot = new(i * (.47f + .18f * t), .12f + .11f * t, .25f - .50f * t);
                    Stamp(frame, foot, Vector3.right * (.22f + .22f * t),
                        Vector3.up * (.12f + .14f * t), Ink(Ash, fade * .51f), Brush.PackSmoke);
                    form.Debris(paw, t, .33f, .26f, .034f, seed + i,
                        CombatVisuals.Details(4, 1), Ash, Ivory, .10f);
                }
                return;
            }
            if (burst.Kind == EnemyAttackFx.CuddlesOuterStomp)
            {
                // The second stomp rolls a bank of dust through its actual annulus.
                // Keep the safe centre free; no bright painted circle or floating blocks.
                // The physical dust front reaches the outer edge in the same interval
                // as the actual damage wave; afterwards it hangs and disperses.
                float elapsed = t * burst.Duration;
                float drift = Mathf.Clamp01(elapsed / FamilyPortrait.Enemies.CuddlesTiming.OuterWaveDuration);
                float opacity = Mathf.SmoothStep(0f, 1f, elapsed / .055f) * alpha;
                float inner = FamilyPortrait.Enemies.CuddlesTiming.StompInnerRadius;
                float outer = FamilyPortrait.Enemies.CuddlesTiming.StompOuterRadius;
                LiftFloor(form,elapsed,seed,inner,outer);
                if (CombatVisuals.Density <= .001f) return;
                int count = CombatVisuals.Details(15, 5);
                for (int i = 0; i < count; i++)
                {
                    float angle = seed + i * (2f * Mathf.PI / count) + .11f * Mathf.Sin(i*7.31f+seed);
                    Vector3 ray = Ray(angle);
                    Vector3 tangent = Vector3.Cross(Vector3.up, ray);
                    float r = Mathf.Clamp(FamilyPortrait.Enemies.CuddlesTiming.OuterWaveRadius(elapsed), inner + .22f, outer - .22f);
                    float spread = Mathf.Min(.31f, Mathf.Min(r - inner, outer - r) * .75f);
                    float settle = Mathf.InverseLerp(.21f,.94f,t);
                    float height = (.18f + .26f * drift) * (.78f + .22f * Mathf.Sin(i * 2.4f)) * (1f-.62f*settle);
                    Vector3 p = ray * r + Vector3.up * height;
                    Stamp(frame, p, tangent * (.35f + .20f * drift), Vector3.up * height,
                        Ink(Soot, opacity * .67f), Brush.PackSmoke);
                    Stamp(frame, ray * r + Vector3.up * .03f, tangent * .42f, ray * spread,
                        Ink(Ash, opacity * .56f), Brush.Dust);
                    if (drift > .25f && i % 2 == 0)
                    {
                        float trail = Mathf.Max(inner+.18f,r-(.25f+.22f*drift));
                        Stamp(frame, ray*trail+Vector3.up*(height*.49f), tangent*(.4f+.22f*settle),
                            Vector3.up*height*.7f, Ink(Ash,opacity*.28f),Brush.PackSmoke);
                    }
                    if (CombatVisuals.Density > .50f && i % 3 == 0)
                    {
                        var spin = Quaternion.Euler(t * 128f, i * 31f, t * 71f);
                        form.Chip(ray * r + Vector3.up * (.09f + .30f * Mathf.Sin(Mathf.PI * t)),
                            spin * Vector3.right * .04f * width, spin * Vector3.up * .028f * width,
                            spin * Vector3.forward * .085f * width, Soot, Ash);
                    }
                }
                return;
            }

            // Curved conductors contracting towards the tube, and enamel chips.
            bool broadcast = burst.Kind == EnemyAttackFx.SignalBroadcast;
            int n = CombatVisuals.Details(broadcast ? 6 : 13,3);
            for (int i=0; i<n; i++)
            {
                float a = seed+2.4f*i;
                Vector3 spoke = broadcast ? new Vector3(Mathf.Cos(a),Mathf.Sin(a),0) : Ray(a);
                float rise = size*(.19f+.15f*Mathf.Cos(i*4.18f));
                Vector3 p = spoke*size*(.35f+.48f*t);
                Vector3 tip = p+(broadcast ? Vector3.forward : Vector3.up)*(rise+.24f*t);
                form.Arc(p*.41f,p+Vector3.up*rise,tip,.031f*width,CrtBlue,CrtWhite,1f,5);
                var spin = Quaternion.Euler(218*t+42*i,77*i,110*t);
                form.Chip(tip,spin*Vector3.right*.052f*width,spin*Vector3.up*.034f*width,
                    spin*Vector3.forward*.13f*width,CrtBlue,CrtWhite);
            }
        }
    }
}
