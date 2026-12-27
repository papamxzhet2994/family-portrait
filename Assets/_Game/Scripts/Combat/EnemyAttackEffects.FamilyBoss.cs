using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        // Small actual-material bursts in world space, spawned from animated soles/paws.
        // No emissive geometry, not tied to flash settings and no fixed chest offset.
        private void RenderCuddlesContact(Matrix4x4 frame,float t,float size,float seed,bool cloth)
        {
            float fade = Mathf.SmoothStep(0f,1f,t/.12f) *
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,1f,t))) * CombatVisuals.Density;
            float drift = 1f-(1f-t)*(1f-t);
            Color dust = new(.60f,.53f,.44f), lint = new(.91f,.86f,.72f);
            int count = CombatVisuals.Details(cloth ? 6 : 4,1);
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
                    Vector3 bend = center+ray*.10f+Vector3.up*.055f;
                    Ribbon(frame,center-ray*.07f,bend,.009f,.013f,Ink(lint,fade*.70f),Ink(lint,fade*.85f),Vector3.up);
                    Ribbon(frame,bend,bend+tangent*.08f-Vector3.up*.04f,.013f,.004f,Ink(lint,fade*.85f),Ink(dust,0f),Vector3.up);
                }
            }
        }

        private void RenderFamilyBoss(Matrix4x4 frame, in Burst burst, float t, float alpha)
        {
            if (CombatVisuals.Density <= .001f) return;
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
