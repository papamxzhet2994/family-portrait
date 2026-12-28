using FamilyPortrait.Combat;
using UnityEngine;
using Finish = FamilyPortrait.Combat.AttackSolids.FinishType;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private struct Drop
        {
            public Vector3 Velocity, Offset;
            public float Delay, Radius;
        }

        private Drop[] drops;
        private const float Gravity=19.8f;
        private static readonly Color Oxblood=new(.34f,.038f,.032f);
        private static readonly Color Fresh=new(.49f,.070f,.046f);

        // A small number of distinct sources, with a related velocity for each
        // group. Heavy drops leave low, fine droplets carry further.
        private void PrepareSpill()
        {
            var random=new System.Random(1849);
            float Next() => (float)random.NextDouble();
            drops=new Drop[CombatVisuals.Details(82,6)];
            for (int i=0;i<drops.Length;i++)
            {
                int group=i%5;
                float angle=group switch { 0=>-39, 1=>23, 2=>107, 3=>-141, _=>-74 };
                Vector3 dir=Quaternion.AngleAxis(angle+49*(Next()-.5f),Up)*root.forward;
                float mass=Next();
                drops[i]=new Drop
                {
                    Offset=dir*(.11f+.045f*group)+Up*(Next()-.61f)*.41f,
                    Velocity=dir*((1.4f+Next()*4.23f)*(1.12f-.48f*mass))+
                        Up*((group==0 ? 4.65f : 2.8f)+Next()*2.13f-3.89f*mass),
                    Radius=.018f+.055f*mass*mass, Delay=.029f*group+Next()*.035f
                };
            }
        }

        private void Spatter(AttackSolids f,float time)
        {
            var source=Vector3.Lerp(center,collar,.49f);
            var main=InRoom(Vector3.Lerp(floor,source,.65f),room,floor.y+.005f);
            float spread=FoeRig.Ease(.08f,.96f,time);
            if (spread>.001f)
            {
                // Three overlapping, uneven edges spread with the grain of the floor.
                Puddle(f,main,root.forward,1.05f*spread,.71f*spread,1.07f,42,.022f);
                Puddle(f,main+root.right*(spread*.51f)+root.forward*(.32f*spread),
                    root.right,.79f*spread,.43f*spread,3.98f,29,.017f);
                Puddle(f,main-root.right*(spread*.42f)-root.forward*(.33f*spread),
                    root.forward,.52f*spread,.39f*spread,7.36f,26,.016f);
            }
            for (int i=0;i<drops.Length;i++)
            {
                ref readonly var drop=ref drops[i];
                float age=time-drop.Delay;
                if (age<=0) continue;
                var start=source+drop.Offset;
                // Leave time for the last rebound to finish before the room freezes the mesh.
                const float maxFlight=.81f;
                float vy=Mathf.Min(drop.Velocity.y,.5f*Gravity*maxFlight-(start.y-main.y)/maxFlight);
                float flight=(vy+Mathf.Sqrt(vy*vy+2*Gravity*Mathf.Max(.08f,start.y-main.y)))/Gravity;
                var horizontal=drop.Velocity-Up*drop.Velocity.y;
                var dir=horizontal.normalized;
                var side=Vector3.Cross(Up,dir);
                float r=drop.Radius;
                if (age<flight)
                {
                    var p=start+horizontal*age+Up*(vy*age-.5f*Gravity*age*age);
                    p=InRoom(p,room,p.y);
                    var velocity=horizontal+Up*(vy-Gravity*age);
                    float drag=Mathf.Clamp(velocity.magnitude*.29f,.95f,2.1f);
                    var along=velocity.normalized;
                    var width=side*(r/Mathf.Sqrt(drag));
                    SoftBody(f,p,width,along*(r*drag),Vector3.Cross(along,width),
                        Oxblood,Fresh,i,Finish.Liquid);
                    continue;
                }
                var land=InRoom(start+horizontal*flight,room,main.y+.001f*(i%4));
                float contact=age-flight;
                float pressure=.27f+.73f*FoeRig.Ease(0,.099f,contact);
                float length=r*pressure*(1.71f+.24f*horizontal.magnitude);
                Puddle(f,land,dir,length,r*pressure*1.25f,i*1.73f,12,.006f);
                if (r<.044f) continue;
                // The satellites break away on impact and stop when they touch down.
                for (int j=-1;j<=1;j+=2)
                {
                    float t=Mathf.Clamp01(contact/(.15f+.021f*(i%4)));
                    Vector3 skid=Quaternion.AngleAxis(j*(21+i%36),Up)*dir;
                    var tip=InRoom(land+skid*(t*r*(4.4f+.62f*(i%5))),room,land.y);
                    if (t<1)
                        SoftBody(f,tip+Up*(.57f*t*(1-t)),side*r*.35f,Up*r*.48f,dir*r*.35f,
                            Oxblood,Fresh,i,Finish.Liquid);
                    else Puddle(f,tip,skid,r*.70f,r*.49f,i,8,.004f);
                }
            }
        }

        private void Puddle(AttackSolids f,Vector3 p,Vector3 dir,float length,float width,float seed,int sides,float depth)
        {
            Vector3 across=Vector3.Cross(Up,dir);
            int middle=f.Sample(p+Up*depth,Color.Lerp(Clot,Oxblood,.62f),Finish.Liquid,0,0);
            for (int k=1;k<4;k++)
            {
                float reach=k switch {1=>.62f,2=>.94f,_=>1};
                float h=k switch {1=>.82f,2=>.58f,_=>0};
                int start=0;
                for (int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides;
                    float warp=.14f*Mathf.Sin(3*a+seed)+.085f*Mathf.Cos(5*a-seed)+.06f*Mathf.Sin(9*a+seed);
                    float u=Mathf.Cos(a)*reach*(1+warp);
                    float v=Mathf.Sin(a)*reach*(1+warp);
                    var q=InRoom(p+dir*(length*u)+across*(width*v),room,p.y+h*depth);
                    float dye=(k==3 ? .31f : .65f)+.23f*v+.39f*warp;
                    int index=f.Sample(q,Color.Lerp(Clot,Oxblood,dye),Finish.Liquid,u,v);
                    if (i==0) start=index;
                }
                if (k==1) f.Fan(middle,start,sides,true);
                else Connect(f,start,sides);
            }
        }
    }
}
