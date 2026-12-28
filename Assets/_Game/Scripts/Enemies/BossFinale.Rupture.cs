using FamilyPortrait.Combat;
using UnityEngine;
using Finish = FamilyPortrait.Combat.AttackSolids.FinishType;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private Light ruptureLight;

        private void PrepareBurst()
        {
            if (kind==Breakup.Guest) PrepareSpill();
            if (CombatVisuals.Flash()<=.001f || CombatVisuals.Density<=.001f) return;
            var host=new GameObject("Reflected light");
            host.transform.SetParent(root,false);
            ruptureLight=host.AddComponent<Light>();
            ruptureLight.type=LightType.Point;
            ruptureLight.shadows=LightShadows.None;
            ruptureLight.range=3.85f;
            ruptureLight.intensity=0;
        }

        private void BurstLight(float time)
        {
            if (!ruptureLight) return;
            if (time>=.49f)
            {
                Object.Destroy(ruptureLight.gameObject);
                ruptureLight=null;
                return;
            }
            bool toy=kind==Breakup.Plush;
            float grow=FoeRig.Ease(-.37f,.028f,time);
            float cool=FoeRig.Ease(.025f,.49f,time);
            ruptureLight.transform.position=(toy ? seam : collar)+root.forward*.42f+Up*.28f;
            ruptureLight.color=toy ? new Color(1f,.72f,.42f) : new Color(.90f,.44f,.24f);
            ruptureLight.intensity=2.1f*grow*(1-cool)*CombatVisuals.Flash()*CombatVisuals.Density;
            if (kind==Breakup.Puppet)
            {
                ruptureLight.transform.position=center+root.forward*.31f;
                ruptureLight.color=new Color(1f,.63f,.24f);
            }
            if (kind==Breakup.Receiver)
            {
                ruptureLight.transform.position=glassCenter+root.forward*.31f;
                ruptureLight.color=Color.Lerp(new Color(.49f,.81f,1f),new Color(1f,.42f,.12f),cool);
                ruptureLight.intensity*=FoeRig.Ease(-.075f,.035f,time);
            }
        }

        // Join consecutive cross sections without splitting the surface normals
        // at the seam. The unfinished ends close into the first and last poles.
        private static void Connect(AttackSolids f,int start,int sides)
        {
            for (int j=0;j<sides;j++)
            {
                int a=start+j, b=start+(j+1)%sides;
                f.Join(a-sides,b-sides,a,b);
            }
        }

        private static void SoftBody(AttackSolids f,Vector3 p,Vector3 x,Vector3 y,Vector3 z,
            Color shade,Color light,float seed,Finish finish)
        {
            bool tuft=finish==Finish.Wadding;
            int sides=tuft ? 9 : 7;
            int rows=tuft ? 6 : 5;
            for (int k=0;k<=rows;k++)
            {
                float v=(float)k/rows;
                float height=-Mathf.Cos(v*Mathf.PI);
                float r=Mathf.Sin(v*Mathf.PI)*(tuft ? 1f : .91f+.25f*height);
                int start=0;
                for (int j=0;j<sides;j++)
                {
                    float u=(float)j/sides, a=u*2*Mathf.PI;
                    float warp=tuft ? .14f*Mathf.Sin(3*a+seed+v*5)+.095f*Mathf.Cos(5*a+seed) : 0;
                    var point=p+y*height+(x*Mathf.Cos(a)+z*Mathf.Sin(a))*(r*(1+warp));
                    float value=Mathf.Clamp01(.29f+.68f*v+warp*.9f);
                    int index=f.Sample(point,Color.Lerp(shade,light,value),finish,
                        tuft ? .28f+.17f*u : u,tuft ? .525f+.16f*v : v);
                    if (j==0) start=index;
                }
                if (k>0) Connect(f,start,sides);
            }
        }
    }
}
