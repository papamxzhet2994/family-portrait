using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed class AlbumMemory
    {
        readonly Transform stage, lever, bolt;
        readonly AlbumRig boy, sister, father;
        readonly Vector3 origin;
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        internal float Lens {get; private set;}

        internal AlbumMemory(Transform stage, IntroAlbumHeroProps props)
        {
            this.stage=stage;
            origin=stage.position;
            boy=Child(stage,false);
            sister=Child(stage,true);
            var glow=new GameObject("Hall skirting bounce").AddComponent<Light>();
            glow.transform.SetParent(stage,false);
            glow.transform.localPosition=new Vector3(-.25f,.245f,.09f);
            glow.type=LightType.Point;glow.range=1.12f;glow.intensity=.68f;
            glow.color=new Color(1,.66f,.4f);
            var adult=Object.Instantiate(Resources.Load<GameObject>("FamilyV42/Viktor"),stage,false);
            adult.name="Viktor outside the room";
            father=new AlbumRig(adult.transform);
            foreach(var r in adult.GetComponentsInChildren<Renderer>(true))
                if(!r.name.StartsWith("Leather boots"))r.enabled=false;
            var lockset=props.Spawn("PatinaLock",stage);
            lockset.localPosition=new Vector3(-.406f,.891f,-.044f);
            lockset.localRotation=Quaternion.Euler(0,180,0);
            lever=new GameObject("Lever spindle").transform;
            lever.SetParent(lockset,false);
            lever.position=lockset.position+up*.03f;
            foreach(var r in lockset.GetComponentsInChildren<Renderer>())
                if(r.name.Contains("arcing") || r.name.Contains("ribbing")) r.transform.SetParent(lever,true);
            bolt=new GameObject("Slide bolt").transform;
            bolt.SetParent(stage,false);
            bolt.localPosition=new Vector3(-.334f,.99f,-.072f);
        }

        internal Transform Bolt=>bolt;

        internal static AlbumRig Child(Transform parent,bool girl)
        {
            var asset=Resources.Load<GameObject>("FamilyAlbumCut/ChildActors/"+(girl?"BigSister":"Schoolboy"));
            var model=Object.Instantiate(asset,parent,false);
            model.name=girl?"Sonya at the threshold":"Adam at the threshold";
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen=true;
                var block=new MaterialPropertyBlock();
                if(r.name.StartsWith("Fisherman"))
                    block.SetColor("_BaseColor",girl?new Color(3.9f,3.0f,1.35f):new Color(3.6f,1.28f,1.25f));
                if(r.name.StartsWith("Neck rib"))r.enabled=false;
                if(r.name.StartsWith("Chestnut"))
                {
                    r.sharedMaterial=model.transform.Find("Fisherman knit").GetComponent<Renderer>().sharedMaterial;
                    block.SetColor("_BaseColor",new Color(.44f,.24f,.2f));
                }
                if(r.name.StartsWith("Enamel"))
                {
                    r.sharedMaterial=model.transform.Find("Fisherman knit").GetComponent<Renderer>().sharedMaterial;
                    block.SetColor("_BaseColor",new Color(6,4,2));
                }
                r.SetPropertyBlock(block);
            }
            return new AlbumRig(model.transform);
        }

        internal static void Ground(AlbumRig r,Vector3 hip,float yaw,float sit,bool girl)
        {
            r.Place(hip,yaw);
            float leg=girl?.44f:.37f;
            Vector3 step=r.Front*Mathf.Lerp(.022f,leg,sit);
            Vector3 basePoint=hip-up*hip.y+up*((girl?.066f:.058f)+Mathf.Floor(r.Root.parent.position.y));
            r.LeftLeg.Foot(basePoint+step-r.Side*.119f,r.Front-.07f*r.Side);
            r.RightLeg.Foot(basePoint+step*(1+.17f*sit)+r.Side*.113f,r.Front+.12f*r.Side);
            Rest(r);
        }

        static void Rest(AlbumRig r)
        {
            r.Left.Hand(r.Left.A.position-r.Side*.048f-up*.374f+r.Front*.082f,down+r.Front*.46f,r.Side,.24f);
            r.Right.Hand(r.Right.A.position+r.Side*.045f-up*.375f+r.Front*.09f,down+r.Front*.6f,-r.Side,.21f);
        }

        internal void Perform(int kind,float t,float speech)
        {
            bool first=kind==1;
            sister.Root.gameObject.SetActive(!first);
            father.Root.gameObject.SetActive(first);
            boy.Restore();sister.Restore();father.Restore();
            float E(float a,float b)=>Ease(a,b,t);
            float tryDoor=E(1.71f,2.08f)-E(2.38f,2.8f)+.67f*(E(3.02f,3.28f)-E(3.37f,3.73f));
            float hope=E(6.52f,7.56f)-E(9.98f,11.44f);
            float sit=first?E(10.03f,11.76f):1;
            float listen=first?0:E(.16f,1.49f);
            float answer=first?0:E(6.78f,8.35f);
            float pull=first?E(.27f,1.28f)-E(4.28f,5.17f)+hope:0;
            Vector3 hip=origin+new Vector3(-.656f-.045f*sit,.557f-.451f*sit+.018f*hope,-.396f+.097f*sit+.032f*pull);
            Ground(boy,hip,21+sit*53-5*answer,sit,false);
            boy.Bend(4+10*pull+13*sit-9*listen+12*Mathf.Sin(sit*Mathf.PI)+.8f*Mathf.Sin(t*2.7f),-5*pull,2*hope);
            Vector3 focus=origin+new Vector3(-.38f,.94f+.40f*hope-.51f*sit+.27f*listen-.19f*answer,-.025f);
            boy.Look(focus,-5*hope+10*answer);
            boy.Face(t,.3f,first || (t>1.92f&&t<3.19f || t>4.75f&&t<5.94f)?speech:0,first?10.33f:6.42f);
            lever.localRotation=Quaternion.Euler(0,0,first?-16*tryDoor:0);
            bolt.localPosition=new Vector3(-.34f+(first?.026f*(E(1.83f,2.04f)-E(2.38f,2.65f)):0),.99f,-.072f);
            if(first)
            {
                var grip=origin+new Vector3(-.551f,.936f-.018f*tryDoor,-.114f);
                boy.Right.Hand(grip,right+forward*.30f,down+forward*.12f,.65f,pull);
                boy.Left.Hand(hip+new Vector3(-.043f,.193f,.202f),right+up*.15f,down,.28f,sit);
                float left=E(6.1f,7.3f)+E(9.69f,10.48f);
                float rightStep=E(6.98f,8.12f)+E(10.26f,11.23f);
                float x=-1.52f+.42f*(left+rightStep);
                father.Place(origin+new Vector3(x,.956f,.315f),90+70*(E(7.1f,8.18f)-E(9.65f,10.4f)));
                father.LeftLeg.Foot(origin+new Vector3(-1.63f+.91f*left,.094f+.08f*Mathf.Abs(Mathf.Sin(left*Mathf.PI)),.382f),father.Front);
                father.RightLeg.Foot(origin+new Vector3(-1.31f+.75f*rightStep,.094f+.08f*Mathf.Abs(Mathf.Sin(rightStep*Mathf.PI)),.204f),father.Front);
                return;
            }

            // She folds down in one continuous pose. The last foot stays at the jamb.
            float settle=E(1.15f,3.08f), travel=E(-.37f,1.43f);
            float lean=E(4.4f,6.12f);
            Vector3 s=origin+new Vector3(.637f-1.205f*travel,.658f-.56f*settle,.689f-.354f*travel);
            float walk=1-E(.95f,1.44f);
            Ground(sister,s,-97-15*travel-9*lean,settle,true);
            for(int i=0;i<2;i++)
            {
                float phase=E(.1f+i*.41f,.59f+i*.41f)+E(.99f+i*.41f,1.46f+i*.41f);
                Vector3 p=origin+new Vector3(.442f+.20f*i-.633f*phase,.067f+.073f*Mathf.Abs(Mathf.Sin(phase*Mathf.PI)),.53f-.11f*phase+.20f*i);
                var leg=i==0?sister.LeftLeg:sister.RightLeg;
                if(walk>0)leg.Foot(Vector3.Lerp(leg.End.position,p,walk),sister.Front);
            }
            sister.Bend(5+22*Mathf.Sin(Mathf.PI*settle)+lean*9,-13*lean,-6*settle);
            sister.Look(origin+new Vector3(-.9f,.693f-.128f*lean,0),8*lean);
            sister.Face(t,1.75f,t>3.18f&&t<4.64f||t>5.99f?speech:0,2.45f);
            Vector3 touch=origin+new Vector3(-.621f,.458f,0);
            sister.Left.Hand(touch+new Vector3(.025f,-.067f,.078f),up-right*.22f,back,.08f,lean);
            sister.Right.Hand(s+new Vector3(-.21f,.134f,.076f),-right,down,.38f,settle);
            boy.Right.Hand(touch+new Vector3(-.016f,-.06f,-.078f),up+right*.24f,forward,.07f,answer);
            boy.Left.Hand(hip+new Vector3(.201f,.181f,.085f),right,down,.32f);
        }

        internal void Frame(int kind,float t,out Vector3 position,out Vector3 aim)
        {
            Vector3 a=boy.Eye-origin, b=sister.Eye-origin;
            Vector3 from,at;
            float lens;
            if(kind==1)
            {
                if(t<1.28f) (from,at,lens)=(new(.18f,1.08f,-1.34f),new(-.56f,.91f,-.24f),38);
                else if(t<3.86f) (from,at,lens)=(new(-.08f,1.03f,-.484f),new(-.372f,.928f,-.088f),29);
                else if(t<7.21f) (from,at,lens)=(new(.064f,1.146f,-.122f),a+down*.052f,34);
                else if(t<9.46f) (from,at,lens)=(new(-.524f,.03f,-.235f),new(-.645f,.021f,.206f),25);
                else (from,at,lens)=(new(.13f,.911f,-.263f),a+down*.123f,43);
            }
            else
            {
                if(t<3.18f) (from,at,lens)=(new(-1.79f,.95f,1.71f),new(-.33f,.75f-.27f*Ease(1,3,t),.39f),49);
                else if(t<4.67f || t>=9.6f) (from,at,lens)=(new(-1.365f,.726f,.151f),b+down*.06f,35);
                else if(t<5.97f) (from,at,lens)=(new(.068f,.71f,-.161f),a+down*.056f,33);
                else if(t<7.54f) (from,at,lens)=(new(-1.305f,.47f,.52f),new(-.63f,.504f,.15f),37);
                else (from,at,lens)=(new(.19f,.56f,-.44f),new(-.626f,.489f,-.239f),39);
            }
            Lens=lens;position=origin+from;aim=origin+at;
        }
    }
}
