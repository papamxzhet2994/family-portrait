using UnityEngine;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private void RenderFamilyBoss(Matrix4x4 frame, in Burst burst, float t, float alpha)
        {
            if (CombatVisuals.Density <= .001f) return;
            var form = inkMesh.Solids(frame,alpha);
            float size = burst.Size;
            float seed = burst.Variation;
            float width = (1-t*t)*Mathf.Lerp(.48f,1f,CombatVisuals.Density);
            if (burst.Kind == EnemyAttackFx.CuddlesHug)
            {
                // Cotton wadding and loose stitches close in front of the chest.
                for (int i=-1;i<=1;i+=2)
                {
                    Vector3 paw = new(i*.89f,1.31f-.3f*t,.69f);
                    Vector3 fold = new(i*.67f,1.07f-.41f*t,1.39f);
                    Vector3 knot = new(i*(.05f+.21f*t),1.2f-.9f*t*t,1.2f);
                    form.Arc(paw,fold,knot,.031f*width,Ash,Ivory);
                    form.Debris(knot,t,.52f,.29f,.062f,seed+i,CombatVisuals.Details(6,2),Ash,Ivory,.43f);
                }
                return;
            }
            if (burst.Kind is EnemyAttackFx.CuddlesLanding or EnemyAttackFx.CuddlesStomp or EnemyAttackFx.CuddlesOuterStomp)
            {
                bool outer = burst.Kind == EnemyAttackFx.CuddlesOuterStomp;
                bool leap = burst.Kind == EnemyAttackFx.CuddlesLanding;
                int count = CombatVisuals.Details(outer ? 33 : 25,8);
                // Lift floor splinters where the impact actually happened. The outer stomp
                // leaves the safe centre free for the entire lifetime of the burst.
                for (int i=0;i<count;i++)
                {
                    float a = seed+2.39996f*i;
                    Vector3 radial = Ray(a);
                    float u = Mathf.Clamp01(t*(1.06f+.14f*Mathf.Cos(3.1f*i)));
                    float h = (.44f+.32f*Mathf.Sin(a*4.68f))*(leap ? 1.48f : 1f);
                    float r = outer ? size*(.72f+.19f*u+.06f*Mathf.Cos(a*4)) :
                        size*(.32f+.65f*u+.14f*Mathf.Cos(a*3));
                    Vector3 p = radial*r+Vector3.up*(.021f+4*u*(1-u)*h);
                    var spin = Quaternion.Euler(167*u+33*i,a*57.3f,94*u+81*i);
                    float s = (.061f+.034f*Mathf.Sin(i*2))*width;
                    form.Chip(p,spin*Vector3.right*s,spin*Vector3.up*s*.38f,spin*Vector3.forward*s*2.7f,Soot,
                        (i%4==0) ? Ceramic : Ash);
                }
                if (!outer) form.Debris(Vector3.up*.29f,t,size*1.1f,.77f,.073f,seed,
                    CombatVisuals.Details(13,2),Ash,Ivory);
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
