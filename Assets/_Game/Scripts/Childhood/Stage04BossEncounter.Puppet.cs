using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;
using static FamilyPortrait.Enemies.BossCueMesh;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private const int Pendulum = 5, SpoolPress = 6;
        private const float SwingStart = .38f, SwingEnd = .84f, DropAt = .47f, CrushAt = .78f;
        private bool PuppetSpecial => variant == 0 && (attack is Pendulum or SpoolPress);
        private static readonly Color Walnut = new(.31f,.13f,.073f), Brass = new(.79f,.47f,.18f),
            ThreadRed = new(.67f,.092f,.095f), Linen = new(.99f,.79f,.51f);

        private Vector3 WeightPoint(float t, int index)
        {
            Vector3 side = Vector3.Cross(Vector3.up, facing);
            if (attack == Pendulum)
            {
                float arc = Mathf.Cos(Mathf.PI * Ease(SwingStart,SwingEnd,t));
                float a = arc * 1.13f;
                float height = .57f + .61f * arc * arc;
                return Clamp(attackPoint + 3.42f * (facing*Mathf.Cos(a) + side*Mathf.Sin(a)), .62f)
                    + Vector3.up * height;
            }
            float roll = Ease(.51f,CrushAt,t);
            float gap = Mathf.Lerp(3.43f,.48f,roll) + .43f*Ease(CrushAt,.92f,t);
            var mid = Clamp(attackPoint + facing*2.83f,.62f);
            return Clamp(mid + side*((index==0 ? -1 : 1)*gap),.62f) + Vector3.up*.48f;
        }

        // Sweep precisely the portion traversed since the last frame. Subdivide the
        // curved swing to avoid a chord cutting across the safe space inside it.
        private void TickClockwork(float dt)
        {
            bool swing = attack == Pendulum;
            float start = swing ? SwingStart : DropAt, end = swing ? SwingEnd : CrushAt;
            float t = ActionProgress, before = (clock-startAttack-dt)/attackDuration;
            if (!impact && t >= start)
            {
                impact = true;
                Stage04BossAudio.Play(0,2,attack,WeightPoint(start,0));
                if (!swing) cameraFeedback?.Shake(.057f);
            }
            if (!followReleased && t >= (swing ? .61f : CrushAt))
            {
                followReleased = true;
                Stage04BossAudio.Play(0,2,swing ? 1 : 0,WeightPoint(swing ? .61f : CrushAt,0));
                cameraFeedback?.Shake(swing ? .047f : .092f);
            }
            if (!landedContact && t >= start && before <= end)
            {
                float a = Mathf.Max(before,start), b = Mathf.Min(t,end);
                int steps = Mathf.Max(1,Mathf.CeilToInt((b-a)*72f));
                for (int i=0; i<(swing?1:2) && !landedContact; i++)
                {
                    Vector3 from = WeightPoint(a,i);
                    for (int j=1; j<=steps; j++)
                    {
                        Vector3 to = WeightPoint(Mathf.Lerp(a,b,j/(float)steps),i);
                        if (TouchesAttack(actor.position,from,to,swing ? 1.04f : .96f) &&
                            ClearPath(to,actor.position+Vector3.up*.65f,.04f))
                        {
                            landedContact = true;
                            Vector3 push = Direction(from,actor.position);
                            actorHealth.ApplyDirectedDamage(1f,push*3.1f,body.gameObject,push);
                            break;
                        }
                        from = to;
                    }
                }
            }
            if (t < 1f) return;
            attack = -1;
            nextAttack = clock + RecoveryWindow(variant,phase,HardPatterns);
        }

        private void DrawPuppet()
        {
            if (attack < 0 && barsUntil == 0 && !figures[0].Active && !figures[1].Active)
            {
                warningMesh?.Hide();
                return;
            }
            EnsureTellMesh();
            warningMesh.Begin();
            var f = warningMesh.Solids(warningRoot.worldToLocalMatrix,CombatVisuals.Flash(.5f));
            var up = Vector3.up;
            var yoke = Stage04PuppetArt.Yoke(rig);
            if (PuppetSpecial) DrawClockwork(f,yoke,ActionProgress);
            else if (attack >= 0)
            {
                float age = clock-startAttack;
                float main = age/(PrimaryImpactProgress*attackDuration);
                float next = impact ? 1f-(followAt-clock)/FollowWindup : 0f;
                for (int i=0; i<laneCount; i++)
                {
                    Lane lane = lanes[i];
                    float beat = lane.Follow ? next : main;
                    Vector3 axis = Direction(lane.From,lane.To);
                    Vector3 side = Vector3.Cross(up,axis);
                    if (lane.Kind == Beat.Strike)
                    {
                        DrawHook(f,lane,axis,side,main);
                        continue;
                    }
                    if (beat <= 0 || beat >= 1f) continue;
                    float open = Ease(0,.35f,beat);
                    if (lane.Kind == Beat.Bar)
                    {
                        float drop = Ease(.51f,1f,beat);
                        Vector3 offset = up*(2.5f*(1-drop));
                        Vector3 mid = (lane.From+lane.To)*.5f + offset;
                        DrawFrame(f,Vector3.Lerp(mid,lane.From+offset,open),
                            Vector3.Lerp(mid,lane.To+offset,open),yoke);
                    }
                    else if (lane.Kind is Beat.Thread or Beat.Shot)
                    {
                        int index = Vector3.Dot(lane.From-attackPoint+axis*.25f,body.right)>0 ? 1 : 0;
                        Vector3 wrist = Stage04PuppetArt.Hand(rig,index);
                        float release = Ease(.65f,1f,beat);
                        Vector3 origin = lane.From + up*(lane.Kind == Beat.Shot ? .83f : .16f);
                        Vector3 spool = wrist + axis*.38f + side*.09f;
                        if (lane.Kind == Beat.Shot)
                        {
                            float spread = Vector3.Dot(axis,body.right);
                            spool = Vector3.Lerp(wrist,attackPoint + up*1.41f + facing*.77f +
                                body.right*(spread*1.18f) + up*(.23f-.42f*Mathf.Abs(spread)),open);
                            origin += axis*.22f;
                        }
                        Vector3 pin = Vector3.Lerp(spool,origin,release);
                        Cord(f,wrist,pin,.016f,ThreadRed);
                        DrawReel(f,pin,axis,side,.146f*open,beat*9f);
                        if (lane.Kind == Beat.Thread)
                            f.Arc(pin-axis*.06f,pin+axis*.34f+up*.06f,pin+axis*.57f,
                                .045f*open,Brass,Linen,.65f,8);
                    }
                    else if (lane.Kind == Beat.Figure)
                    {
                        Vector3 wrist = Stage04PuppetArt.Hand(rig,i);
                        Vector3 knot = wrist + (axis*.44f-up*.34f)*open;
                        Cord(f,wrist,knot,.015f,Linen);
                        DrawReel(f,knot,up,side,.115f*open,beat*5f);
                    }
                }
            }
            foreach (BoxCollider bar in bars)
            {
                if (!bar || !bar.enabled) continue;
                Transform rail = bar.transform;
                Vector3 mid = rail.position-up*.46f, half = rail.forward*(bar.size.z*.5f);
                DrawFrame(f,mid-half,mid+half,yoke);
            }
            for (int i=0; i<figures.Length; i++)
            {
                Figure figure = figures[i];
                if (!figure.Active) continue;
                float age = clock-figure.Start, left = figure.End-clock;
                float jump = Ease(0,.34f,age);
                Vector3 wrist = Stage04PuppetArt.Hand(rig,i);
                Vector3 p = Vector3.Lerp(wrist-up*.62f,figure.Position,jump) + up*(.53f*Mathf.Sin(jump*Mathf.PI));
                float fade = figure.Fired ? Ease(0,.34f,.34f-left) : 0f;
                minions[i] ??= Stage04BossMinionArt.Build(transform,0);
                minions[i].Pose(p,Direction(figure.Position,figure.Target),age,
                    figure.Fired ? 0f : Ease(.30f,.94f,age),fade);
                Vector3 crown = p+up*(.76f*(1-fade));
                f.Arc(wrist,(wrist+crown)*.5f+up*(.55f-.41f*jump),crown,.021f*(1-fade),Brass,Linen);
            }
            warningMesh.Upload();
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
            DrawReel(f,joint,side,up,.13f*open,t*5f);
            f.Arc(joint,joint+(axis*.52f-up*.37f)*open,tip,.119f*open,Brass,Linen,.57f,12);
            if (t >= 1f && CombatVisuals.Density > .01f)
                f.Debris(lane.To,(t-1f)*2.1f,.49f,.31f,.049f,axis.x*8f,6,Walnut,Brass,lane.To.y);
        }

        private static void DrawFrame(AttackSolids f, Vector3 a, Vector3 b, Vector3 anchor)
        {
            Vector3 up = Vector3.up;
            Cord(f,a+up*.12f,b+up*.12f,.068f,Walnut);
            Cord(f,a+up*.82f,b+up*.82f,.064f,Walnut);
            for (int i=0; i<=4; i++)
            {
                Vector3 post = Vector3.Lerp(a,b,i*.25f);
                Cord(f,post,post+up*.92f,.053f,Walnut);
                Cord(f,post+up*.84f,post+up*.94f,.078f,Brass);
                if (i==0 || i==4) Cord(f,post+up*.94f,anchor,.012f,Brass);
                if (i==4) break;
                Vector3 other = post+(b-a)*.25f;
                Cord(f,post+up*.15f,other+up*.78f,.026f,ThreadRed);
                Cord(f,other+up*.15f,post+up*.78f,.019f,Linen);
            }
        }

        private void DrawClockwork(AttackSolids f, Vector3 anchor, float t)
        {
            bool swing = attack == Pendulum;
            float start = swing ? SwingStart : DropAt;
            float end = swing ? SwingEnd : CrushAt;
            float lower = Ease(swing ? .04f : .26f,start,t);
            float retract = Ease(end,1f,t);
            float size = Ease(0,.18f,t)*(1-Ease(.89f,1f,t));
            if (size < .002f) return;
            Vector3 side = Vector3.Cross(Vector3.up,facing);
            for (int i=0; i<(swing ? 1 : 2); i++)
            {
                Vector3 hook = swing ? anchor : Stage04PuppetArt.Hand(rig,i);
                Vector3 rest = WeightPoint(t,i);
                Vector3 high = rest + Vector3.up*2.14f;
                Vector3 p = Vector3.Lerp(Vector3.Lerp(hook,high,Ease(0,.27f,t)),rest,lower);
                p = Vector3.Lerp(p,hook,retract);
                Cord(f,hook,p,.034f,ThreadRed);
                if (swing)
                {
                    var normal = Direction(attackPoint,p);
                    Vector3 rim = Vector3.Cross(Vector3.up,normal);
                    Cord(f,hook+side*.16f,p+rim*.27f,.021f,Brass);
                    Cord(f,hook-side*.16f,p-rim*.27f,.021f,Brass);
                    DrawReel(f,p,normal,rim,.52f*size,t*6f,true);
                }
                else
                {
                    float turn = (i==0 ? 1 : -1)*(3.43f-Mathf.Abs(Vector3.Dot(rest-attackPoint,side)))/.48f;
                    DrawReel(f,p,facing,side,.48f*size,turn);
                }
            }
            if (!swing && t>=CrushAt && CombatVisuals.Density>.01f)
                f.Debris((WeightPoint(CrushAt,0)+WeightPoint(CrushAt,1))*.5f,
                    (t-CrushAt)/(1-CrushAt),1.27f,.88f,.076f,1.3f,14,Brass,Linen,attackPoint.y);
        }

        private static void DrawReel(AttackSolids f, Vector3 p, Vector3 axis, Vector3 x,
            float r, float turn, bool clockFace=false)
        {
            Vector3 y = Vector3.Cross(axis,x);
            Vector3 depth = axis * r * (clockFace ? .31f : .82f);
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
            int n = clockFace ? 12 : 6;
            for (int j=0; j<n; j++)
            {
                float a = j*(2f*Mathf.PI/n)+(clockFace ? 0f : turn);
                Vector3 v = (x*Mathf.Cos(a)+y*Mathf.Sin(a))*r;
                Cord(f,face+v*(clockFace ? .52f : .18f),face+v*.69f,.056f*r,Brass);
            }
            if (clockFace)
            {
                Cord(f,face,face+(x*Mathf.Sin(turn)+y*Mathf.Cos(turn))*(r*.64f),.048f*r,edge);
                Cord(f,face,face+(x*Mathf.Sin(turn*.21f)+y*Mathf.Cos(turn*.21f))*(r*.4f),.065f*r,ThreadRed);
            }
            Cord(f,p+depth,face+axis*(r*.12f),r*.139f,Brass);
        }
    }
}
