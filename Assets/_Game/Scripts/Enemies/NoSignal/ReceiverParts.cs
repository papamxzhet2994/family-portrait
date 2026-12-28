using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // Bakelite, tarnished brass and ceramic shared by the wind-up, contact and wreck.
    internal static class ReceiverParts
    {
        internal static readonly Color Rubber=new(.12f,.098f,.082f);
        internal static readonly Color Brass=new(.78f,.48f,.22f);
        internal static readonly Color Ceramic=new(.83f,.77f,.62f);

        internal static void Plug(AttackSolids f,Vector3 p,Quaternion rotation,float scale,Color pin)
        {
            var z=rotation*Vector3.forward*scale;
            var x=rotation*Vector3.right;
            var y=rotation*Vector3.up;
            f.Lathe(p-z*.36f,x,y,.062f*scale,Rubber,true);
            f.Lathe(p-z*.22f,x,y,.104f*scale,Rubber);
            f.Lathe(p-z*.11f,x,y,.194f*scale,Rubber*1.63f);
            f.Lathe(p+z*.10f,x,y,.21f*scale,Rubber);
            f.Lathe(p+z*.145f,x,y,.223f*scale,Brass);
            f.Lathe(p+z*.17f,x,y,.20f*scale,Ceramic);
            f.Lathe(p+z*.17f,x,y,.001f*scale,Rubber);
            for (int i=-1;i<=1;i+=2)
            {
                var socket=p+z*.16f+x*(.103f*i*scale);
                BossCueMesh.Cord(f,socket,socket+z*.26f,.038f*scale,pin,.43f);
                BossCueMesh.Cord(f,socket,socket+z*.05f,.06f*scale,Rubber);
            }
        }

        internal static void Tube(AttackSolids f,Vector3 p,Quaternion q,float r,Color glass,Color filament)
        {
            var x=q*Vector3.right;
            var y=q*Vector3.up;
            var z=q*Vector3.forward*r;
            f.Lathe(p-z*1.26f,x,y,.04f*r,Rubber,true);
            f.Lathe(p-z*1.23f,x,y,.78f*r,Rubber);
            f.Lathe(p-z*.74f,x,y,.84f*r,Brass);
            f.Lathe(p-z*.6f,x,y,.75f*r,Rubber);
            f.Lathe(p-z*.52f,x,y,.86f*r,glass*.6f);
            f.Lathe(p+z*.58f,x,y,.89f*r,glass);
            f.Lathe(p+z*.94f,x,y,.65f*r,filament);
            f.Lathe(p+z*1.12f,x,y,.065f*r,glass);
            for (int i=0;i<5;i++)
            {
                float a=i*1.256637f;
                var radial=(x*Mathf.Cos(a)+y*Mathf.Sin(a))*r;
                BossCueMesh.Cord(f,p+radial*.54f-z,p+radial*.56f-z*1.76f,.094f*r,Brass);
                BossCueMesh.Cord(f,p+radial*.855f-z*.45f,p+radial*.895f+z*.55f,.092f*r,filament,.87f);
            }
        }

        internal static void BurstTube(AttackSolids f,float t,float radius,bool body,Color glass,Color hot)
        {
            // Projectile space faces out of the wall, or into the target on a hit.
            Vector3 axis=body ? Vector3.back : Vector3.forward;
            float fade=1-FoeRig.Ease(.48f,1,t);
            if (fade<=.001f) return;
            var rebound=axis*(radius*(.54f+1.74f*t))+Vector3.up*(radius*t*(2-6*t));
            var q=Quaternion.Euler(247*t,89*t,113*t);
            Vector3 stem=q*Vector3.forward*(radius*fade);
            BossCueMesh.Cord(f,rebound-stem*.36f,rebound+stem*.23f,radius*.72f*fade,Rubber);
            BossCueMesh.Cord(f,rebound+stem*.18f,rebound+stem*.31f,radius*.74f*fade,Brass);
            for (int j=-1;j<=1;j+=2)
            {
                var pin=rebound+q*Vector3.right*(j*.38f*radius*fade);
                BossCueMesh.Cord(f,pin,pin-stem*.84f,.097f*radius*fade,Brass);
            }
            int shards=CombatVisuals.Details(12,4);
            for (int j=0;j<shards;j++)
            {
                float a=j*2.39996f;
                var dir=Vector3.right*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
                var p=(dir*(.49f+(2.1f+.79f*Mathf.Cos(5*a))*t)+axis*(.41f+2.35f*t)
                    +Vector3.up*t*(3.52f-6.8f*t))*radius;
                var spin=Quaternion.Euler(411*t,233*t+a*53,146*t+21*j);
                float size=radius*fade*(.37f+.16f*Mathf.Sin(a));
                f.Chip(p,spin*Vector3.right*size,spin*Vector3.up*(size*.2f),
                    spin*Vector3.forward*(1.9f*size),glass,hot);
            }
            Swarf(f,axis*radius,axis,t,8,hot);
        }

        // Hot metal sheared off at contact. Each sliver follows a short arc
        // with a smaller second bounce before it loses its heat.
        internal static void Swarf(AttackSolids f,Vector3 origin,Vector3 direction,float age,int count,Color hot)
        {
            if (age>=1 || age<0) return;
            var side=Vector3.Cross(Vector3.up,direction);
            int amount=CombatVisuals.Details(count);
            for (int j=0;j<amount;j++)
            {
                float a=j*2.39996f;
                float t=Mathf.Clamp01((age-.037f*(j%4))*(1.15f+.13f*Mathf.Cos(a)));
                if (t<=0 || t>=1) continue;
                float lift=t<.72f ? t*(.72f-t)*4 : (t-.72f)*(1-t)*2.7f;
                var drift=side*Mathf.Sin(a)+direction*(.35f+.65f*Mathf.Cos(a));
                var p=origin+drift*(t*(1.52f-.52f*t))+Vector3.up*(lift*(.74f+.43f*Mathf.Sin(a*4)));
                var velocity=drift+Vector3.up*(t<.72f ? 1.44f-4*t : 1.72f-2*t);
                BossCueMesh.Cord(f,p,p-velocity*(.13f*(1-t)),.021f*(1-t*t),
                    Color.Lerp(hot,Brass,t),1.25f*(1-t));
            }
        }

        internal static void Spark(AttackSolids f,Vector3 a,Vector3 b,float seed,float width,Color hot)
        {
            var axis=b-a;
            if (axis.sqrMagnitude<.0004f) return;
            var side=Vector3.Cross(axis.normalized,Vector3.up);
            for (int j=0;j<=12;j++)
            {
                float t=j/12f;
                float arch=4*t*(1-t);
                var p=a+axis*t+arch*(Vector3.up*(.126f+.084f*Mathf.Sin(seed+4.1f*j))
                    +side*(.067f*Mathf.Sin(seed*.64f+9.3f*j)));
                f.Ring(p,axis,width*(.38f+.62f*arch),hot,j==0,j==12,glow:.81f);
            }
        }
    }
}
