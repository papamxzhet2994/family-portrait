using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed class AlbumMemory
    {
        // Textures referenced only by property blocks on the hidden set can be
        // unloaded when the apartment scene arrives. Keep them for this cut.
        readonly List<Texture> costumeMaps = new();
        readonly Transform stage, lever, bolt;
        readonly AlbumRig boy, sister, father;
        readonly Vector3 origin;
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        internal float Lens {get; private set;}

        internal AlbumMemory(Transform stage, IntroAlbumHeroProps props)
        {
            this.stage=stage;
            origin=stage.position;
            boy=Child(stage,false,costumeMaps);
            sister=Child(stage,true,costumeMaps);
            var glow=new GameObject("Hall skirting bounce").AddComponent<Light>();
            glow.transform.SetParent(stage,false);
            glow.transform.localPosition=new Vector3(-.25f,.245f,.09f);
            glow.type=LightType.Point;glow.range=1.12f;glow.intensity=.68f;
            glow.color=new Color(1,.66f,.4f);
            var spill=new GameObject("Light on the torn satchel").AddComponent<Light>();
            spill.transform.SetParent(stage,false);
            spill.transform.localPosition=new Vector3(-.84f,.47f,-1.16f);
            spill.type=LightType.Point;spill.range=.97f;spill.intensity=.68f;
            spill.color=new Color(.91f,.86f,1);
            var adult=Object.Instantiate(Resources.Load<GameObject>("FamilyV42/Viktor"),stage,false);
            adult.name="Viktor outside the room";
            father=new AlbumRig(adult.transform);
            foreach(var r in adult.GetComponentsInChildren<Renderer>(true))
                if(!r.name.StartsWith("Leather boots"))r.enabled=false;
            var lockset=props.Spawn("PatinaLock",stage);
            lockset.localPosition=new Vector3(-.406f,.891f,-.044f);
            lockset.localRotation=Quaternion.Euler(0,180,0);
            lever=IntroAlbumHeroProps.ArticulateLever(lockset,"Lever spindle");
            bolt=new GameObject("Slide bolt").transform;
            bolt.SetParent(stage,false);
            bolt.localPosition=new Vector3(-.334f,.99f,-.072f);
        }

        internal Transform Bolt=>bolt;

        internal static AlbumRig Child(Transform parent,bool girl,List<Texture> keepAlive=null)
        {
            var asset=Resources.Load<GameObject>("FamilyAlbumCut/ChildActors/"+(girl?"BigSister":"Schoolboy"));
            var model=Object.Instantiate(asset,parent,false);
            model.name=girl?"Sonya at the threshold":"Adam at the threshold";
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen=true;
                var block=new MaterialPropertyBlock();
                if(r.name.StartsWith("Anatomical"))
                {
                    block.SetColor("_BaseColor",girl?new Color(.83f,.836f,.82f):new Color(.91f,.925f,.9f));
                    block.SetTexture("_BaseMap",Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/"+(girl?"SisterSkin":"SchoolboySkin")));
                    block.SetFloat("_Smoothness",.13f);
                }
                if(r.name.StartsWith("Fisherman"))
                    block.SetColor("_BaseColor",girl?new Color(3.37f,2.44f,1.45f):new Color(3.21f,1.13f,1.23f));
                if(r.name.StartsWith("Tongue"))
                    block.SetColor("_BaseColor",new Color(.38f,.16f,.14f));
                if(r.name.StartsWith("Brow arcs"))
                {
                    block.SetColor("_BaseColor",new Color(.23f,.128f,.067f));
                    block.SetTexture("_BaseMap",Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/HairStrand"));
                    block.SetFloat("_Smoothness",.07f);
                }
                if(r.name.StartsWith("Irises"))
                {
                    block.SetColor("_BaseColor",new Color(.87f,.82f,.8f));
                    block.SetTexture("_BaseMap",Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/AmberIris"));
                    block.SetFloat("_Smoothness",.23f);
                }
                if(r.name.StartsWith("Groom "))
                {
                    block.SetColor("_BaseColor",AlbumPortrait.Hair(r,girl));
                    block.SetFloat("_Smoothness",.19f);
                }
                if(r.name.StartsWith("Ribbon"))
                {
                    r.sharedMaterial=model.transform.Find("Teeth").GetComponent<Renderer>().sharedMaterial;
                    block.SetColor("_BaseColor",new Color(.72f,.043f,.026f));
                    block.SetTexture("_BaseMap",Texture2D.whiteTexture);
                    block.SetFloat("_Smoothness",.15f);
                }
                AlbumKnit.Style(r,block,girl);
                if (keepAlive != null && block.GetTexture("_BaseMap") is Texture map && !keepAlive.Contains(map))
                    keepAlive.Add(map);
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

        internal void FinishPose(int kind)
        {
            boy.FinishPose();
            if(kind==2)sister.FinishPose();
        }

        internal void Reflect(Camera camera,float age,bool last)
        {
            sister.Root.gameObject.SetActive(false);
            father.Root.gameObject.SetActive(false);
            boy.Restore();
            float E(float a,float b)=>Ease(a,b,age);
            float lift=last ? 1-E(.57f,1.71f) : E(.13f,1.03f);
            float breath=Mathf.Sin(age*3.1f);
            Ground(boy,origin+new Vector3(-.69f,.56f,-.57f),68,0,false);
            boy.Bend(10-6*lift+1.3f*breath,3*lift,-2);
            var lens=origin+new Vector3(last?-.078f:.065f,1.104f,-.29f);
            boy.Look(lens+down*(.47f*(1-lift)),Mathf.Lerp(-6,2,lift));
            boy.Face(age,.58f,.065f+.045f*breath,last?.52f:.27f,.47f+.35f*(1-lift));
            boy.FinishPose();
            var focus=boy.Eye+down*.054f;
            camera.transform.SetPositionAndRotation(lens,Quaternion.LookRotation(focus-lens));
        }

        internal void Perform(int kind,float t,float speech,float reply)
        {
            bool first=kind==1;
            bool knocking=kind==3;
            sister.Root.gameObject.SetActive(kind==2);
            father.Root.gameObject.SetActive(first);
            boy.Restore();sister.Restore();father.Restore();
            float E(float a,float b)=>Ease(a,b,t);
            float rise=E(5.96f,7.53f);
            float waiting=first?E(AlbumStory.FootStops-AlbumStory.Memory,8.64f)
                -E(AlbumStory.FootLeaves-AlbumStory.Memory,11.38f):0;
            float hearsRetreat=first?E(AlbumStory.FootLeaves-AlbumStory.Memory,10.94f)
                -E(11.45f,12.41f):0;
            float tryDoor=E(7.85f,8.35f)-E(8.65f,9.12f);
            float hope=E(5.35f,6.11f)-E(10.35f,11.45f);
            float sit=first?1-rise:knocking?0:1;
            float listen=first?0:E(.16f,1.49f);
            float answer=first?0:E(6.78f,8.35f);
            float pull=first?E(6.42f,7.79f)-E(10.82f,12.24f):0;
            float heave=Mathf.Sin(Mathf.PI*rise);
            Vector3 hip=origin+new Vector3(-.656f-.045f*sit,.557f-.451f*sit+.018f*hope,-.396f+.097f*sit+.032f*pull+.048f*heave);
            Ground(boy,hip,21+sit*53-5*answer,sit,false);
            float slump=first?1-E(4.3f,5.59f)+E(11.13f,12.54f):0;
            boy.Bend(4+10*pull+9*sit-9*listen+18*heave
                +(.8f-.48f*waiting)*Mathf.Sin(t*2.7f)+6*hearsRetreat,
                -5*pull+4*waiting,2*hope+slump*4-3*waiting);
            Vector3 focus=origin+new Vector3(-.38f-.29f*waiting+.14f*hearsRetreat,
                .94f+.30f*hope-.51f*sit+.125f*listen-.19f*answer+.061f*slump-.27f*hearsRetreat,-.025f);
            boy.Look(focus,-5*hope+10*answer+4*waiting-7*hearsRetreat);
            // The siblings cannot see each other through the door. He follows
            // her voice down to the gap, then eases out of the second question.
            float relief=kind==2 ? E(4.23f,4.81f)-E(5.3f,5.86f) : 0;
            if(kind==2)
                boy.Look(origin+new Vector3(-.72f,.35f,0),6,.48f*relief,
                    E(4.15f,4.29f)-E(5.22f,5.47f));
            boy.Face(t,.3f,speech,
                first?5.39f:6.42f,knocking?.97f:first?.47f+.37f*slump:.79f-.48f*answer-.28f*relief,
                kind==2 ? E(7.79f,7.92f)-E(8.09f,8.48f) : 0);
            lever.localRotation=Quaternion.Euler(0,0,first?-21*tryDoor:0);
            bolt.localPosition=new Vector3(-.34f+(first?.026f*tryDoor:0),.99f,-.072f);
            if(knocking)
            {
                float firstHit=AlbumStory.FirstKnock-AlbumStory.KnockbackMemory;
                float secondHit=AlbumStory.SecondKnock-AlbumStory.KnockbackMemory;
                float lastHit=AlbumStory.LastKnock-AlbumStory.KnockbackMemory;
                float StrikeAt(float at,float draw)=>E(at-draw,at)-E(at+.042f,at+.23f);
                float rightHit=StrikeAt(firstHit,.25f)+StrikeAt(lastHit,.36f);
                float leftHit=StrikeAt(secondHit,.23f);
                float sag=E(lastHit+.06f,2.29f);
                boy.Bend(10+5*(rightHit+leftHit)+8*sag,5*(rightHit-leftHit),2-7*sag);
                boy.Look(origin+new Vector3(-.58f,.96f-.29f*sag,-.033f),-2-5*sag);

                void Strike(AlbumRig.Limb arm,int side,float contact,float fall)
                {
                    var point=origin+new Vector3(-.582f+side*.104f,
                        .89f+.056f*side-fall*sag,-.182f+(side<0?.081f:.065f)*contact+.024f*sag);
                    arm.Hand(point,up+right*(.19f*side)-up*(.18f*sag),forward,
                        Mathf.Lerp(.64f,.88f,contact)*(1-.72f*sag),1,false,.78f);
                }
                Strike(boy.Right,1,rightHit,.13f);
                Strike(boy.Left,-1,leftHit,.18f);
                return;
            }
            if(first)
            {
                var grip=origin+new Vector3(-.514f,.922f-.039f*tryDoor,-.135f);
                boy.Right.Hand(hip+new Vector3(.212f,.128f,-.044f),right+forward*.25f,down,.41f,sit,
                    elbowGuide:boy.Side*.70f+down*.9f-boy.Front*.38f);
                // Keep the elbow on the room side as the rising shoulder passes
                // the height of the latch. A body-relative pole turns with the hips.
                boy.Right.Hand(grip,right+forward*.30f,down+forward*.12f,.91f,pull,
                    elbowGuide:right*.72f+down*.87f+back*.56f);
                Vector3 boyBrace=Vector3.Lerp(hip+new Vector3(-.043f,.193f,.202f),origin+new Vector3(-.87f,.11f,-.284f),E(5.15f,6.35f));
                boy.Left.Hand(boyBrace,forward+right*.27f,down,.22f,sit);
                // Stop both boots at the door until the departure step. IK targets
                // stay still through the pause rather than following the root.
                float arrival=AlbumStory.FootStops-AlbumStory.Memory;
                float departure=AlbumStory.FootLeaves-AlbumStory.Memory;
                float left=E(arrival-1.42f,arrival-.47f)+E(departure-.42f,departure);
                float rightStep=E(arrival-.83f,arrival)+E(departure+.22f,departure+.84f);
                float x=-1.52f+.42f*(left+rightStep);
                father.Place(origin+new Vector3(x,.956f,.315f),90+70*(E(7.1f,8.18f)-E(10.25f,11.04f)));
                father.LeftLeg.Foot(origin+new Vector3(-1.63f+.91f*left,.094f+.08f*Mathf.Abs(Mathf.Sin(left*Mathf.PI)),.382f),father.Front);
                father.RightLeg.Foot(origin+new Vector3(-1.31f+.75f*rightStep,.094f+.08f*Mathf.Abs(Mathf.Sin(rightStep*Mathf.PI)),.204f),father.Front);
                return;
            }

            // The feet finish their steps separately. During the sit-down a hand
            // takes her weight and the torso rotates without twisting planted shoes.
            float settle=E(1.48f,2.88f);
            float lean=E(4.4f,6.12f);
            // Stance intervals overlap slightly. The pelvis follows the midpoint
            // of the steps, so a trailing foot never has to chase a moving hip.
            float leftStep=E(.29f,.68f)+E(1.09f,1.48f);
            float nearStep=E(-.11f,.28f)+E(.69f,1.08f);
            // Carry momentum across each heel strike. Only the last step
            // decelerates the entire body before she lowers herself.
            float gait=leftStep+nearStep;
            float travel=Mathf.Lerp(gait*.25f,Mathf.InverseLerp(-.11f,1.48f,t),.78f*(1-E(1.09f,1.48f)));
            float stride=Mathf.Sin(Mathf.PI*4*travel);
            Vector3 seatedForward=Quaternion.Euler(0,-112,0)*forward;
            Vector3 seatedSide=Vector3.Cross(up,seatedForward);
            Vector3 seatedBase=origin+new Vector3(-.568f,.066f,.335f);
            seatedBase.y=Mathf.Floor(origin.y)+.066f;
            Vector3 path=new(-1.205f,0,-.354f);
            var walk=seatedBase-path*(1-travel)+up*(.56f+.018f*stride*stride)-seatedSide*(.021f*stride);
            var s=Vector3.Lerp(walk,origin+new Vector3(-.568f,.087f,.335f),settle);
            Ground(sister,s,-97-15*travel,settle,true);
            for(int i=0;i<2;i++)
            {
                float phase=i==0?leftStep:nearStep;
                float arc=Mathf.Sin(phase*Mathf.PI);
                float side=i==0?-1:1;
                var p=seatedBase+path*(phase*.5f-1-side*.125f)+seatedSide*(.101f*side)+up*(.051f*arc*arc);
                Vector3 planted=seatedBase+seatedForward*(i==0?.44f:.5148f)+seatedSide*(i==0?-.119f:.113f);
                float tuck=i==0?E(1.51f,2.26f):E(1.9f,2.84f);
                // Slide the near heel until the far foot can take the load.
                float lift=i==0?tuck:E(2.26f,2.84f);
                Vector3 ankle=Vector3.Lerp(p,planted,tuck)+up*(.025f*Mathf.Sin(Mathf.PI*lift));
                var leg=i==0?sister.LeftLeg:sister.RightLeg;
                float alignment=i==0?-.07f:.12f;
                leg.Foot(ankle,sister.Front+sister.Side*alignment);
            }
            float listenDoor=E(3.24f,4.14f);
            float replyFocus=E(5.58f,6.62f);
            float swing=(nearStep-leftStep-.5f)*(1-settle);
            sister.Bend(5+22*Mathf.Sin(Mathf.PI*settle)+lean*9,-13*lean+9*swing,-6*settle-2*stride);
            sister.Left.Hand(sister.Left.A.position-sister.Side*.05f+down*.371f+sister.Front*(.071f+.17f*swing),
                down+sister.Front*.34f,sister.Side,.32f,1-settle);
            sister.Right.Hand(sister.Right.A.position+sister.Side*.05f+down*.371f+sister.Front*(.071f-.17f*swing),
                down+sister.Front*.34f,-sister.Side,.32f,1-settle);
            Vector3 attention=origin+new Vector3(-.9f,.693f-.128f*lean,0);
            sister.Look(attention+right*(.17f*(1-listenDoor))+up*(.074f*replyFocus),8*lean);
            float promise=E(5.96f,6.42f)-E(7.05f,7.89f);
            sister.Face(t,1.75f,reply,2.45f,.48f-.23f*lean+.49f*promise);
            Vector3 touch=origin+new Vector3(-.621f,.458f,0);
            // Fold the far forearm as she sits, then lift that hand to the door.
            Vector3 farRest=origin+new Vector3(-.801f,.214f,.164f);
            sister.Left.Hand(Vector3.Lerp(farRest,touch+new Vector3(.025f,-.067f,.069f),lean),
                Vector3.Slerp(-right,up-right*.22f,lean),back,.08f,settle,false,.88f*lean);
            // Plant the near hand outside the thigh. Lift clear of the bent knee
            // before bringing the hand back across it.
            float brace=E(1.42f,2.17f)-E(3.13f,3.97f);
            Vector3 kneeRest=s+new Vector3(-.225f,.221f,.042f);
            Vector3 floorBrace=origin+new Vector3(-.638f,.113f,.586f);
            Vector3 support=Vector3.Lerp(kneeRest,floorBrace,brace);
            support+=new Vector3(0,.098f,.065f)*Mathf.Sin(Mathf.PI*brace);
            Vector3 guide=Vector3.Lerp(sister.Side+down*.55f,sister.Side*.62f-sister.Front,brace);
            sister.Right.Hand(support,-right,down,
                Mathf.Lerp(.38f,.065f,brace),Mathf.Max(settle,brace),elbowGuide:guide);
            // The left shoulder is already at the door. The near forearm
            // stays on the raised knee instead of reaching through the ribs.
            var knee=hip+new Vector3(.227f,.157f,-.038f);
            boy.Right.Hand(knee,right+forward*.33f,down,.28f,elbowGuide:boy.Side+down*.6f);
            var rest=hip+new Vector3(.209f,.169f,.156f);
            var window=Vector3.Lerp(rest,touch+new Vector3(-.013f,-.06f,-.092f),answer);
            // Fingers hover briefly before meeting the door; the wrist finishes
            // the reach without sending the elbow through the ribs.
            window+=right*(.061f*Mathf.Sin(Mathf.PI*answer));
            float hesitation=E(7.23f,7.53f)-E(7.61f,8.35f);
            window+=back*(.034f*hesitation)+down*(.018f*hesitation);
            boy.Left.Hand(window,Vector3.Lerp(right,up+right*.19f,answer),Vector3.Lerp(down,forward,answer),
                .28f-.2f*answer,elbowGuide:down+boy.Front*.8f-boy.Side*.18f);
        }

        internal void Frame(int kind,float t,out Vector3 position,out Vector3 aim)
        {
            Vector3 a=boy.Eye-origin, b=sister.Eye-origin;
            Vector3 from,at;
            float lens;
            if(kind==3)
            {
                // Let the first two knocks read in profile; the last is a closer
                // reaction with the arm and Adam's face still on the same side of the door.
                if(t<1.38f) (from,at,lens)=(new(.27f,1.109f,-.934f),new(-.53f,.91f,-.21f),37);
                else (from,at,lens)=(new(-.07f,1.14f,-.65f),
                    Vector3.Lerp(a,new Vector3(-.57f,.89f,-.16f),.48f)+down*.052f,34);
            }
            else if(kind==1)
            {
                if(t<1.46f) (from,at,lens)=(new(-.69f,.382f,-1.31f),new(-1.084f,.144f,-.738f),36);
                else if(t<5.68f) (from,at,lens)=(new(.064f,.508f,-.12f),a+down*.047f,31);
                else if(t<7.68f) (from,at,lens)=(new(.208f,.784f,-1.17f),new(-.57f,.55f+.191f*Ease(6,7.4f,t),-.24f),54);
                else if(t<9.21f) (from,at,lens)=(new(-.08f,1.044f,-.51f),new(-.372f,.951f,-.088f),32);
                else if(t<11.38f) (from,at,lens)=(new(-.524f,.03f,-.235f),new(-.645f,.021f,.206f),25);
                else (from,at,lens)=(new(.13f,.997f,-.208f),a+down*.083f,37);
            }
            else
            {
                if(t<3.18f) (from,at,lens)=(new(-1.79f,.95f,1.71f),new(-.33f,.75f-.27f*Ease(1,3,t),.39f),49);
                else if(t<5.68f || t>=10.21f) (from,at,lens)=(new(-1.365f,.726f,.151f),b+down*.043f,32);
                else if(t<7.41f) (from,at,lens)=(new(.068f,.71f,-.161f),a+down*.056f,33);
                else if(t<8.93f) (from,at,lens)=(new(-1.305f,.47f,.52f),new(-.63f,.504f,.15f),37);
                else (from,at,lens)=(new(.19f,.56f,-.44f),new(-.626f,.489f,-.239f),39);
            }
            Lens=lens;position=origin+from;aim=origin+at;
        }
    }
}
