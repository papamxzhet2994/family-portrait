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
                    // Taut, weighted copper strings recoil towards the wrist only after the actual cut.
                    float side = hand.x<0 ? -1 : 1;
                    float end = reach*(1f-.76f*t*t);
                    int strands=CombatVisuals.Details(4,2);
                    for (int i=0; i<strands; i++)
                    {
                        float offset=(i-(strands-1)*.5f)*scale*.32f;
                        Vector3 wrist=hand+Vector3.right*(.36f*offset);
                        Vector3 bend=new(side*(scale*.66f+.18f*t)+offset,.40f+.34f*t+offset*.22f,end*.56f);
                        Vector3 tip=new(offset,.04f+.23f*t,end);
                        shape.Arc(wrist,bend,tip,(i==0?.096f:.051f)*width,
                            i==0 ? Soot : Copper,i==0 ? Ivory : Ceramic,.78f,13);
                        // A little broken needle rides the moving end of each weighted string.
                        Vector3 tangent=(tip-bend).normalized;
                        shape.Chip(tip-tangent*.11f,Vector3.Cross(Vector3.up,tangent)*.072f*width,
                            Vector3.up*.067f*width,tangent*.18f*width,Soot,Ivory);
                    }
                    shape.Debris(new Vector3(0,.11f,end*.81f),t,scale*.46f,.43f,.049f,seed,
                        CombatVisuals.Details(8,2),Copper,Ivory,-.36f);
                    break;
                }
                case EnemyAttackFx.IITwinStriker:
                {
                    // Loose red fibres follow the fist, with a knot at the end of the lash.
                    float end = reach*(1-.64f*t*t);
                    for (int i=0; i<CombatVisuals.Details(3,1); i++)
                    {
                        float side=i==0 ? 1f : -.6f+i*.12f;
                        var p=new Vector3(scale*.38f*side,.17f-.12f*t,end);
                        shape.Arc(hand,
                            new Vector3(side*scale*(.73f-.38f*t),.40f+.14f*i,end*.56f),p,
                            (i==0?.090f:.042f)*width,Plum,Rose,.68f,12);
                        if (i==0)
                            shape.Chip(p,Vector3.right*.11f*width,Vector3.up*.098f*width,
                                Vector3.forward*.19f*width,Plum,Ceramic);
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
                        float radius = scale*width*(.084f+.054f*Mathf.Abs(Mathf.Cos(a)));
                        float bounce = Mathf.Max(0,f-.74f)/.26f;
                        float lift = Mathf.Max(0,4f*f*(.74f-f))+.063f*4*bounce*(1-bounce);
                        var p = new Vector3(side*scale*(.22f+.63f*f),.035f+lift*(.55f+.32f*Mathf.Cos(a)),lane*reach);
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
                    float radius = scale*(.26f+.52f*t);
                    // The broad core breaks apart at the muzzle; smaller chips peel off
                    // behind it while the damaging projectile leaves along the real axis.
                    for(int i=-1;i<=1;i++)
                    {
                        float z=Mathf.Min(reach,scale*(.15f+1.25f*t));
                        Vector3 p=new(i*scale*(.19f+.27f*t),scale*(.13f-.20f*t)+.06f*(1-Mathf.Abs(i)),z);
                        Quaternion turn=Quaternion.Euler(12f+i*16f*t,34f*i*t,i*(22f+65f*t));
                        float r=scale*.27f*width;
                        shape.Chip(p,turn*Vector3.right*r,turn*Vector3.up*r*(mirror?.44f:.83f),
                            turn*Vector3.forward*r*(twin?1.32f:1.75f),dark,light);
                    }
                    int n = CombatVisuals.Details(mirror ? 9 : 7,3);
                    for (int i=0; i<n; i++)
                    {
                        float a = seed+i*2.39996f+t*(twin ? 3f : 1.1f);
                        var radial = new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
                        float z = Mathf.Min(reach,.12f+t*(.24f+.46f*(i%3)));
                        var center = radial*radius + Vector3.forward*z - Vector3.up*(.44f*t*t);
                        float r = scale*width*(mirror ? .175f : .143f);
                        var spin = Quaternion.AngleAxis(150*t,radial);
                        shape.Chip(center,spin*Vector3.Cross(radial,Vector3.forward)*r,radial*r*.63f,
                            spin*Vector3.forward*r*(twin ? 3.3f : 2f),dark,light);
                        if (twin && i<2)
                            shape.Arc(-radial*.06f,radial*.34f+Vector3.forward*z*.5f,center,
                                .017f*width,Plum,Rose);
                    }
                    break;
                }
                case EnemyAttackFx.IIDollSpring:
                case EnemyAttackFx.IIDollMark:
                case EnemyAttackFx.IIJackLanding:
                {
                    bool mark=burst.Kind==EnemyAttackFx.IIDollMark;
                    bool mechanical=burst.Kind==EnemyAttackFx.IIJackLanding;
                    // Doll landings throw ragged fabric, loose winding hardware and
                    // jagged porcelain from the contact point. The persistent mark
                    // is a patch of physical splinters, not a hollow outline.
                    if (mechanical)
                    {
                        float coil=scale*.42f;
                        int steps=CombatVisuals.Details(39,23);
                        for (int i=0;i<=steps;i++)
                        {
                            float u=(float)i/steps;
                            float a=5.5f*Mathf.PI*u+seed+3*t;
                            var p=Ray(a)*(coil*(.72f+.24f*t))+
                                Vector3.up*(.065f+u*coil*(.90f+.88f*Mathf.Sin(t*Mathf.PI)))+
                                Vector3.forward*(u*scale*.20f);
                            shape.Ring(p,Ray(a+Mathf.PI*.5f)+Vector3.up*.15f,width*scale*.075f,
                                Color.Lerp(Soot,Ivory,u),i==0,i==steps);
                        }
                    }
                    else
                    {
                        for(int i=0;i<CombatVisuals.Details(mark?7:9,3);i++)
                        {
                            Vector3 ray=Ray(i*2.399963f+seed);
                            Vector3 side=Vector3.Cross(Vector3.up,ray);
                            float length=scale*(.34f+.45f*t);
                            float rise=scale*(.31f+.23f*(i%3))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(.20f+t*.80f));
                            Vector3 foot=ray*(scale*.16f);
                            Vector3 tip=ray*length+Vector3.up*rise;
                            shape.Chip(Vector3.Lerp(foot,tip,.60f),side*scale*.13f*width,
                                Vector3.up*scale*.074f*width,(tip-foot)*.43f*width,
                                Soot,mark?Rose:Ceramic);
                            if ((i&1)==0)
                                shape.Arc(foot,foot+Vector3.up*(rise+scale*.12f),tip,scale*.048f*width,
                                    Plum,Ivory,.69f,8);
                        }
                    }
                    shape.Debris(Vector3.up*.09f,t,scale*.90f,scale*.75f,scale*.14f,seed,
                        CombatVisuals.Details(mark ? 10 : 14,4),mark ? Plum : Copper,Ivory);
                    break;
                }
                case EnemyAttackFx.IIButtonBite:
                {
                    // A tiny pair of broken porcelain jaws snaps together rather than
                    // painting a circular marker on the floor under the toy.
                    float close=Mathf.SmoothStep(1f,0f,t/.34f);
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector3 p=new(i*scale*(.22f+.38f*close),scale*.13f,reach*.66f);
                        Quaternion turn=Quaternion.Euler(0f,i*39f*close,i*14f);
                        shape.Chip(p,turn*Vector3.right*scale*.22f*width,
                            Vector3.up*scale*.23f*width,turn*Vector3.forward*scale*.44f*width,Soot,Ivory);
                    }
                    shape.Debris(Vector3.forward*reach*.66f,t,scale*.43f,scale*.36f,scale*.07f,seed,
                        CombatVisuals.Details(5,1),Soot,Ceramic,-.12f);
                    break;
                }
                case EnemyAttackFx.IITinSkateWake:
                {
                    int n=CombatVisuals.Details(8,3);
                    for(int i=0;i<n;i++)
                    {
                        float u=(i+.5f)/n, side=(i&1)==0?1f:-1f;
                        float h=Mathf.Sin(t*Mathf.PI)*scale*(.35f+.34f*(i%3));
                        Vector3 p=new(side*scale*(.27f+.52f*t),.04f+h,reach*u);
                        Quaternion spin=Quaternion.Euler(t*247f+i*36f,side*t*160f,35f*i);
                        shape.Chip(p,spin*Vector3.right*scale*.12f*width,
                            spin*Vector3.up*scale*.055f*width,spin*Vector3.forward*scale*.29f*width,
                            Soot,i%2==0?Copper:Ceramic);
                    }
                    break;
                }
                case EnemyAttackFx.IIViewfinderSnap:
                {
                    int n=CombatVisuals.Details(6,3);
                    for(int i=0;i<n;i++)
                    {
                        float a=seed+i*2.399963f+t*2f;
                        Vector3 radial=new(Mathf.Cos(a),Mathf.Sin(a),0f);
                        Vector3 tangent=Vector3.Cross(radial,Vector3.forward);
                        Vector3 p=radial*scale*(.34f+.70f*t)+Vector3.forward*(Mathf.Min(reach,.16f+.33f*t));
                        shape.Chip(p,tangent*(scale*.18f*width),radial*(scale*.09f*width),
                            Vector3.forward*(scale*.26f*width),Soot,SignalEnamel);
                    }
                    break;
                }
                case EnemyAttackFx.IISeamTear:
                case EnemyAttackFx.IICordSnap:
                {
                    bool seam=burst.Kind==EnemyAttackFx.IISeamTear;
                    int n=CombatVisuals.Details(seam?4:2,2);
                    float end=reach*(1f-.62f*t*t);
                    for(int i=0;i<n;i++)
                    {
                        float x=(i-(n-1)*.5f)*scale*.25f;
                        shape.Arc(new Vector3(x*.22f,scale*.28f,0f),
                            new Vector3(x*1.4f,scale*(.63f+.14f*(i%2)),end*.55f),
                            new Vector3(x,scale*.07f,end),scale*(seam?.11f:.075f)*width,
                            seam?Plum:Soot,seam?Ceramic:Copper,.62f,10);
                    }
                    shape.Debris(Vector3.forward*end*.75f,t,scale*.50f,scale*.35f,scale*.076f,seed,
                        CombatVisuals.Details(6,2),Soot,seam?Ceramic:Copper,-.14f);
                    break;
                }
                case EnemyAttackFx.IICordSignal:
                {
                    // The pull cord actually travels to the boosted ally; no ground overlay.
                    int steps=CombatVisuals.Details(21,12);
                    float extent=reach*Mathf.SmoothStep(.15f,1f,t/.44f);
                    for(int i=0;i<=steps;i++)
                    {
                        float u=(float)i/steps;
                        float a=u*20f-t*12f;
                        float envelope=Mathf.Sin(u*Mathf.PI);
                        Vector3 p=new(Mathf.Sin(a)*scale*.26f*envelope,
                            Mathf.Cos(a)*scale*.18f*envelope,extent*u);
                        shape.Ring(p,Vector3.forward+new Vector3(Mathf.Cos(a),-Mathf.Sin(a),0f)*.34f,
                            scale*.072f*width,Color.Lerp(Soot,Jade,u),i==0,i==steps);
                    }
                    break;
                }
                case EnemyAttackFx.IICordResponse:
                {
                    for(int i=0;i<CombatVisuals.Details(5,2);i++)
                    {
                        float a=seed+i*2.399963f;
                        Vector3 ray=Ray(a);
                        Vector3 p=ray*scale*(.33f+.72f*t)+Vector3.up*scale*Mathf.Sin(t*Mathf.PI);
                        shape.Chip(p,Vector3.Cross(Vector3.up,ray)*scale*.15f*width,
                            Vector3.up*scale*.20f*width,ray*scale*.10f*width,Soot,Jade);
                    }
                    break;
                }
            }
        }
    }
}
