using FamilyPortrait.Combat;
using UnityEngine;
using Finish = FamilyPortrait.Combat.AttackSolids.FinishType;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        internal const float TubeBreakAt=.96f;
        private Vector3 glassCenter, looseLead;
        private Quaternion screenFrame, plugFrame;
        private static readonly Color Bottle=new(.19f,.32f,.33f);
        private static readonly Color Fracture=new(.71f,.82f,.75f);
        private static readonly Color Walnut=new(.31f,.157f,.083f);

        internal void FollowReceiver(Transform screen,Transform plug)
        {
            screenFrame=screen ? screen.rotation : root.rotation;
            glassCenter=screen ? screen.position-screen.right*.12f : center+root.forward*.66f;
            looseLead=plug ? plug.position : center+root.right;
            plugFrame=plug ? plug.rotation : root.rotation;
        }

        private void ShortCircuit(AttackSolids f,float t)
        {
            float pull=FoeRig.Ease(.11f,.88f,t);
            if (pull<=.002f) return;
            Vector3 x=screenFrame*Vector3.right,y=screenFrame*Up,z=screenFrame*Vector3.forward;
            var face=glassCenter+z*.065f;
            int cracks=CombatVisuals.Details(8,3);
            for (int i=0;i<cracks;i++)
            {
                float a=i*2.4f;
                Vector3 ray=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                float reach=(.22f+.26f*spray[i].y)*FoeRig.Ease(.12f+.042f*i,.78f,t);
                if (reach<.01f) continue;
                var prev=face;
                for (int j=1;j<=6;j++)
                {
                    float d=reach*j/6;
                    var edge=face+ray*d-z*(d*d*.33f)+Vector3.Cross(ray,z)*(.021f*Mathf.Sin(j*12.1f+i*8));
                    BossCueMesh.Cord(f,prev,edge,.012f,Color.Lerp(Fracture,Char,t));
                    if (j==3) BossCueMesh.Cord(f,edge,edge+(ray+Vector3.Cross(ray,z))*reach*.26f,.008f,Char);
                    prev=edge;
                }
            }
            if (CombatVisuals.Density>.01f && t<.77f)
                ReceiverParts.Spark(f,looseLead,face+x*.34f-y*.21f,t*28,.041f*pull,accent);
        }

        private void Wreck(AttackSolids f,float age)
        {
            float cool=FoeRig.Ease(.18f,1.19f,age);
            f.Strength*=1-.56f*cool;
            var face=screenFrame*Vector3.forward;
            int count=CombatVisuals.Details(49,10);
            for (int i=0;i<count;i++)
            {
                var seed=spray[i];
                bool wood=i%3==0;
                float a=wood ? 137.5f*i : 149f*(seed.x-.5f);
                var dir=Quaternion.AngleAxis(a,Up)*root.forward;
                var origin=wood ? center+dir*.38f : glassCenter+screenFrame*
                    new Vector3((seed.x-.5f)*.74f,(seed.z-.5f)*.63f,0);
                // The curved face caves inward before the glass is expelled.
                float delay=wood ? .02f : .087f+.048f*seed.y;
                float draw=wood ? 0 : FoeRig.Ease(0,delay,age);
                origin=Vector3.Lerp(origin,glassCenter-face*.27f,draw*.72f);
                float duration=.38f+.39f*seed.z;
                float t=Mathf.Clamp01((age-delay)/duration);
                float hop=Mathf.Clamp01((age-delay-duration)/(.14f+.13f*seed.x));
                float slide=hop*(2-hop);
                float scale=(wood ? .22f : .084f)*(.58f+1.12f*seed.y);
                var end=InRoom(floor+dir*(.47f+seed.z*(wood ? 1.74f : 2.98f)+slide*.24f),room,
                    floor.y+.014f+scale*(wood ? .14f : .12f));
                var p=Vector3.Lerp(origin,end,t*(1.21f-.21f*t));
                p.y+=t*(1-t)*(1.23f+3.15f*seed.y)+.41f*hop*(1-hop);
                var q=Quaternion.Euler(360*t,seed.x*360+t*191+slide*38,180*t+Mathf.Sin(hop*Mathf.PI)*26);
                Shard(f,p,q,scale,wood,seed);
            }
            Unplug(f,age);
            LastValve(f,age,cool);
            if (age<.52f)
                f.Debris(glassCenter,age/.52f,1.85f,.97f,.036f,7.23f,CombatVisuals.Details(24),
                    ReceiverParts.Brass,new Color(1f,.79f,.43f),floor.y);
        }

        // Two irregular faces with a bevel around the break. Glass has a wide
        // reflecting face and a pale edge, the veneer splits along its grain.
        private static void Shard(AttackSolids f,Vector3 p,Quaternion q,float scale,bool wood,Vector3 seed)
        {
            Vector3 x=q*Vector3.right*(scale*(wood ? .38f : .72f)),z=q*Vector3.forward*scale;
            Vector3 y=q*Up*(scale*(wood ? .14f : .12f));
            var dye=wood ? Walnut : Bottle;
            var rim=wood ? ReceiverParts.Brass : Fracture;
            var finish=wood ? Finish.Veneer : Finish.Glass;
            int n=f.Sample(p-y,dye,finish,.5f,.5f);
            for (int layer=0;layer<2;layer++)
            {
                for (int j=0;j<5;j++)
                {
                    float a=1.256637f*j+seed.z*.47f;
                    float r=(.71f+.33f*Mathf.Cos(a*3+seed.x*8))*(layer==0 ? 1 : .87f);
                    float u=r*Mathf.Cos(a),v=r*Mathf.Sin(a);
                    var point=p+x*u+z*v+y*(2*layer-1);
                    f.Sample(point,layer==0 ? rim : dye,finish,u,v);
                }
            }
            f.Fan(n,n+1,5,true);
            Connect(f,n+6,5);
            int top=f.Sample(p+y,dye,finish,.5f,.5f);
            f.Fan(top,n+6,5);
        }

        private void Unplug(AttackSolids f,float age)
        {
            float t=Mathf.Clamp01(age/.69f), hop=Mathf.Clamp01((age-.69f)/.28f);
            var toward=(root.right+root.forward*.54f).normalized;
            var end=InRoom(floor+toward*(1.85f+.38f*hop*(2-hop)),room,floor.y+.218f);
            var plug=Vector3.Lerp(looseLead,end,t)+Up*(4.8f*t*(1-t)+.76f*hop*(1-hop));
            var turn=Quaternion.Slerp(plugFrame,Quaternion.LookRotation(toward),t)*
                Quaternion.Euler(360*t+23*Mathf.Sin(hop*Mathf.PI),0,540*t);
            ReceiverParts.Plug(f,plug,turn,1,ReceiverParts.Brass);
            var anchor=Vector3.Lerp(center,floor+Up*.07f,FoeRig.Ease(0,.51f,age));
            var tail=plug-turn*Vector3.forward*.32f;
            float slack=FoeRig.Ease(0,1.13f,age);
            var previous=anchor;
            for (int i=0;i<=36;i++)
            {
                float u=i/36f;
                var p=Vector3.Lerp(anchor,tail,u)+root.forward*(Mathf.Sin(u*7.1f-slack*5)*.51f*4*u*(1-u));
                p.y=Mathf.Max(floor.y+.06f,p.y+Mathf.Sin(u*9f+age*7)*.29f*(1-t)*4*u*(1-u));
                f.Ring(p,i==0 ? toward : p-previous,.061f,ReceiverParts.Rubber,i==0,i==36);
                previous=p;
            }
        }

        private void LastValve(AttackSolids f,float age,float cool)
        {
            float t=Mathf.Clamp01(age/.56f), roll=FoeRig.Ease(.56f,1.19f,age);
            var end=InRoom(floor+root.forward*1.14f-root.right*(.62f+roll*.84f),room,floor.y+.183f);
            var p=Vector3.Lerp(glassCenter,end,t)+Up*(3.28f*t*(1-t));
            var q=root.rotation*Quaternion.Euler(360*t,27*t,-270*roll);
            var heat=Color.Lerp(new Color(1f,.57f,.24f),Char,cool);
            ReceiverParts.Tube(f,p,q,.194f,Bottle,heat);
            if (age>.56f && age<.92f && CombatVisuals.Density>.01f)
                ReceiverParts.Spark(f,p,p-q*Vector3.forward*.48f-Up*.13f,age*49,.031f*(1-cool),heat);
        }
    }
}
