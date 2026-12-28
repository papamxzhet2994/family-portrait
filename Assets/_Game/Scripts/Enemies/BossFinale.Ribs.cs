using FamilyPortrait.Combat;
using UnityEngine;
using Finish = FamilyPortrait.Combat.AttackSolids.FinishType;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private static readonly Color Ivory=new(.77f,.64f,.47f);
        private static readonly Color Marrow=new(.32f,.093f,.065f);

        // A connected pair and two shorter broken sections. Their flat sides,
        // thick ends and natural twist make the fragments read at room scale.
        private void BrokenRibs(AttackSolids f,float age)
        {
            for (int i=0;i<CombatVisuals.Details(3,1);i++)
            {
                float elapsed=age-i*.047f;
                if (elapsed<0) continue;
                float duration=i==0 ? .49f : .52f+i*.093f;
                float t=Mathf.Clamp01(elapsed/duration);
                float settle=Mathf.Clamp01((elapsed-duration)/.23f);
                var dir=Quaternion.AngleAxis(i==0 ? -54 : i==1 ? 142 : -116,Up)*root.forward;
                float size=i==0 ? 1f : i==1 ? .84f : .59f;
                float skid=settle*(2-settle);
                float distance=(i==0 ? .83f : 1.24f+.53f*i)+.16f*size*skid;
                var dest=InRoom(floor+dir*distance,room,floor.y+.018f+.087f*size);
                var p=Vector3.Lerp(center,dest,t*(1.17f-.17f*t));
                p.y+=.5f*Gravity*duration*duration*t*(1-t)+.37f*size*settle*(1-settle);
                var rest=Quaternion.LookRotation(dir,Up);
                float roll=(1-t)*(1-.46f*t);
                var q=rest*Quaternion.Euler((48+91*i)*roll,32*skid-93*(1-t),
                    (i==1 ? -286 : 165)*roll+13*Mathf.Sin(Mathf.PI*skid));
                Rib(f,p,q,size,i);
                if (i==0)
                {
                    var second=p+q*new Vector3(.012f,.026f,.142f);
                    Rib(f,second,q*Quaternion.Euler(-7,8,2),.91f,3);
                    var a=p+q*new Vector3(-.41f,.021f,-.076f);
                    SoftBody(f,a,q*Vector3.right*.13f,q*Up*.085f,q*Vector3.forward*.18f,Marrow,
                        new Color(.55f,.29f,.19f),1,Finish.Bone);
                }
            }
        }

        private void Rib(AttackSolids f,Vector3 p,Quaternion q,float scale,int seed)
        {
            const int segments=20,sides=10;
            float bend=.24f+.053f*seed;
            for (int k=0;k<=segments;k++)
            {
                float t=(float)k/segments;
                float a=Mathf.Lerp(-1.35f,1.12f+.07f*seed,t);
                var centerline=new Vector3(.52f*Mathf.Sin(a),.046f*Mathf.Sin(a*2),
                    bend*(Mathf.Cos(a)-.54f));
                var axis=new Vector3(.52f*Mathf.Cos(a),.092f*Mathf.Cos(a*2),-bend*Mathf.Sin(a)).normalized;
                var flat=Quaternion.AngleAxis(47*t-16,axis)*Vector3.Cross(axis,Up).normalized;
                var tall=Vector3.Cross(flat,axis);
                float neck=1-FoeRig.Ease(.07f,.27f,t);
                float width=.054f+.034f*neck+.013f*Mathf.Sin(t*4.2f);
                float depth=.031f+.028f*neck;
                float edge=k==0 ? .62f : 1;
                // Emit the two caps outside the contiguous run of cross sections.
                int tip=0;
                if (k==0)
                {
                    var end=p+q*((centerline-axis*.034f)*scale);
                    end=InRoom(end,room,Mathf.Max(floor.y+.015f,end.y));
                    tip=f.Sample(end,Marrow,Finish.Bone,.5f,t);
                }
                int start=0;
                for (int j=0;j<sides;j++)
                {
                    float angle=j*2*Mathf.PI/sides;
                    var section=flat*(width*Mathf.Cos(angle))+tall*(depth*Mathf.Sin(angle));
                    float jagged=k==segments ? .026f*Mathf.Sin(j*14.64f+seed) : 0;
                    var v=p+q*((centerline+section*edge+axis*jagged)*scale);
                    v=InRoom(v,room,Mathf.Max(floor.y+.015f,v.y));
                    float clean=FoeRig.Ease(.02f,.30f,t)*(1-.35f*FoeRig.Ease(.84f,1,t));
                    clean*=.83f+.16f*Mathf.Sin(angle+t*6+seed);
                    int n=f.Sample(v,Color.Lerp(Marrow,Ivory,clean),Finish.Bone,(float)j/sides,t);
                    if (j==0) start=n;
                }
                if (k==0) f.Fan(tip,start,sides,true);
                else Connect(f,start,sides);
                if (k==segments)
                {
                    // The darker marrow sits behind an uneven, pale broken edge.
                    var end=p+q*((centerline-axis*.024f)*scale);
                    end=InRoom(end,room,Mathf.Max(floor.y+.015f,end.y));
                    tip=f.Sample(end,Marrow,Finish.Bone,.5f,t);
                    f.Fan(tip,start,sides);
                }
            }
        }
    }
}
