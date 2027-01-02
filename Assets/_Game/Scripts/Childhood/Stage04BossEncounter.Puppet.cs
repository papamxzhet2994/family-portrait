using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;
using static FamilyPortrait.Enemies.BossCueMesh;
using Sound = FamilyPortrait.Childhood.PuppetFoley.Cue;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private const int Shears=2, FlyingDolls=3, HookDash=4, Pendulum=5, DropSlam=6;
        private const float SwingStart=.38f, SwingEnd=.84f, LandAt=.49f;
        private const float DollStart=.34f, DollGap=.19f, DollFlight=.32f;
        private bool PuppetSpecial => variant == 0 && attack >= Shears;
        private static readonly Color Walnut = new(.31f,.13f,.073f), Brass = new(.79f,.47f,.18f),
            ThreadRed = new(.67f,.092f,.095f), Linen = new(.99f,.79f,.51f),
            SteelEdge = new(.79f,.85f,.85f), SteelBack = new(.23f,.25f,.28f);
        private Vector3 puppetEnd;
        private float clockworkProgress;
        private Vector3 AcrossStage => Vector3.Cross(Vector3.up,facing);

        private void PlanClockwork()
        {
            clockworkProgress = 0f;
            if (attack != HookDash && attack != DropSlam) return;
            // Keep the root (and the hurtbox) on the playable floor. The jump and
            // recoil are offsets of the carriage relative to the moving root.
            float range = attack == HookDash ? 4.65f : 3.64f;
            puppetEnd = attackPoint;
            for (float r=range; r>.1f; r-=.24f)
            {
                Vector3 p = ArenaEnd(attackPoint,facing,r);
                if (Flat(p-Clamp(p,1.08f)).sqrMagnitude > .0001f) continue;
                if (!ClearPath(attackPoint+RushProbe,p+RushProbe,.51f)) continue;
                puppetEnd=p;
                break;
            }
        }

        private Vector3 CarriageAt(float t)
        {
            float advance = attack == HookDash
                ? Ease(.29f,.575f,t) - .16f*Ease(.76f,.97f,t)
                : Ease(.14f,LandAt,t) - Ease(.85f,1f,t);
            return Vector3.Lerp(attackPoint,puppetEnd,advance);
        }

        private Vector3 DollAt(float t,int i)
        {
            float start=DollStart+DollGap*i;
            float u=Ease(start,start+DollFlight,t);
            float side=i==0 ? -1f : 1f;
            float x=side*Mathf.Lerp(2.28f,-2.14f,u);
            float z=Mathf.Lerp(1.05f,5.75f,u);
            return Clamp(attackPoint+AcrossStage*x+facing*z,.62f);
        }

        private Vector3 WeightPoint(float t)
        {
            float arc = Mathf.Cos(Mathf.PI * Ease(SwingStart,SwingEnd,t));
            float a = arc * 1.13f;
            return Clamp(attackPoint + 3.42f * (facing*Mathf.Cos(a) + AcrossStage*Mathf.Sin(a)), .62f)
                + Vector3.up*(.57f+.61f*arc*arc);
        }

        private void ScissorEdge(float t,int i,out Vector3 pivot,out Vector3 end)
        {
            float sign=i==0 ? -1f : 1f;
            float spread=Ease(.02f,.39f,t)*(1-Ease(.42f,.71f,t));
            float reach=Ease(.03f,.38f,t)*(1-Ease(.78f,1f,t));
            float angle=sign*(spread*62f-4f);
            Vector3 axis=Quaternion.AngleAxis(angle,Vector3.up)*facing;
            Vector3 hinge=attackPoint+facing*(.83f*reach);
            float height=.43f+.089f*i+1.2f*(1-Ease(.24f,.42f,t));
            pivot=hinge+Vector3.up*height;
            end=ArenaEnd(hinge,axis,3.55f*reach)+Vector3.up*height;
        }

        private void DashEdge(float t,out Vector3 heel,out Vector3 tip)
        {
            Vector3 at=CarriageAt(t);
            float angle=80f-156f*Ease(.50f,.75f,t);
            Vector3 axis=Quaternion.AngleAxis(angle,Vector3.up)*facing;
            float length=(1.37f+.81f*Ease(.48f,.61f,t))*Ease(.06f,.29f,t)*(1-Ease(.77f,.97f,t));
            heel=at+Vector3.up*.71f;
            tip=ArenaEnd(at,axis,length)+Vector3.up*(.53f+.26f*Mathf.Cos(6f*t));
        }

        // All contacts are swept on the animation timeline. The same functions
        // supply the visible meshes, including at the edges of the room.
        private void PuppetContact(Vector3 a,Vector3 b,float width,Vector3 origin)
        {
            if (landedContact || !TouchesAttack(actor.position,a,b,width)) return;
            if (!ClearPath(origin+RushProbe,actor.position+RushProbe,.052f)) return;
            landedContact=true;
            Vector3 push=Direction(origin,actor.position);
            actorHealth.ApplyDirectedDamage(1f,push*3.1f,body.gameObject,push);
        }

        private void PuppetSpan(float before,float t,float begin,float end,int index=0)
        {
            if (landedContact || t<begin || before>end) return;
            float start=Mathf.Max(before,begin), stop=Mathf.Min(t,end);
            int steps=Mathf.Max(1,Mathf.CeilToInt((stop-start)*144f));
            float previous=start;
            for (int j=0;j<=steps && !landedContact;j++)
            {
                float u=Mathf.Lerp(start,stop,j/(float)steps);
                if (attack==Shears)
                {
                    ScissorEdge(u,index,out var hinge,out var edge);
                    PuppetContact(hinge,edge,.31f,attackPoint);
                }
                else if (attack==FlyingDolls)
                    PuppetContact(DollAt(previous,index),DollAt(u,index),.68f,DollAt(u,index));
                else if (attack==HookDash)
                {
                    DashEdge(u,out var grip,out var hook);
                    var root=CarriageAt(u);
                    PuppetContact(CarriageAt(previous),root,1.17f,root);
                    PuppetContact(grip,hook,.54f,root);
                }
                else if (attack==Pendulum)
                    PuppetContact(WeightPoint(previous),WeightPoint(u),1.04f,attackPoint);
                previous=u;
            }
        }

        private void TickClockwork()
        {
            // Use the last sampled pose, also across slow motion and long frames.
            float t=ActionProgress, before=clockworkProgress;
            clockworkProgress=t;
            bool Crossed(float at) => before<at && t>=at;
            switch (attack)
            {
                case Shears:
                    if (Crossed(.42f)) PuppetFoley.Play(Sound.Slash,attackPoint);
                    if (Crossed(.71f))
                    {
                        PuppetFoley.Play(Sound.Shear,attackPoint+facing*1.6f);
                        cameraFeedback?.Shake(.057f);
                    }
                    PuppetSpan(before,t,.42f,.71f,0);
                    PuppetSpan(before,t,.42f,.71f,1);
                    break;
                case FlyingDolls:
                    for (int i=0;i<2;i++)
                    {
                        float start=DollStart+DollGap*i;
                        if (Crossed(start)) PuppetFoley.Play(Sound.Swing,DollAt(start,i));
                        PuppetSpan(before,t,start,start+DollFlight,i);
                    }
                    break;
                case HookDash:
                    body.position=CarriageAt(t);
                    if (Crossed(.29f)) PuppetFoley.Play(Sound.Rush,body.position);
                    if (Crossed(.59f))
                    {
                        PuppetFoley.Play(Sound.Catch,body.position);
                        cameraFeedback?.Shake(.071f);
                    }
                    PuppetSpan(before,t,.29f,.75f);
                    break;
                case Pendulum:
                    if (Crossed(SwingStart)) PuppetFoley.Play(Sound.Rush,WeightPoint(t));
                    if (Crossed(.61f))
                    {
                        PuppetFoley.Play(Sound.Weight,WeightPoint(t));
                        cameraFeedback?.Shake(.05f);
                    }
                    PuppetSpan(before,t,SwingStart,SwingEnd);
                    break;
                case DropSlam:
                    body.position=CarriageAt(t);
                    if (Crossed(LandAt))
                    {
                        PuppetFoley.Play(Sound.Crash,puppetEnd,1f);
                        cameraFeedback?.Shake(.133f);
                        PuppetContact(puppetEnd,puppetEnd,3.15f,puppetEnd);
                    }
                    if (Crossed(.85f)) PuppetFoley.Play(Sound.Pull,body.position);
                    break;
            }
            if (t<1f) return;
            if (attack==FlyingDolls) foreach (var doll in minions) doll?.Hide();
            attack=-1;
            nextAttack=clock+Mathf.Max(.70f,RecoveryWindow(variant,phase,HardPatterns)*TacticalRecovery);
        }

        private void DrawPuppet()
        {
            if (attack<0)
            {
                warningMesh?.Hide();
                return;
            }
            EnsureTellMesh();
            warningMesh.Begin();
            var f=warningMesh.Solids(warningRoot.worldToLocalMatrix,CombatVisuals.Flash(.5f));
            float t=ActionProgress;
            var anchor=Stage04PuppetArt.Yoke(rig);
            switch (attack)
            {
                case Shears: DrawShears(f,t); break;
                case FlyingDolls: DrawSwingingDolls(f,t); break;
                case HookDash: DrawHookDash(f,t); break;
                case Pendulum: DrawPendulum(f,anchor,t); break;
                case DropSlam: DrawDrop(f,anchor,t); break;
                default:
                    float main=(clock-startAttack)/(PrimaryImpactProgress*attackDuration);
                    float next=impact ? 1f-(followAt-clock)/FollowWindup : 0f;
                    for (int i=0;i<laneCount;i++)
                    {
                        Lane lane=lanes[i];
                        float beat=lane.Follow ? next : main;
                        Vector3 axis=Direction(lane.From,lane.To);
                        Vector3 side=Vector3.Cross(Vector3.up,axis);
                        if (lane.Kind==Beat.Strike) DrawHook(f,lane,axis,side,main);
                        else if (lane.Kind==Beat.Thread && beat>0 && beat<1)
                        {
                            int hand=Vector3.Dot(lane.From-attackPoint,AcrossStage)>0 ? 1 : 0;
                            Vector3 wrist=Stage04PuppetArt.Hand(rig,hand);
                            float open=Ease(0,.35f,beat);
                            var pin=Vector3.Lerp(wrist+axis*.38f,lane.From+Vector3.up*.16f,Ease(.65f,1f,beat));
                            Cord(f,wrist,pin,.016f,ThreadRed);
                            Blade(f,pin-axis*(.12f*open),pin+axis*(.39f*open),.058f*open);
                        }
                    }
                    break;
            }
            warningMesh.Upload();
        }

        // A forged edge with a spine and a polished bevel.
        private static void Blade(AttackSolids f,Vector3 start,Vector3 tip,float width)
        {
            Vector3 axis=tip-start;
            if (axis.sqrMagnitude<.00001f || width<.001f) return;
            Vector3 normal=Vector3.Cross(Vector3.up,axis).normalized;
            f.Ring(start,axis,width*.74f,SteelBack,true,false,.27f);
            f.Ring(start+axis*.13f,axis,width,SteelEdge,false,false,.27f);
            f.Ring(start+axis*.79f,axis,width*.55f,SteelBack,false,false,.21f);
            f.Ring(tip,axis,.003f,SteelEdge,false,true,.18f);
            Cord(f,start+normal*width*.32f,tip,.012f,SteelEdge);
        }

        private void DrawShears(AttackSolids f,float t)
        {
            float open=Ease(0,.29f,t)*(1-Ease(.78f,1f,t));
            if (open<.005f) return;
            for (int i=0;i<2;i++)
            {
                ScissorEdge(t,i,out var pivot,out var tip);
                Vector3 edge=Direction(pivot,tip), side=Vector3.Cross(Vector3.up,edge);
                Vector3 handle=pivot-edge*(.51f*open);
                Vector3 wrist=Stage04PuppetArt.Hand(rig,1-i);
                Cord(f,wrist,handle,.038f*open,Walnut);
                Cord(f,handle,pivot,.062f*open,Brass);
                for (int j=0;j<=16;j++)
                {
                    float a=j*Mathf.PI/8f;
                    Vector3 grip=handle+open*(side*(.14f*Mathf.Cos(a))+edge*(.23f*Mathf.Sin(a)));
                    f.Ring(grip,edge*(.23f*Mathf.Cos(a))-side*(.14f*Mathf.Sin(a)),.039f*open,
                        Brass,j==0,j==16);
                }
                Blade(f,pivot,tip,.164f*open);
                Cord(f,pivot-Vector3.up*.103f,pivot+Vector3.up*.103f,.128f*open,Brass);
                if (t>=.71f && t<.93f && CombatVisuals.Density>.01f)
                    f.Debris(pivot+edge*1.72f,(t-.71f)/.22f,.62f,.34f,.038f,3.8f+i,7,
                        Brass,SteelEdge,attackPoint.y);
            }
        }

        private void DrawSwingingDolls(AttackSolids f,float t)
        {
            for (int i=0;i<2;i++)
            {
                float start=DollStart+DollGap*i, end=start+DollFlight;
                float release=Ease(.035f+.07f*i,start,t), recover=Ease(end,end+.15f,t);
                float show=Ease(.01f,.16f,t)*(1-recover);
                if (show<.001f) { minions[i]?.Hide(); continue; }
                Vector3 hand=Stage04PuppetArt.Hand(rig,i);
                Vector3 hitch=hand+Vector3.up*(.45f+show*.66f);
                Vector3 p=Vector3.Lerp(hand,DollAt(t,i),release*(1-recover));
                p.y+=.8f*Mathf.Sin(Mathf.PI*release)+.74f*Mathf.Sin(Mathf.PI*recover);
                Vector3 dir=Direction(DollAt(start,i),DollAt(end,i));
                var doll=minions[i]??=Stage04BossMinionArt.Build(transform,0);
                doll.Pose(p,dir,clock-startAttack,release*(1-Ease(start,start+.13f,t)),1-show);
                float lean=Ease(start-.12f,start+.08f,t)*(1-Ease(end-.11f,end+.06f,t));
                // Rotate around the chest so the torso stays on the swept path.
                Vector3 chest=doll.transform.TransformPoint(Vector3.up*.48f);
                doll.transform.localRotation*=Quaternion.Euler(51f*lean,0,(i==0 ? 1 : -1)*19f*lean);
                doll.transform.position+=chest-doll.transform.TransformPoint(Vector3.up*.48f);
                var crown=doll.transform.TransformPoint(Vector3.up*.89f);
                Cord(f,hand,hitch,.021f*show,Brass);
                for (int k=-1;k<=1;k+=2)
                {
                    Vector3 shoulder=crown+doll.transform.right*(k*.118f);
                    f.Arc(hitch,(shoulder+hitch)*.5f-Vector3.up*(.35f*(1-lean)),
                        shoulder,.021f*show,Linen,ThreadRed);
                }
            }
        }

        private void DrawHookDash(AttackSolids f,float t)
        {
            float reach=Ease(.06f,.29f,t)*(1-Ease(.77f,.97f,t));
            if (reach<.01f) return;
            DashEdge(t,out var grip,out var tip);
            Vector3 wrist=Stage04PuppetArt.Hand(rig,1);
            Vector3 axis=Direction(grip,tip), side=Vector3.Cross(Vector3.up,axis);
            for (int i=-1;i<=1;i++)
            {
                var joint=tip-axis*(.24f*reach)+side*(.15f*i*reach)+Vector3.up*.13f;
                var basePoint=Vector3.Lerp(wrist,grip,.64f)+side*(.077f*i);
                Cord(f,wrist,basePoint,.045f*reach,Walnut);
                Cord(f,basePoint,joint,.042f*reach,Brass);
                f.Arc(joint,joint+axis*.55f*reach-Vector3.up*.1f,
                    tip+side*(.19f*i)+Vector3.up*-.23f,.088f*reach,SteelBack,SteelEdge,.72f);
            }
            if (t>.31f && t<.8f && CombatVisuals.Density>.01f)
            {
                for (int i=0;i<5;i++)
                {
                    float time=.31f+.064f*i;
                    if (t<time || t-time>.23f) continue;
                    f.Debris(CarriageAt(time),(t-time)/.23f,.52f,.25f,.043f,i*1.62f,5,Walnut,Linen,attackPoint.y);
                }
            }
        }

        private void DrawDrop(AttackSolids f,Vector3 anchor,float t)
        {
            float taut=Ease(.07f,.23f,t)*(1-Ease(.35f,LandAt,t))+Ease(.73f,.86f,t)*(1-Ease(.9f,1f,t));
            if (taut>.01f)
                for (int i=-1;i<=1;i+=2)
                {
                    var eye=anchor+AcrossStage*(i*.64f);
                    Cord(f,eye,eye+Vector3.up*(2.45f*taut)-facing*(.72f*taut),.031f*taut,Brass);
                }
            if (t<LandAt || t>.86f) return;
            float age=(t-LandAt)/.37f;
            int n=CombatVisuals.Details(21,8);
            for (int i=0;i<n;i++)
            {
                float angle=i*2.39996f, u=Mathf.Clamp01(age*(1.14f+.112f*(i%4)));
                if (u>=1f) continue;
                var dir=facing*Mathf.Cos(angle)+AcrossStage*Mathf.Sin(angle);
                var side=Vector3.Cross(Vector3.up,dir);
                Vector3 p=puppetEnd+dir*(.47f+(.97f+.11f*(i%3))*u*(2-u));
                float bounce=4*u*(1-u);
                p.y+=.038f+(.22f+.16f*(i%4))*bounce;
                float size=(1-u)*.13f;
                f.Chip(p,side*size,Vector3.up*(.37f*size),
                    (dir+Vector3.up*Mathf.Sin(angle+u*7f))*(size*1.9f),Walnut,Linen);
            }
        }

        private void DrawPendulum(AttackSolids f,Vector3 anchor,float t)
        {
            float size=Ease(0,.19f,t)*(1-Ease(.88f,1f,t));
            if (size<.002f) return;
            Vector3 rest=WeightPoint(t);
            var p=Vector3.Lerp(anchor,rest+Vector3.up*1.67f,Ease(0,.26f,t));
            p=Vector3.Lerp(p,rest,Ease(.09f,SwingStart,t));
            p=Vector3.Lerp(p,anchor,Ease(SwingEnd,1f,t));
            Vector3 axis=Direction(attackPoint,p),rim=Vector3.Cross(Vector3.up,axis);
            Cord(f,anchor,p,.037f,Walnut);
            for (int i=-1;i<=1;i+=2)
                Cord(f,anchor+AcrossStage*(i*.16f),p+rim*(i*.27f),.021f,Brass);
            WatchFace(f,p,axis,rim,.52f*size,t*6f);
        }

        private void DrawHook(AttackSolids f, Lane lane, Vector3 axis, Vector3 side, float t)
        {
            float open = Ease(0,.38f,t) * (1-Ease(1.13f,1.48f,t));
            if (open < .005f) return;
            Vector3 wrist = Stage04PuppetArt.Hand(rig,1);
            Vector3 up = Vector3.up;
            float strike = Ease(.66f,1f,t)*(1-Ease(1.04f,1.44f,t));
            Vector3 basePoint = Vector3.Lerp(wrist, lane.From+up*.44f, strike);
            Vector3 tip = Vector3.Lerp(wrist+(axis*.82f+up*.45f)*open,lane.To+up*.07f,strike);
            Vector3 joint = tip+up*(.49f*open)-axis*(.17f*open);
            float spread = Vector3.Dot(axis, body.right);
            Vector3 elbow = Vector3.Lerp(basePoint,joint,.52f)
                + (up*.54f + side*(spread*.72f))*open*(1f-strike);
            Cord(f,wrist,basePoint,.032f,ThreadRed);
            Cord(f,basePoint,elbow,.064f*open,Walnut);
            Cord(f,elbow,joint,.048f*open,Walnut);
            Cord(f,elbow-side*.081f*open,elbow+side*.081f*open,.082f*open,Brass);
            f.Arc(basePoint+side*.054f,elbow+up*.062f,joint+side*.054f,.026f*open,Linen,Brass);
            Cord(f,joint-side*.09f*open,joint+side*.09f*open,.082f*open,Brass);
            f.Arc(joint,joint+(axis*.52f-up*.37f)*open,tip,.119f*open,Brass,Linen,.57f,12);
            if (t >= 1f && CombatVisuals.Density > .01f)
                f.Debris(lane.To,(t-1f)*2.1f,.49f,.31f,.049f,axis.x*8f,6,Walnut,Brass,lane.To.y);
        }

        private static void WatchFace(AttackSolids f, Vector3 p, Vector3 axis, Vector3 x,
            float r, float turn)
        {
            Vector3 y = Vector3.Cross(axis,x);
            Vector3 depth = axis * r * .31f;
            Color edge = CombatVisuals.Hazard(Linen);
            f.Lathe(p-depth,x,y,0,Walnut,true);
            f.Lathe(p-depth,x,y,r,Brass);
            f.Lathe(p-depth*.78f,x,y,r,Walnut);
            f.Lathe(p-depth*.76f,x,y,r*.78f,Brass);
            f.Lathe(p+depth*.76f,x,y,r*.78f,ThreadRed);
            f.Lathe(p+depth*.78f,x,y,r,Walnut);
            f.Lathe(p+depth,x,y,r,Brass);
            f.Lathe(p+depth*1.04f,x,y,r*.81f,edge);
            f.Lathe(p+depth*1.04f,x,y,r*.72f,Walnut);
            f.Lathe(p+depth*1.04f,x,y,0,Walnut);
            Vector3 face = p+depth*1.07f;
            const int n = 12;
            for (int j=0; j<n; j++)
            {
                float a = j*(2f*Mathf.PI/n);
                Vector3 v = (x*Mathf.Cos(a)+y*Mathf.Sin(a))*r;
                Cord(f,face+v*.52f,face+v*.69f,.056f*r,Brass);
            }
            Cord(f,face,face+(x*Mathf.Sin(turn)+y*Mathf.Cos(turn))*(r*.64f),.048f*r,edge);
            Cord(f,face,face+(x*Mathf.Sin(turn*.21f)+y*Mathf.Cos(turn*.21f))*(r*.4f),.065f*r,ThreadRed);
            Cord(f,p+depth,face+axis*(r*.12f),r*.139f,Brass);
        }
    }
}
