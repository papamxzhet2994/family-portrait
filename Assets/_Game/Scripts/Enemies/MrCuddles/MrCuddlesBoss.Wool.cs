using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private static readonly Color[] DyedWool = {
            new(.085f,.39f,.39f), new(.68f,.076f,.058f), new(.91f,.49f,.096f)
        };

        private void DrawSewing(float age,float progress)
        {
            if (state is not (State.Warn or State.Attack) ||
                move is not (CuddlesAttack.Yarn or CuddlesAttack.Carousel))
            {
                sewingView?.Clear();
                return;
            }
            sewingView ??= new BossCueMesh(transform,"Cuddles / sewing basket",castShadows:true);
            var form = sewingView.Begin();
            float t = state==State.Warn ? (progress-1)*CuddlesTiming.Windup(move) : age;
            if (move==CuddlesAttack.Yarn)
                for (int i=0;i<3;i++) DrawBall(form,i,t);
            else
                for (int i=0;i<2;i++) DrawReel(form,i,t);
            sewingView.Upload();
        }

        private void DrawBall(AttackSolids form,int i,float t)
        {
            float open = Ease(-.33f,.08f,t), tear = Ease(ScatterAt,ScatterAt+.18f,t);
            if (open<=0) return;
            var up = Vector3.up;
            var right = transform.right;
            var hand = Vector3.Lerp(Paw(0),Paw(1),i*.5f);
            var held = hand+transform.forward*.23f+up*(i==1 ? .45f : .07f);
            var p = Vector3.Lerp(held,Ball(i,t),Ease(.06f,ThrowAt,t));
            var dye = DyedWool[i];
            var highlight = Color.Lerp(dye,Wool,.5f);
            float roll = Vector3.Distance(Ball(i,ThrowAt),Ball(i,t))/BallSize;
            var spin = Quaternion.LookRotation(lanes[i].normalized)*Quaternion.Euler(roll*Mathf.Rad2Deg,30*i,39*i);
            float squash = .21f*Beat(t,BounceAt-.065f,BounceAt,BounceAt+.095f)
                +.12f*Beat(t,.92f,.98f,1.08f);
            float size = BallSize*open*(1-tear);
            if (size>.003f)
            {
                p.y -= squash*size;
                // Wound bands sit proud of a dark core. The outer loops roll
                // with distance, and compress against the boards at impact.
                for (int j=0;j<=8;j++)
                {
                    float a = (j-4)*Mathf.PI/8;
                    form.Ring(p+up*(Mathf.Sin(a)*size*.87f*(1-squash)),up,
                        Mathf.Cos(a)*size*.90f,dye*.66f,j==0,j==8);
                }
                int bands = CombatVisuals.Density>0 ? 14 : 6;
                for (int k=0;k<bands;k++)
                {
                    int pair = k/2;
                    var q = spin*Quaternion.Euler(52*(pair%3),55*(pair/3),18*pair);
                    var x=q*Vector3.right;
                    var y=q*up;
                    var shade = k==9 ? Wool : Color.Lerp(dye,highlight,(k%4)*.24f);
                    for (int j=0;j<=16;j++)
                    {
                        float a = j*Mathf.PI/8;
                        var r = (x*Mathf.Cos(a)+y*Mathf.Sin(a))*(size*(.846f+.012f*pair));
                        r += q*Vector3.forward*(size*(k%2==0 ? -.089f : .089f));
                        r.y *= 1-squash;
                        form.Ring(p+r,y*Mathf.Cos(a)-x*Mathf.Sin(a),.094f*size,shade,j==0,j==16);
                    }
                }
            }
            if (t<ThrowAt) return;
            float age = Mathf.InverseLerp(ScatterAt,YarnEnd,t);
            var side = Vector3.Cross(up,lanes[i].normalized);
            for (int j=0;j<=20;j++)
            {
                float u=j*.05f;
                var point = Ball(i,t-.31f*u);
                point.y = Mathf.Max(baseY+.045f,point.y-.32f-.65f*u);
                point += side*(Mathf.Sin(13*u-17*t+i)*u*.27f);
                form.Ring(point,-lanes[i],.039f*(1-.76f*u)*(1-age),Color.Lerp(dye,highlight,u),j==0,j==20);
            }
            if (t<ScatterAt) return;
            form.Debris(p,age,.85f,.91f,.086f,i*3.1f,CombatVisuals.Details(15,4),dye,highlight,baseY);
            for (int j=0;j<5;j++)
            {
                Vector3 v = Quaternion.AngleAxis(j*137f,up)*right;
                var tip = p+v*(age*.98f)+up*(1.9f*age*(1-age)-.31f*age);
                form.Arc(p,p+up*(.44f+age)+Vector3.Cross(up,v)*.38f,tip,.047f*(1-age),dye,highlight);
            }
        }

        private void DrawReel(AttackSolids form,int i,float t)
        {
            float grow = Ease(-.35f,-.04f,t)*(1-Ease(SpinEnd+.22f,CarouselEnd,t));
            if (grow<=0) return;
            var up = Vector3.up;
            var grip = Paw(i);
            float stretch = Ease(-.02f,SpinStart,t)*(1-Ease(SpinEnd,SpinEnd+.31f,t));
            var end = Reel(i,t);
            var radial = Direction(end-origin);
            var across = Vector3.Cross(up,radial);
            var p = Vector3.Lerp(grip+radial*.27f,end,stretch)+up*(1.08f*4f*stretch*(1-stretch));
            var apex = origin+up*3.7f+radial*.64f-across*.48f;
            var bow = Vector3.Lerp((grip+p)*.5f,apex,stretch);
            form.Arc(grip,bow,p,.046f*grow,Wool,Cotton,1,18);
            form.Arc(grip,bow+across*.13f,p,.025f*grow,Cotton,Wool,1,18);
            float r=ReelSize*grow;
            var axis = (up+radial*.52f+across*(.32f*Mathf.Sin(t*14f))).normalized;
            var dye = i==0 ? DyedWool[1] : DyedWool[0];
            // Lacquered wooden flanges, inset spindle holes and wrapped thread.
            var x = Vector3.Cross(axis,across).normalized;
            var y = Vector3.Cross(axis,x);
            var wood = new Color(.71f,.38f,.17f);
            for (int k=-1;k<=1;k+=2)
            {
                var z=axis*(k*r);
                form.Lathe(p+z*.69f,x,y,r*.19f,Cotton*.32f,true);
                form.Lathe(p+z*.69f,x,y,r*.96f,Cotton);
                form.Lathe(p+z*.74f,x,y,r,Wool);
                form.Lathe(p+z*.87f,x,y,r,wood);
                form.Lathe(p+z*.94f,x,y,r*.92f,Wool);
                form.Lathe(p+z*.94f,x,y,r*.78f,wood);
                form.Lathe(p+z*.94f,x,y,r*.35f,wood*.75f);
                form.Lathe(p+z*.94f,x,y,r*.3f,Wool);
                form.Lathe(p+z*.88f,x,y,r*.22f,Cotton*.32f);
                form.Lathe(p+z*.87f,x,y,0,Cotton*.22f);
            }
            for (int j=0;j<=16;j++)
                form.Lathe(p+axis*(r*.087f*(j-8)),x,y,r*(j%2==0?.69f:.8f),
                    j%2==0 ? dye*.54f : Color.Lerp(dye,Wool,.22f),j==0);
            for (int j=0;j<=40;j++)
            {
                float a=j*.3927f+t*12f;
                var wrap=p+axis*(r*.032f*(j-20))+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*(r*.78f);
                form.Ring(wrap,y*Mathf.Cos(a)-x*Mathf.Sin(a),.053f*r,Color.Lerp(dye,Wool,.56f),j==0,j==40);
            }
            if (t<=SpinStart || stretch<.01f) return;
            // Loose ends trail along the actual orbit, including the lift at walls.
            for (int k=0;k<2;k++)
            for (int j=0;j<=16;j++)
            {
                float u=j/16f;
                var trail = Reel(i,t-u*(k==0?.145f:.105f));
                trail += up*(.22f*Mathf.Sin(9*u+t*17f)+.16f*k)+radial*(.16f*k);
                form.Ring(Vector3.Lerp(p,trail,stretch),-across,.049f*(1-u)*stretch,
                    k==0 ? dye : Wool,j==0,j==16);
            }
        }
    }
}
