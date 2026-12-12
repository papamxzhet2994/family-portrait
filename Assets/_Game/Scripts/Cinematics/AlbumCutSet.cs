using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    /// <summary>A private film set: tactile tabletop props and two door-side childhood memories.
    /// No state is written to the gameplay bedroom, models, lights, or camera.</summary>
    public sealed class AlbumCutSet : MonoBehaviour
    {
        private readonly List<Object> owned = new();
        private Transform album, turning, reveal, memory, adam, sonya, adamStand, backpack;
        private Transform firstPhoto, secondPhoto;
        private Material leather, leatherEdge, pages, paper, ink, photoBorder, brass, paintedWood, doorWood,
            wallpaper, hallWall, plank, carpet, clothRed, clothWheat, denim, darkDenim, soles, skinA, skinS,
            hairA, hairS, eyeLight, iris, satchelCloth, lining, scarlet, ochre, dullBlue, pine, schoolWall, glass;
        private int currentMemory;
        private float rememberedTime;

        public Transform AlbumTransform => album;
        public Vector3 AlbumFocus => album ? album.TransformPoint(new Vector3(0,.026f,.018f)) : transform.position;

        public static AlbumCutSet Create(Transform owner, Transform adamVisualRoot = null, Transform sonyaVisualRoot = null)
        {
            var root = new GameObject("Album and childhood memory backlot");
            if (owner) root.transform.SetParent(owner, false);
            var set = root.AddComponent<AlbumCutSet>();
            set.BuildMaterials();
            set.BuildAlbum();
            set.BuildMemory();
            set.MakeAlbumPhotos(adamVisualRoot, sonyaVisualRoot);
            return set;
        }

        public void PlaceAlbum(Vector3 worldPosition, Quaternion worldRotation)
        {
            if (album) album.SetPositionAndRotation(worldPosition, worldRotation);
        }

        public void ShowAlbum(bool visible, float pageTurn)
        {
            if (!album) return;
            if (album.gameObject.activeSelf != visible) album.gameObject.SetActive(visible);
            pageTurn = Mathf.Clamp01(pageTurn);
            float turn = Ease(pageTurn);
            // The right leaf lifts around the binding, like a turned sheet rather than a floating dissolve.
            turning.localRotation = Quaternion.Euler(0,0,180*turn);
            turning.localPosition = new Vector3(0,.018f + .010f*Mathf.Sin(Mathf.PI*turn),0);
            turning.gameObject.SetActive(visible && pageTurn < .998f);
            reveal.gameObject.SetActive(visible);
            firstPhoto.gameObject.SetActive(pageTurn < .81f);
            secondPhoto.gameObject.SetActive(true);
        }

        public void AlbumCamera(float seconds, out Vector3 position, out Vector3 lookAt)
        {
            float t = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(seconds/7f));
            position=album.TransformPoint(Vector3.Lerp(new Vector3(.01f,.52f,-.21f),new Vector3(.11f,.405f,-.12f),t));
            lookAt=album.TransformPoint(Vector3.Lerp(new Vector3(.025f,.02f,.011f),new Vector3(.10f,.022f,.028f),t));
        }

        private Transform sonyaWalk, thresholdShadow;
        private Light hallSpot;
        private ArmPose reaching, adamPalm, sonyaPalm;
        private ArmPose[] stepArms;
        private StrideLeg[] walkingLegs, doorLegs;

        private sealed class StrideLeg
        {
            private readonly Transform thigh,shin,shoe;
            private readonly Vector3 hip,ankle,shoeOffset;
            private readonly Quaternion bootRotation;
            private readonly float upper,lower;
            public StrideLeg(Transform actor,bool right)
            {
                Transform Part(string n)
                {
                    var all=actor.Cast<Transform>().Where(x=>x.name==n);
                    return right?all.Last():all.First();
                }
                thigh=Part("Folded trouser thigh");shin=Part("Trouser shin");shoe=Part("Small rounded shoe toe");
                hip=thigh.localPosition;
                ankle=shin.localPosition+(shin.localRotation*Vector3.up)*.194f;
                shoeOffset=shoe.localPosition-ankle;
                bootRotation=shoe.localRotation;
                upper=Vector3.Distance(hip,shin.localPosition);
                lower=Vector3.Distance(shin.localPosition,ankle);
            }
            public void Pose(float forward,float lift,float roll,float bodyDrop=0)
            {
                Vector3 request=ankle+new Vector3(0,lift+bodyDrop,forward);
                Vector3 direction=(request-hip).normalized;
                float reach=Mathf.Clamp(Vector3.Distance(request,hip),.062f,upper+lower-.002f);
                request=hip+direction*reach;
                Vector3 fold=Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;
                float along=(upper*upper-lower*lower+reach*reach)/(2*reach);
                Vector3 joint=hip+direction*along+fold*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                thigh.localRotation=Quaternion.FromToRotation(Vector3.up,joint-hip);
                shin.localPosition=joint;
                shin.localRotation=Quaternion.FromToRotation(Vector3.up,request-joint);
                shoe.localPosition=request+shoeOffset;
                shoe.localRotation=bootRotation*Quaternion.Euler(roll,0,0);
            }
        }

        private void WalkFeet(float t)
        {
            float lockIn=Beat(t,0,.15f)*(1-Beat(t,1.30f,1.6f));
            for(int i=0;i<walkingLegs.Length;i++)
            {
                float phase=Mathf.Repeat(t*2.7f+i*.5f+.18f,1);
                float swing=Mathf.InverseLerp(.58f,1f,phase);
                float z=phase<.58f?Mathf.Lerp(.153f,-.161f,phase/.58f):Mathf.Lerp(-.161f,.153f,Ease(swing));
                float lift=Mathf.Sin(Mathf.PI*swing)*.098f;
                float roll=phase<.58f?0:Mathf.Sin(Mathf.PI*swing*2)*22f;
                walkingLegs[i].Pose(z*lockIn,lift*lockIn,roll*lockIn);
            }
        }

        private static void SculptLook(Transform actor,float pitch,float yaw,float tilt)
        {
            foreach(Transform bone in actor)
                if(bone.name.EndsWith("Blender sculpt",StringComparison.Ordinal))
                { bone.localRotation=Quaternion.Euler(pitch,yaw,tilt); return; }
        }

        private sealed class ArmPose
        {
            internal Transform upper, lower, hand;
            internal Vector3 shoulder, elbow, palm;
            internal float upperLength, lowerLength;
            internal void Set(Vector3 goal, Vector3 bend)
            {
                Vector3 axis = goal - shoulder;
                float length = Mathf.Clamp(axis.magnitude,.035f,upperLength+lowerLength-.002f);
                axis.Normalize();
                goal = shoulder + axis*length;
                bend = Vector3.ProjectOnPlane(bend, axis).normalized;
                float along=(upperLength*upperLength-lowerLength*lowerLength+length*length)/(2*length);
                Vector3 middle=shoulder+axis*along+bend*Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
                upper.localRotation=Quaternion.FromToRotation(Vector3.up,middle-shoulder);
                lower.localPosition=middle;
                lower.localRotation=Quaternion.FromToRotation(Vector3.up,goal-middle);
                hand.localPosition=goal;
                hand.localRotation=Quaternion.FromToRotation(Vector3.forward,goal-middle);
            }
        }

        private static ArmPose Arm(Transform kid, bool right)
        {
            Transform Get(string name)
            {
                var pieces=kid.Cast<Transform>().Where(x=>x.name==name);
                return right?pieces.Last():pieces.First();
            }
            var upper=Get("Knit shoulder to elbow");
            var lower=Get("Ribbed sleeve");
            var hand=Get("Small hand");
            return new ArmPose { upper=upper, lower=lower, hand=hand, shoulder=upper.localPosition,
                elbow=lower.localPosition, palm=hand.localPosition,
                upperLength=Vector3.Distance(upper.localPosition,lower.localPosition),
                lowerLength=Vector3.Distance(lower.localPosition,hand.localPosition) };
        }

        private static float Beat(float seconds,float begin,float end)
            => Ease(Mathf.InverseLerp(begin,end,seconds));

        private static void HandOn(Transform actor, ArmPose arm, Vector3 target, float weight, float side)
        {
            var goal=actor.InverseTransformPoint(actor.parent.TransformPoint(target));
            arm.Set(Vector3.Lerp(arm.palm,goal,weight),new Vector3(side,-.75f,-.15f));
        }

        public void ShowMemory(int kind, float seconds)
        {
            if (!memory) return;
            currentMemory = Mathf.Clamp(kind,0,2);
            rememberedTime = seconds = Mathf.Max(0,seconds);
            if (memory.gameObject.activeSelf != (currentMemory != 0)) memory.gameObject.SetActive(currentMemory != 0);
            if (currentMemory == 0) return;
            bool first=currentMemory==1, standing=first && seconds<10.77f;
            adam.gameObject.SetActive(!standing);
            adamStand.gameObject.SetActive(standing);
            sonyaWalk.gameObject.SetActive(!first && seconds<1.6f);
            sonya.gameObject.SetActive(!first && seconds>=1.6f);
            if (standing)
            {
                float lean=Beat(seconds,.4f,1.3f)-.66f*Beat(seconds,3.8f,5.45f);
                float settle=Beat(seconds,9.85f,10.77f);
                adamStand.localPosition=new Vector3(-.55f,-.30f*settle,-.345f+.05f*lean-.06f*settle);
                adamStand.localRotation=Quaternion.Euler(4f*lean+15f*settle,7f-16f*settle,-1.7f*lean);
                float touch=Beat(seconds,.55f,1.65f)-Beat(seconds,3.9f,5.18f);
                float tryHandle=Beat(seconds,2.1f,2.3f)-Beat(seconds,2.5f,3.05f);
                HandOn(adamStand,reaching,new Vector3(-.396f,.89f-.033f*tryHandle,-.105f),touch,1);
                float recoil=Beat(seconds,3.98f,4.35f)-Beat(seconds,4.55f,5.25f);
                SculptLook(adamStand,8f*touch-9f*recoil+6f*settle,14f*touch-22f*recoil,3f*touch);
                foreach(var leg in doorLegs) leg.Pose(.025f*lean,0,-13f*settle,.29f*settle);
            }
            else
            {
                float huddle=first?Beat(seconds,10.8f,11.8f):0f;
                adam.localPosition=new Vector3(-.75f+(.14f-.045f*huddle)*(first?1:0),0,-.415f+.065f*huddle);
                adam.localRotation=Quaternion.Euler(10f*huddle,14f-23f*huddle,.5f*Mathf.Sin(2*seconds));
                float stay=first?0f:Beat(seconds,4.85f,6.42f);
                HandOn(adam,adamPalm,new Vector3(-.60f,.50f,-.066f),stay,1);
                SculptLook(adam,12f*huddle+6f*stay,-12f*stay,5f*huddle);
            }
            if (!first)
            {
                if (seconds<1.6f)
                {
                    float approach=Beat(seconds,0,1.6f);
                    float step=Mathf.Sin(Mathf.PI*2f*seconds*1.35f)*(1-approach);
                    sonyaWalk.localPosition=new Vector3(.87f-1.49f*approach,.024f*Mathf.Abs(step),.76f-.345f*approach);
                    sonyaWalk.localRotation=Quaternion.Euler(5+11f*approach,-93+70f*approach,3.4f*step);
                    WalkFeet(seconds);
                    SculptLook(sonyaWalk,-5f+8f*approach,-18f*approach,-3f*step);
                    for (int i=0;i<stepArms.Length;i++)
                    {
                        var arm=stepArms[i];
                        arm.Set(arm.palm+Vector3.forward*.10f*step*(i==0?1:-1),new Vector3(i==0?-1:1,0,-1));
                    }
                }
                else
                {
                    float settle=Beat(seconds,1.6f,2.14f);
                    float stay=Beat(seconds,5.48f,6.6f);
                    sonya.localPosition=new Vector3(-.58f+.09f*(1-settle),.09f*(1-settle),.416f+.05f*(1-settle));
                    sonya.localRotation=Quaternion.Euler(6.5f*stay,177f+13f*(1-settle),.45f*Mathf.Sin(seconds*1.7f));
                    HandOn(sonya,sonyaPalm,new Vector3(-.60f,.50f,.065f),stay,-1);
                    SculptLook(sonya,10f*stay+4f*(1-settle),-12f*stay,3f*stay);
                }
            }

            // The adult remains unseen. Moving occlusion tied to the footstep cue passes left to right.
            float pass=Beat(seconds,7.18f,9.93f);
            float atDoor=(Beat(seconds,7.16f,8.05f)-Beat(seconds,9.65f,10.23f))*(first?1:0);
            thresholdShadow.localPosition=new Vector3(-1.11f+.93f*pass,.011f,-.108f);
            thresholdShadow.localScale=new Vector3(.011f+.38f*atDoor,.002f,.112f);
            hallSpot.intensity=6.7f-1.25f*atDoor;
        }

        public Vector3 MemoryActorFocus(int actor)
        {
            if (!memory) return transform.position;
            if (actor==1) return sonya.TransformPoint(new Vector3(0,.64f,.056f));
            var body=currentMemory==1&&rememberedTime<10.77f?adamStand:adam;
            return body.TransformPoint(new Vector3(0,body==adamStand?.94f:.61f,.055f));
        }

        public void MemoryCamera(int kind,float seconds,out Vector3 position,out Vector3 lookAt)
        {
            Vector3 from,to,aim;
            float drift;
            if (kind==2)
            {
                if (seconds<1.6f)
                { from=new Vector3(.51f,.57f,1.51f); to=new Vector3(.30f,.55f,1.34f); aim=new Vector3(-.38f,.51f,.42f); drift=Beat(seconds,0,1.6f); }
                else if (seconds<3.12f)
                { from=new Vector3(-1.37f,.61f,-.86f); to=new Vector3(-1.27f,.61f,-.81f); aim=new Vector3(-.75f,.56f,-.31f); drift=Beat(seconds,1.6f,3.12f); }
                else if (seconds<5.96f)
                { from=new Vector3(-1.28f,.61f,.23f); to=new Vector3(-1.16f,.60f,.21f); aim=new Vector3(-.58f,.59f,.39f); drift=Beat(seconds,3.12f,5.96f); }
                else if (seconds<8.18f)
                { from=new Vector3(-1.14f,.54f,.39f); to=new Vector3(-1.08f,.52f,.37f); aim=new Vector3(-.61f,.52f,.075f); drift=Beat(seconds,5.96f,8.18f); }
                else
                { from=new Vector3(-.08f,.63f,-.99f); to=new Vector3(-.16f,.61f,-.86f); aim=new Vector3(-.69f,.52f,-.20f); drift=Beat(seconds,8.18f,12f); }
            }
            else if (seconds<1.10f)
            { from=new Vector3(.18f,.90f,-1.42f); to=new Vector3(.09f,.89f,-1.34f); aim=new Vector3(-.60f,.72f,-.20f); drift=Beat(seconds,0,1.1f); }
            else if (seconds<3.79f)
            { from=new Vector3(-.10f,.94f,-.56f); to=new Vector3(-.15f,.93f,-.53f); aim=new Vector3(-.41f,.865f,-.092f); drift=Beat(seconds,1.1f,3.79f); }
            else if (seconds<7.22f)
            { from=new Vector3(-1.23f,.94f,-.147f); to=new Vector3(-1.14f,.91f,-.169f); aim=new Vector3(-.54f,.91f,-.28f); drift=Beat(seconds,3.79f,7.22f); }
            else if (seconds<10.5f)
            { from=new Vector3(-.79f,.13f,-.73f); to=new Vector3(-.73f,.095f,-.63f); aim=new Vector3(-.63f,.057f,-.061f); drift=Beat(seconds,7.22f,10.5f); }
            else
            { from=new Vector3(.17f,.57f,-1.29f); to=new Vector3(.12f,.54f,-1.22f); aim=new Vector3(-.57f,.53f,-.25f); drift=Beat(seconds,10.5f,12.6f); }
            position=memory.TransformPoint(Vector3.Lerp(from,to,drift));
            lookAt=memory.TransformPoint(aim);
        }

        private void BuildMaterials()
        {
            leather=Make("Brown album leather",new Color(.31f,.151f,.084f),.27f,Pattern(11,4.7f,2));
            leatherEdge=Make("Worn binding seam",new Color(.46f,.261f,.122f),.18f,Pattern(12,5,2));
            pages=Make("Uneven paper edge",new Color(.63f,.515f,.360f),.08f,Pattern(23,9,3));
            paper=Make("Cotton album paper",new Color(.81f,.704f,.53f),.1f,Pattern(17,4.1f,1));
            ink=Make("Faded carbon ink",new Color(.26f,.19f,.126f),.1f);
            photoBorder=Make("Photograph satin border",new Color(.91f,.815f,.65f),.13f,Pattern(53,5,1));
            brass=Make("Tarnished brass",new Color(.52f,.39f,.20f),.56f,Pattern(90,8,2));
            paintedWood=Make("Memory skirting paint",new Color(.29f,.22f,.19f),.24f,Pattern(83,5,0));
            doorWood=Make("Amber veneer",new Color(.34f,.204f,.122f),.28f,Pattern(63,12,0));
            wallpaper=Make("Bedroom paper, faded gray flowers",new Color(.34f,.37f,.33f),.1f,Pattern(79,6,4));
            hallWall=Make("Hallway clay-green",new Color(.38f,.43f,.36f),.16f,Pattern(50,5,4));
            plank=Make("Scuffed linoleum planks",new Color(.39f,.29f,.215f),.22f,Pattern(102,7,0));
            carpet=Make("Childhood woven rug",new Color(.33f,.21f,.206f),.11f,Pattern(104,7,5));
            clothRed=Make("Adam's washed burgundy sweater",new Color(.28f,.105f,.088f),.12f,Pattern(25,8,2));
            clothWheat=Make("Sonya's sand-green wool",new Color(.43f,.45f,.34f),.10f,Pattern(21,8,2));
            denim=Make("Adam's slate-blue trousers",new Color(.24f,.28f,.33f),.13f,Pattern(54,5,2));
            darkDenim=Make("Sonya's soot-brown trousers",new Color(.28f,.244f,.216f),.13f,Pattern(74,5,2));
            soles=Make("Scuffed shoe rubber",new Color(.18f,.15f,.12f),.14f);
            skinA=Make("Adam, childhood complexion",new Color(.65f,.43f,.31f),.18f,Pattern(56,3,1));
            skinS=Make("Sonya, childhood complexion",new Color(.71f,.49f,.37f),.18f,Pattern(47,3,1));
            hairA=Make("Adam's chestnut matted hair",new Color(.12f,.086f,.061f),.23f,Pattern(19,5,0));
            hairS=Make("Sonya's chestnut cropped hair",new Color(.16f,.097f,.056f),.24f,Pattern(31,6,0));
            eyeLight=Make("Cream eye white",new Color(.69f,.59f,.48f),.28f);
            iris=Make("Iris gray-brown",new Color(.20f,.19f,.16f),.22f);
            satchelCloth=Make("School satchel canvas",new Color(.30f,.132f,.105f),.12f,Pattern(73,5,2));
            lining=Make("Satchel edging",new Color(.177f,.181f,.171f),.13f,Pattern(72,7,5));
            scarlet=Make("Cinnabar toy varnish",new Color(.57f,.19f,.13f),.23f,Pattern(81,8,0));
            ochre=Make("Ochre toy varnish",new Color(.62f,.42f,.17f),.24f,Pattern(21,8,0));
            dullBlue=Make("Worn school blue",new Color(.222f,.345f,.38f),.21f,Pattern(13,9,1));
            pine=Make("Amber pine",new Color(.48f,.284f,.148f),.28f,Pattern(13,8,0));
            schoolWall=Make("School, pebbled green plaster",new Color(.52f,.555f,.461f),.06f,Pattern(81,6,4));
            glass=Make("Foggy window glass",new Color(.34f,.44f,.47f),.49f,Pattern(87,3,1));
        }

        private void BuildAlbum()
        {
            album = Group(transform,"Old brown family album");
            album.gameObject.SetActive(false);
            RoundBox(album,"Rear binding",new Vector3(0,.003f,0),new Vector3(.575f,.014f,.377f),.017f,leather);
            RoundBox(album,"Rounded spine",new Vector3(0,.012f,0),new Vector3(.055f,.025f,.378f),.014f,leatherEdge);
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<5;i++)
                {
                    float lift=i*.0018f;
                    var edge=RoundBox(album,"Showing leaf "+i,new Vector3(side*(.142f-i*.0014f),.012f+lift,i*.0005f),
                        new Vector3(.263f-i*.0013f,.0028f,.344f-i*.0011f),.009f,(i%2==0)?pages:paper);
                    edge.localRotation=Quaternion.Euler(0,side*(i-.7f)*.24f,0);
                }
                for (int i=0;i<26;i++)
                {
                    float z=-.158f+i*.0123f;
                    Box(album,"Spine stitch",new Vector3(side*.0224f,.025f,z),new Vector3(.0051f,.0009f,.0047f),brass);
                }
            }
            var left=Group(album,"Left page");
            Page(left,-1,paper);
            Mark(left,"Year mark",new Vector3(-.240f,.026f,-.139f),.096f,ink);
            Mark(left,"Second ink mark",new Vector3(-.236f,.026f,-.152f),.061f,ink);
            for (int i=0;i<3;i++)
                Box(left,"Archival tissue",new Vector3(-.237f+i*.019f,.027f,.127f),new Vector3(.014f,.001f,.014f),photoBorder);
            reveal=Group(album,"School album page");
            Page(reveal,1,paper);
            secondPhoto=PhotoMount(reveal,new Vector3(.147f,.034f,.009f),.215f,.153f,4f,"School portrait");
            Mark(reveal,"Two pencil lines",new Vector3(.056f,.032f,-.115f),.144f,ink);
            turning=Group(album,"One leaf, correct paper hinge");
            Page(turning,1,paper);
            firstPhoto=PhotoMount(turning,new Vector3(.147f,.033f,.025f),.217f,.153f,-5f,"Siblings assembling the toy");
            Mark(turning,"A name written below the print",new Vector3(.069f,.031f,-.105f),.124f,ink);
            var thumbnail=PhotoMount(left,new Vector3(-.151f,.032f,.037f),.187f,.117f,6f,"Old print left");
            thumbnail.localScale=Vector3.one;
        }

        private void Page(Transform root,int side,Material mat)
        {
            const int strips=15;
            var vertices=new Vector3[(strips+1)*2];
            var uv=new Vector2[vertices.Length];
            var tris=new int[strips*6];
            for (int i=0;i<=strips;i++)
            {
                float t=i/(float)strips;
                float x=(.015f+.258f*t)*side;
                float y=.020f+.014f*Mathf.Exp(-t*9)+.0055f*t*t*t;
                vertices[i*2]=new Vector3(x,y,-.172f);
                vertices[i*2+1]=new Vector3(x,y,.172f);
                uv[i*2]=new Vector2(t,0);
                uv[i*2+1]=new Vector2(t,1);
                if (i==strips) continue;
                int a=i*2,b=a+1,c=a+2,d=a+3,k=i*6;
                if(side>0) { tris[k]=a;tris[k+1]=b;tris[k+2]=c;tris[k+3]=b;tris[k+4]=d;tris[k+5]=c; }
                else { tris[k]=a;tris[k+1]=c;tris[k+2]=b;tris[k+3]=b;tris[k+4]=c;tris[k+5]=d; }
            }
            Surface(root,"Curved cotton leaf",vertices,uv,tris,mat,true);
        }

        private Transform PhotoMount(Transform parent,Vector3 position,float width,float height,float yaw,string name)
        {
            var mount=Group(parent,name);
            mount.localPosition=position;
            mount.localRotation=Quaternion.Euler(0,yaw,0);
            RoundBox(mount,"Ivory print stock",Vector3.zero,new Vector3(width+.016f,.002f,height+.020f),.004f,photoBorder);
            var photo=Plane(mount,"Printed emulsion",new Vector3(0,.0018f,.0018f),width,height,photoBorder);
            for (int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2)
            {
                const float f=.015f;
                Vector3 p=new(x*(width*.5f+.007f),.003f,z*(height*.5f+.008f));
                Surface(mount,"Folded paper photo corner",new []{p,p+new Vector3(-x*f,0,0),p+new Vector3(0,0,-z*f)},
                    new []{Vector2.zero,Vector2.right,Vector2.up},new[]{0,1,2},pages,true);
            }
            return photo;
        }

        private void Mark(Transform parent,string name,Vector3 from,float length,Material mat)
        {
            var random=new System.Random(Mathf.RoundToInt(length*100000));
            for(int i=0;i<14;i++)
            {
                float x=i*length/14f;
                float z=(float)(random.NextDouble()-.5)*.0034f;
                var stroke=Box(parent,name,from+new Vector3(x,0,z),new Vector3(length*.045f,.0005f,.0011f+Mathf.Abs(z)*.4f),mat);
                stroke.localRotation=Quaternion.Euler(0,(float)(random.NextDouble()-.5)*36,0);
            }
        }


        private void BuildMemory()
        {
            memory=Group(transform,"Memory 1 and 2, both sides of the locked door");
            memory.SetPositionAndRotation(new Vector3(118,1,-96),Quaternion.identity);
            Roles(memory);
            // The camera is on the free edge of the set. Nothing from the live apartment is in its frustum.
            PanelWall(memory,new Vector3(-2.16f,1.10f,0),new Vector3(.10f,2.2f,4.2f),wallpaper);
            PanelWall(memory,new Vector3(-.2f,1.1f,-2.14f),new Vector3(4.1f,2.2f,.09f),wallpaper);
            PanelWall(memory,new Vector3(-.2f,1.1f,1.94f),new Vector3(4.1f,2.2f,.09f),hallWall);
            for (int i=0;i<18;i++)
            {
                float x=-2.2f+i*.259f;
                var floor=Box(memory,"Linoleum plank",new Vector3(x,-.036f,-.08f),new Vector3(.257f,.071f,4.16f),plank);
                floor.localRotation=Quaternion.Euler(0,(i%3-1)*.025f,0);
            }
            Box(memory,"Hall-to-bedroom partition",new Vector3(-1.59f,1.01f,0),new Vector3(1.13f,2.03f,.12f),hallWall);
            Box(memory,"Door right partition growing dark",new Vector3(.08f,1.01f,0),new Vector3(.76f,2.03f,.12f),hallWall);
            Box(memory,"Door header wall",new Vector3(-.65f,1.99f,0),new Vector3(.81f,.25f,.12f),hallWall);
            Door(memory,new Vector3(-.65f,.91f,0));
            // The late-evening hallway catches light beneath the fixed leaf.
            Box(memory,"Line of hallway amber under the door",new Vector3(-.65f,.006f,-.070f),
                new Vector3(.68f,.004f,.055f),Flat("Old fluorescent sliver",new Color(.82f,.47f,.20f)));
            thresholdShadow=Box(memory,"Shadow that stops at the threshold",new Vector3(-.62f,.010f,-.145f),new Vector3(.49f,.002f,.105f),carpet);
            Rug(memory,new Vector3(-.70f,.01f,-.88f),1.75f,1.19f);
            backpack=Satchel(memory,new Vector3(-.15f,.015f,-.78f),-22f,true);
            Frame(memory,new Vector3(-.86f,1.37f,-.073f),.15f,.182f,dullBlue,9);
            Frame(memory,new Vector3(-1.45f,1.49f,-.073f),.19f,.17f,ochre,-4);
            Frame(memory,new Vector3(-1.19f,1.17f,-.073f),.16f,.12f,paper,4);
            Box(memory,"Hall skirting top",new Vector3(.16f,.035f,.09f),new Vector3(1.1f,.07f,.041f),paintedWood);
            Box(memory,"Bedroom skirting top",new Vector3(-1.59f,.034f,-.093f),new Vector3(1.12f,.068f,.048f),paintedWood);
            var shelving=Group(memory,"Short childhood shelving");
            shelving.localPosition=new Vector3(-1.96f,.0f,-1.30f);
            for(int i=0;i<2;i++)
            {
                Box(shelving,"Pine shelf",new Vector3(0,.27f+i*.263f,0),new Vector3(.34f,.020f,.68f),pine);
                for(int j=0;j<4;j++)
                    Box(shelving,"Crayon boxes",new Vector3((j%2-.5f)*.075f,.30f+i*.263f,-.205f+j*.106f),
                        new Vector3(.127f,.063f,.091f),new[]{paper,dullBlue,ochre,scarlet}[j]);
            }
            for(int j=-1;j<=1;j+=2)
                Box(shelving,"Pine upright",new Vector3(0,.31f,j*.335f),new Vector3(.34f,.62f,.022f),pine);
            Spot(memory,"Window light in child's room",new Vector3(.40f,1.91f,-1.31f),new Vector3(-.68f,.32f,-.34f),new Color(.55f,.65f,.87f),6.2f,3.8f,83);
            Spot(memory,"Hall light",new Vector3(.04f,1.91f,.92f),new Vector3(-.72f,.28f,.36f),new Color(1f,.70f,.41f),6.7f,3.6f,88); hallSpot=memory.Find("Hall light").GetComponent<Light>();
            Spot(memory,"Dull return light in memory",new Vector3(-1.59f,1.19f,-.91f),new Vector3(-.67f,.46f,-.27f),new Color(.64f,.72f,.85f),2.6f,2.7f,72);
            Spot(memory,"Cool bounced light along Adam's cheek",new Vector3(-1.08f,1.08f,-.20f),new Vector3(-.52f,.89f,-.34f),new Color(.65f,.73f,.84f),.93f,1.0f,75);
            Spot(memory,"Warm paint bounce along Sonya's cheek",new Vector3(-1.1f,.88f,.245f),new Vector3(-.58f,.55f,.39f),new Color(1f,.78f,.57f),1.0f,1.0f,71);
            memory.gameObject.SetActive(false);
        }

        private void Roles(Transform root)
        {
            adam=Child(root,"Adam at the locked door",new Vector3(-.72f,0,-.31f),40f,false,true,false);
            adamStand=Child(root,"Adam at the threshold, standing",new Vector3(-.72f,0,-.31f),55f,false,false,false);
            adamStand.gameObject.SetActive(false);
            sonya=Child(root,"Sonya on the other side",new Vector3(-.57f,0,.42f),145f,true,true,false);
            sonya.gameObject.SetActive(false);
            sonyaWalk=Child(root,"Sonya approaches the door",new Vector3(.87f,0,.76f),-93f,true,false,false);
            sonyaWalk.gameObject.SetActive(false);
            reaching=Arm(adamStand,true);
            adamPalm=Arm(adam,true);
            sonyaPalm=Arm(sonya,false);
            stepArms=new[]{Arm(sonyaWalk,false),Arm(sonyaWalk,true)};
            walkingLegs=new[]{new StrideLeg(sonyaWalk,false),new StrideLeg(sonyaWalk,true)};
            doorLegs=new[]{new StrideLeg(adamStand,false),new StrideLeg(adamStand,true)};
        }

        private void Door(Transform root,Vector3 position)
        {
            var frame=Group(root,"Closed bedroom door and jamb");
            frame.localPosition=position;
            for(int side=-1;side<=1;side+=2)
            {
                RoundBox(frame,"Routed jamb",new Vector3(side*.384f,.008f,0),new Vector3(.071f,1.871f,.183f),.010f,paintedWood);
                for (int step=0;step<2;step++)
                    Box(frame,"Warm bevel strip",new Vector3(side*(.343f+step*.013f),.014f,-.083f),new Vector3(.008f,1.81f,.009f),doorWood);
            }
            RoundBox(frame,"Routed lintel",new Vector3(0,.934f,0),new Vector3(.83f,.073f,.181f),.009f,paintedWood);
            RoundBox(frame,"Closed solid leaf",new Vector3(0,.006f,0),new Vector3(.699f,1.794f,.064f),.013f,doorWood);
            foreach (float z in new[]{-.034f,.034f})
            {
                for (int i=0;i<2;i++)
                {
                    float y=i==0?-.44f:.36f, height=i==0?.48f:.62f;
                    RoundBox(frame,"Raised hardwood panel",new Vector3(0,y,z),new Vector3(.506f,height,.020f),.021f,doorWood);
                    float zz=z+Mathf.Sign(z)*.013f;
                    foreach (float side in new[]{-1f,1f})
                    {
                        Box(frame,"Long bevel highlight",new Vector3(side*.240f,y,zz),new Vector3(.0078f,height-.026f,.003f),paintedWood);
                        Box(frame,"Short bevel highlight",new Vector3(0,y+side*(height*.5f-.012f),zz),new Vector3(.468f,.0072f,.003f),paintedWood);
                    }
                }
                RoundBox(frame,"Tarnished escutcheon",new Vector3(.255f,-.023f,z*1.41f),new Vector3(.052f,.172f,.012f),.011f,brass);
                Ball(frame,"Porcelain door handle",new Vector3(.251f,.003f,z*2.35f),new Vector3(.041f,.029f,.054f),brass);
                Ball(frame,"Recessed keyhole",new Vector3(.255f,-.078f,z*1.63f),new Vector3(.010f,.023f,.002f),soles);
            }
        }

        private GameObject youngAdamSculpt, youngSonyaSculpt;
        private Material amberHairRim, chestnutHairRim, lipMaterial;
        private bool AttachChildHead(Transform kid, bool girl, float height, float forward)
        {
            var template=girl
                ? (youngSonyaSculpt ? youngSonyaSculpt : youngSonyaSculpt=Resources.Load<GameObject>("FamilyAlbumCut/ChildActors/YoungSonya"))
                : (youngAdamSculpt ? youngAdamSculpt : youngAdamSculpt=Resources.Load<GameObject>("FamilyAlbumCut/ChildActors/YoungAdam"));
            if (!template || !template.GetComponentInChildren<MeshFilter>(true)) return false;
            lipMaterial ??= Make("Childhood muted rose",new Color(.43f,.245f,.20f),.15f);
            amberHairRim ??= Make("Trace of amber in Sonya's hair",new Color(.188f,.111f,.072f),.21f);
            chestnutHairRim ??= Make("Trace of chestnut in Adam's hair",new Color(.149f,.102f,.073f),.22f);
            var head=Instantiate(template,kid,false);
            head.name=girl?"Sonya childhood head, Blender sculpt":"Adam childhood head, Blender sculpt";
            head.transform.localPosition=new Vector3(0,height-0.002f,forward);
            head.transform.localScale=Vector3.one*(girl?1.044f:1f);
            foreach (var renderer in head.GetComponentsInChildren<MeshRenderer>(true))
            {
                string part=renderer.name;
                Material surface=part.StartsWith("HairTint",StringComparison.Ordinal) ? (girl?amberHairRim:chestnutHairRim)
                    : part.StartsWith("Hair",StringComparison.Ordinal) ? (girl?hairS:hairA)
                    : part.StartsWith("Warm",StringComparison.Ordinal) ? lipMaterial
                    : part.StartsWith("Sclera",StringComparison.Ordinal) ? eyeLight
                    : part.StartsWith("Iris",StringComparison.Ordinal) ? iris
                    : part.StartsWith("Pupil",StringComparison.Ordinal) ? (girl?hairS:hairA)
                    : (girl?skinS:skinA);
                renderer.sharedMaterial=surface;
            }
            return true;
        }

        private void SculptChildHand(Transform kid, Vector3 center, int side, Material skin)
        {
            var hand=Group(kid,"Small hand");
            hand.localPosition=center;
            Ball(hand,"Tapered palm",new Vector3(0,0,-.011f),new Vector3(.055f,.029f,.055f),skin);
            for (int finger=0;finger<4;finger++)
            {
                float x=(finger-1.5f)*.0125f;
                float z=.046f-.005f*Mathf.Abs(finger-1.4f);
                Limb(hand,"Hand-knit finger articulation "+finger,new Vector3(x,0,.007f),
                    new Vector3(x*1.04f,-.008f,z),.008f,.0057f,skin);
            }
            Limb(hand,"Thumb pad",new Vector3(-side*.017f,-.001f,-.014f),
                new Vector3(-side*.035f,-.007f,.018f),.0105f,.007f,skin);
        }

        private Transform Child(Transform root,string name,Vector3 pos,float yaw,bool girl,bool sitting,bool assembling)
        {
            var kid=Group(root,name);
            kid.localPosition=pos;
            kid.localRotation=Quaternion.Euler(0,yaw,0);
            Material top=girl?clothWheat:clothRed, pants=girl?darkDenim:denim, skin=girl?skinS:skinA, hair=girl?hairS:hairA;
            float tall=girl?1.085f:1f;
            float hip=sitting?.155f:.47f;
            float shoulder=hip+.33f*tall;
            float eye=shoulder+.159f*tall;
            float faceZ=(sitting?.048f:.010f);
            var torso=Loft(kid,"Knit body, child proportions",new Vector3(0,hip-.01f,0),
                new[]{new Vector3(.105f,0,.085f),new Vector3(.126f,.11f,.098f),new Vector3(.153f,.24f,.086f),new Vector3(.106f,shoulder-hip,.061f)},top,12);
            torso.localRotation=Quaternion.Euler(sitting?8:0,0,0);
            for (int i=0;i<6;i++)
            {
                float x=-.082f+i*.031f;
                Box(kid,"Wool hem stitch",new Vector3(x,hip+.039f,.086f),new Vector3(.010f,.006f,.004f),girl?pages:doorWood);
            }
            Limb(kid,"Collar",new Vector3(0,shoulder-.019f,faceZ*.65f),new Vector3(0,shoulder+.056f,faceZ),.055f,.054f,skin);
            bool sculpted=AttachChildHead(kid,girl,eye,faceZ);
            if (!sculpted)
            {
            Ball(kid,"Child head",new Vector3(0,eye-.026f,faceZ),new Vector3(.233f*tall,.282f*tall,.202f),skin);
            Ball(kid,"Upper hair silhouette",new Vector3(0,eye+.051f,faceZ-.025f),new Vector3(.244f*tall,.188f,.191f),hair);
            Ball(kid,"Back of cropped hair",new Vector3(0,eye-.023f,faceZ-.069f),new Vector3(.225f*tall,.191f,.098f),hair);
            }
            for (int side=-1;side<=1;side+=2)
            {
                if (!sculpted)
                {
                Ball(kid,"Ear",new Vector3(side*.116f*tall,eye-.03f,faceZ-.003f),new Vector3(.033f,.052f,.031f),skin);
                Ball(kid,"Brows",new Vector3(side*.043f,eye+.014f,faceZ+.092f),new Vector3(.051f,.008f,.010f),hair);
                Ball(kid,"Eye",new Vector3(side*.043f,eye+.001f,faceZ+.098f),new Vector3(.040f,.016f,.011f),eyeLight);
                Ball(kid,"Iris",new Vector3(side*.038f,eye+.002f,faceZ+.104f),new Vector3(.016f,.015f,.004f),iris);
                }
                Ball(kid,"Small rounded shoe toe",new Vector3(side*.074f,.045f,sitting?.29f:.081f),new Vector3(.090f,.072f,.159f),soles);
                Vector3 hips=new(side*.063f,hip,0);
                Vector3 knee=sitting?new Vector3(side*.08f,.242f,.186f):new Vector3(side*.078f,.252f,.018f);
                Vector3 ankle=sitting?new Vector3(side*.075f,.065f,.29f):new Vector3(side*.075f,.065f,.032f);
                Limb(kid,"Folded trouser thigh",hips,knee,.057f,.044f,pants);
                Limb(kid,"Trouser shin",knee,ankle,.044f,.034f,pants);
                Vector3 upper=new(side*.124f,shoulder-.059f,.006f);
                Vector3 elbow=new(side*(sitting?.122f:.16f),shoulder-.184f,sitting?.082f:.004f);
                Vector3 hand=sitting
                    ? new Vector3(side*(assembling?.067f:.102f),assembling?.120f:.196f,assembling?.349f:.246f)
                    : new Vector3(side*.161f,shoulder-.315f,.017f);
                Limb(kid,"Knit shoulder to elbow",upper,elbow,.045f,.030f,top);
                Vector3 cuff=Vector3.Lerp(elbow,hand,.84f);
                Limb(kid,"Ribbed sleeve",elbow,cuff,.030f,.027f,top);
                SculptChildHand(kid,hand,side,skin);
            }
            if (!sculpted)
            {
            Ball(kid,"Nose",new Vector3(0,eye-.025f,faceZ+.107f),new Vector3(.039f,.044f,.032f),skin);
            Ball(kid,"Lips",new Vector3(0,eye-.063f,faceZ+.089f),new Vector3(.052f,.009f,.014f),girl?skinA:doorWood);
            for(int i=0;i<7;i++)
            {
                float x=(i-3)*.030f;
                var fringe=Ball(kid,"Individual cut in fringe",
                    new Vector3(x,eye+.041f+Mathf.Sin((i+.1f)*.65f)*.024f,faceZ+.069f),
                    new Vector3(.067f,.10f+(i%3)*.014f,.056f),hair);
                fringe.localRotation=Quaternion.Euler((i%3)*8,0,(i-3)*(girl?12:-9));
            }
            if(girl)
            {
                Ball(kid,"Short side lock",new Vector3(-.107f,eye-.035f,faceZ-.019f),new Vector3(.052f,.155f,.106f),hair);
                Ball(kid,"Other short side lock",new Vector3(.108f,eye-.039f,faceZ-.023f),new Vector3(.052f,.155f,.106f),hair);
            }
            }
            return kid;
        }

        private Transform Satchel(Transform parent,Vector3 position,float angle,bool torn)
        {
            var bag=Group(parent,torn?"School bag with torn strap":"School satchel");
            bag.localPosition=position;
            bag.localRotation=Quaternion.Euler(torn?21f:0f,angle,torn?12f:0f);
            RoundBox(bag,"Padded main compartment",new Vector3(0,.141f,0),new Vector3(.259f,.274f,.139f),.030f,satchelCloth);
            RoundBox(bag,"Canvas gusset",new Vector3(0,.126f,.074f),new Vector3(.219f,.215f,.048f),.026f,lining);
            RoundBox(bag,"Flap",new Vector3(0,.162f,.102f),new Vector3(.228f,.141f,.032f),.021f,satchelCloth);
            RoundBox(bag,"Stitched patch",new Vector3(-.040f,.174f,.121f),new Vector3(.077f,.052f,.007f),.008f,photoBorder);
            Box(bag,"Faded blue stripe",new Vector3(-.041f,.174f,.126f),new Vector3(.054f,.011f,.006f),dullBlue);
            Box(bag,"Flap clasp",new Vector3(.058f,.102f,.125f),new Vector3(.035f,.028f,.012f),brass);
            Box(bag,"Handle webbing",new Vector3(0,.291f,-.012f),new Vector3(.094f,.013f,.022f),lining);
            for(int side=-1;side<=1;side+=2)
            {
                Box(bag,"Handle link",new Vector3(side*.048f,.279f,-.012f),new Vector3(.017f,.034f,.024f),lining);
                if(!torn||side<0)
                    Limb(bag,"Continuous shoulder strap",new Vector3(side*.07f,.245f,-.069f),
                        new Vector3(side*.09f,.033f,-.09f),.017f,.017f,lining);
                else
                {
                    Limb(bag,"Torn webbing stub",new Vector3(.07f,.245f,-.069f),new Vector3(.121f,.146f,-.11f),.015f,.009f,lining);
                    Limb(bag,"Loose strap in front",new Vector3(.090f,.032f,-.080f),new Vector3(.224f,.012f,-.026f),.016f,.013f,lining);
                    for(int i=0;i<5;i++)
                        Limb(bag,"Unraveling fiber",new Vector3(.213f,.011f,-.034f+i*.004f),
                            new Vector3(.242f,.01f,-.035f+i*.0043f),.0014f,.00065f,pages);
                }
            }
            return bag;
        }

        private void Rug(Transform parent,Vector3 pos,float w,float h)
        {
            Box(parent,"Woven rug",pos,new Vector3(w,.010f,h),carpet);
            for (int s=-1;s<=1;s+=2)
            {
                Box(parent,"Rug border warp",pos+new Vector3(s*(w*.5f-.052f),.006f,0),new Vector3(.039f,.0008f,h-.047f),paper);
                Box(parent,"Rug border weft",pos+new Vector3(0,.006f,s*(h*.5f-.048f)),new Vector3(w-.062f,.0008f,.035f),paper);
                for (int i=0;i<24;i++)
                    Box(parent,"Tied fringe",pos+new Vector3(w*(i/24f-.48f),-.0007f,s*(h*.5f+.009f)),new Vector3(.006f,.007f,.029f),pages);
            }
        }

        private void Frame(Transform parent,Vector3 pos,float w,float h,Material tint,float angle)
        {
            var t=Group(parent,"Very old family picture");
            t.localPosition=pos;
            t.localRotation=Quaternion.Euler(0,0,angle);
            RoundBox(t,"Stained family frame",Vector3.zero,new Vector3(w,h,.018f),.006f,pine);
            Box(t,"Matte picture paper",new Vector3(0,0,-.011f),new Vector3(w*.82f,h*.80f,.004f),paper);
            Box(t,"Sun-faded image",new Vector3(0,0,-.014f),new Vector3(w*.72f,h*.71f,.001f),tint);
            for(int i=0;i<3;i++)
            {
                Box(t,"Figure on photo",new Vector3((i-1)*w*.16f,-.008f,-.016f),new Vector3(w*.112f,h*.29f,.001f),wallpaper);
                Ball(t,"Old photo face",new Vector3((i-1)*w*.16f,h*.10f,-.017f),new Vector3(w*.10f,h*.12f,.001f),skinS);
            }
        }


        private void MakeAlbumPhotos(Transform adamModel,Transform sonyaModel)
        {
            // The recognizable hair color comes from the actual film cast when available. The
            // bodies below are made with child proportions, not downscaled adult silhouettes.
            CopyHairTint(adamModel,hairA);
            CopyHairTint(sonyaModel,hairS);
            var first=Group(transform,"Photo backlot: arranging the constructor");
            first.position=new Vector3(172,2,-137);
            Box(first,"Living room floor",new Vector3(0,-.071f,0),new Vector3(5,.12f,4.4f),plank);
            Box(first,"Behind living-room window",new Vector3(0,1.26f,1.62f),new Vector3(5,2.52f,.14f),wallpaper);
            Box(first,"Living-room side",new Vector3(-2.01f,1.26f,0),new Vector3(.10f,2.52f,3.8f),wallpaper);
            Box(first,"Skirting, warm wood",new Vector3(0,.044f,1.53f),new Vector3(4,.088f,.061f),paintedWood);
            Rug(first,new Vector3(0,.002f,.11f),2.33f,1.74f);
            Window(first,new Vector3(.80f,1.16f,1.52f),1.37f,1.33f);
            Frame(first,new Vector3(-.84f,1.34f,1.525f),.31f,.263f,ochre,-4f);
            Child(first,"Young Adam in the old photograph",new Vector3(-.42f,0,.32f),107f,false,true,true);
            Child(first,"Young Sonya in the old photograph",new Vector3(.44f,0,.29f),-123f,true,true,true);
            var blocks=Group(first,"Wooden constructor with deliberately missing blocks");
            blocks.localPosition=new Vector3(-.03f,0,.26f);
            for (int i=0;i<14;i++)
            {
                float x=(i%5-2)*.113f,z=(i/5-1)*.118f;
                var b=RoundBox(blocks,"Scattered painted toy brick",new Vector3(x,.025f,z),
                    new Vector3(.095f,.047f,.060f),.006f,new[]{scarlet,ochre,dullBlue,pine}[i%4]);
                b.localRotation=Quaternion.Euler(0,(i*71)%64,0);
            }
            Box(blocks,"Toy truck wheelbarrow chassis",new Vector3(.063f,.043f,.11f),new Vector3(.258f,.062f,.129f),dullBlue);
            Box(blocks,"Toy truck cab",new Vector3(.141f,.100f,.11f),new Vector3(.087f,.105f,.122f),ochre);
            foreach(float x in new[]{-.02f,.138f})
            foreach(float z in new[]{.034f,.182f})
                Ball(blocks,"Toy truck wood wheel",new Vector3(x,.038f,z),new Vector3(.066f,.065f,.025f),soles);
            Spot(first,"Window throw",new Vector3(.41f,2.72f,.55f),new Vector3(-.26f,.34f,.13f),new Color(.85f,.85f,.89f),10f,5.6f,92);
            Spot(first,"Room light",new Vector3(-1.12f,1.61f,-1.23f),new Vector3(-.14f,.22f,.33f),new Color(1f,.77f,.54f),7f,4.8f,84);
            var imageA=Snapshot(first,new Vector3(1.13f,1.25f,-1.46f),new Vector3(0,.34f,.28f),"Builders in the family room",20);

            var school=Group(transform,"Photo backlot: outside school");
            school.position=new Vector3(215,2,-142);
            Box(school,"Schoolyard pavement",new Vector3(0,-.065f,0),new Vector3(7,.12f,6),plank);
            Box(school,"Green school wall",new Vector3(0,1.95f,1.68f),new Vector3(5.8f,3.9f,.244f),schoolWall);
            Box(school,"Paint below the windows",new Vector3(0,.64f,1.52f),new Vector3(5.81f,1.28f,.06f),dullBlue);
            for(int i=0;i<7;i++)
                Box(school,"School siding seam",new Vector3(0,1.31f+i*.147f,1.536f),new Vector3(5.8f,.008f,.009f),paintedWood);
            Window(school,new Vector3(-1.52f,1.74f,1.48f),1.45f,1.50f);
            Window(school,new Vector3(1.59f,1.74f,1.48f),1.50f,1.50f);
            var schoolDoor=Group(school,"School entry porch");
            schoolDoor.localPosition=new Vector3(.05f,.0f,1.46f);
            Box(schoolDoor,"Dark double entrance",new Vector3(0,1.04f,0),new Vector3(1.10f,2.08f,.062f),doorWood);
            Box(schoolDoor,"Door split",new Vector3(0,1.02f,-.044f),new Vector3(.019f,2.04f,.008f),soles);
            for(int i=-1;i<=1;i+=2)
            {
                Box(schoolDoor,"Door glass",new Vector3(i*.268f,1.46f,-.046f),new Vector3(.354f,.593f,.009f),glass);
                Box(schoolDoor,"Push bar",new Vector3(i*.265f,1.007f,-.062f),new Vector3(.231f,.029f,.022f),brass);
                Box(schoolDoor,"School ivy tile",new Vector3(i*.61f,.925f,-.032f),new Vector3(.095f,1.84f,.124f),pine);
            }
            for(int step=0;step<3;step++)
                Box(schoolDoor,"Entrance step",new Vector3(0,.026f*step,-.32f+step*.083f),
                    new Vector3(1.60f-step*.07f,.049f,.29f),paintedWood);
            for(int i=0;i<7;i++)
                Box(school,"Weathered paving seam",new Vector3((i-3)*.51f,.001f,.14f),new Vector3(.012f,.002f,3.4f),pages);
            var pupil=Child(school,"Adam outside primary school",new Vector3(.125f,0,.27f),177f,false,false,false);
            var rucksack=Satchel(pupil,new Vector3(.0f,.467f,-.134f),0,false);
            rucksack.localScale=Vector3.one*1.17f;
            for (int side=-1;side<=1;side+=2)
                Limb(pupil,"Worn red shoulder strap visible from front",new Vector3(side*.088f,.764f,-.019f),
                    new Vector3(side*.112f,.553f,.077f),.015f,.012f,lining);
            Spot(school,"Cloudy daylight",new Vector3(-1.85f,3.65f,-.55f),new Vector3(0,.74f,.57f),new Color(.75f,.84f,1f),23f,7f,91);
            Spot(school,"Rebound from pavement",new Vector3(.91f,1.22f,-1.8f),new Vector3(0,.42f,.51f),new Color(.89f,.83f,.72f),6f,5.2f,79);
            var imageB=Snapshot(school,new Vector3(1.26f,.97f,-2.14f),new Vector3(.07f,.65f,.56f),"Second-year school portrait",43);
            firstPhoto.GetComponent<Renderer>().sharedMaterial=Flat("Old sibling print emulsion",Color.white,imageA);
            secondPhoto.GetComponent<Renderer>().sharedMaterial=Flat("Old school print emulsion",Color.white,imageB);
            var left=album.Find("Left page/Old print left/Printed emulsion");
            if(left) left.GetComponent<Renderer>().sharedMaterial=Flat("Earlier family print residue",new Color(.82f,.83f,.74f),imageA);
        }

        private void CopyHairTint(Transform reference,Material target)
        {
            if(!reference) return;
            foreach(var renderer in reference.GetComponentsInChildren<Renderer>(true))
            foreach(var material in renderer.sharedMaterials)
            {
                if(!material || !material.name.Contains("hair",StringComparison.OrdinalIgnoreCase)) continue;
                string key=material.HasProperty("_BaseColor")?"_BaseColor":"_Color";
                if(!material.HasProperty(key)) continue;
                var c=material.GetColor(key);
                if(c.maxColorComponent<.045f || c.maxColorComponent>.66f) continue;
                if(target.HasProperty("_BaseColor")) target.SetColor("_BaseColor",Color.Lerp(target.GetColor("_BaseColor"),c,.29f));
                return;
            }
        }

        private void Window(Transform root,Vector3 position,float w,float h)
        {
            var t=Group(root,"Four-pane window");
            t.localPosition=position;
            Box(t,"Weathered window surround",Vector3.zero,new Vector3(w,h,.074f),paintedWood);
            Box(t,"Almond-painted frame",new Vector3(0,0,-.048f),new Vector3(w*.94f,h*.93f,.035f),paper);
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            {
                Box(t,"Fogged pane",new Vector3(x*w*.234f,y*h*.229f,-.071f),new Vector3(w*.413f,h*.411f,.007f),glass);
                Box(t,"Long daylight glint",new Vector3(x*w*.234f-.08f,y*h*.229f,-.078f),new Vector3(.034f,h*.372f,.001f),dullBlue);
            }
        }

        private Texture2D Snapshot(Transform stage,Vector3 camera,Vector3 aim,string title,int seed)
        {
            const int w=480,h=330;
            var rig=Group(stage,"Still photograph view");
            rig.localPosition=camera;
            rig.rotation=Quaternion.LookRotation(stage.TransformPoint(aim)-rig.position,Vector3.up);
            var view=rig.gameObject.AddComponent<Camera>();
            view.enabled=false;
            view.fieldOfView=35;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.27f,.32f,.33f);
            view.nearClipPlane=.055f;
            view.farClipPlane=16;
            view.allowHDR=false;
            view.allowMSAA=false;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            RenderTexture prior=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true);
            tex.name=title+" (aged print)";
            owned.Add(tex);
            try
            {
                view.targetTexture=target;
                view.Render();
                RenderTexture.active=target;
                tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
                var pixels=tex.GetPixels32();
                int brightest=0;
                foreach(var c in pixels) brightest=Mathf.Max(brightest,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));
                if(brightest<18) throw new InvalidOperationException("The private photo camera returned an empty image.");
                var random=new System.Random(seed);
                for (int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int i=y*w+x;
                    var c=pixels[i];
                    float l=(.29f*c.r + .58f*c.g + .13f*c.b)/255f;
                    float dx=(x-(w-1)*.5f)/(w*.5f),dy=(y-(h-1)*.5f)/(h*.5f);
                    float v=Mathf.Clamp01(1-.17f*(dx*dx+dy*dy));
                    float grain=(float)(random.NextDouble()-.5)*.084f;
                    float dust=random.NextDouble()>.995?-.075f:0;
                    byte Byte(float f)=> (byte)(255*Mathf.Clamp01(f));
                    pixels[i]=new Color32(Byte(.044f+v*(.76f*c.r/255f+.16f*l)+grain+dust),
                        Byte(.048f+v*(.73f*c.g/255f+.12f*l)+grain+dust),
                        Byte(.050f+v*(.69f*c.b/255f+.12f*l)+grain+dust),255);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
            }
            catch(Exception e)
            {
                Debug.LogWarning("A family photo could not be collected from the private camera: "+e.Message,this);
                var pixels=new Color32[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=x/(float)w,v=y/(float)h;
                    float floor=v<.32f?.24f:.49f;
                    float dark=seed==20
                        ? Mathf.Min(Portrait(u,v,.34f,.42f,.16f),Portrait(u,v,.65f,.41f,.15f))
                        : Portrait(u,v,.52f,.45f,.18f);
                    float n=Mathf.PerlinNoise(u*60f+seed,v*55f)*.13f;
                    pixels[y*w+x]=new Color(floor*dark+n+.080f,floor*dark+n+.054f,floor*dark+n+.032f,1);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
                static float Portrait(float x,float y,float cx,float cy,float width)
                {
                    float head=(x-cx)*(x-cx)/(width*.26f*width*.26f)+(y-cy-.14f)*(y-cy-.14f)/(.102f*.102f);
                    float body=(x-cx)*(x-cx)/(width*.52f*width*.52f)+(y-cy+.03f)*(y-cy+.03f)/(.13f*.13f);
                    return Mathf.Min(head,body)<1f?.46f:1f;
                }
            }
            finally
            {
                view.targetTexture=null;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }
            tex.filterMode=FilterMode.Bilinear;
            tex.wrapMode=TextureWrapMode.Clamp;
            return tex;
        }


        private Texture2D Pattern(int seed, float cells, int kind)
        {
            const int size=96;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            texture.name="Album backlot grain "+seed;
            texture.wrapMode=TextureWrapMode.Repeat;
            texture.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[size*size];
            var random=new System.Random(seed);
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float coarse=Mathf.PerlinNoise(seed+u*cells,v*cells+35f);
                float speck=(float)random.NextDouble();
                float weight=kind switch
                {
                    0=>.71f + .14f*coarse+.10f*Mathf.PerlinNoise(seed+u*24f,v*3.1f)+.05f*speck,
                    1=>.81f + .12f*coarse+.07f*speck,
                    2=>.72f + .10f*coarse+.09f*((x+y)%3==0?0:1)+.09f*speck,
                    3=>.69f + .19f*coarse+.12f*(Mathf.Sin(y*2.7f)*.5f+.5f),
                    4=>.69f+.13f*coarse+.10f*(Mathf.Sin(u*21f*Mathf.PI)*Mathf.Sin(v*21f*Mathf.PI)*.5f+.5f)+.08f*speck,
                    _=>.68f+.16f*coarse+.11f*((x%3==0||y%3==0)?0:1)+.05f*speck
                };
                byte c=(byte)Mathf.Clamp(Mathf.RoundToInt(weight*255),0,255);
                pixels[y*size+x]=new Color32(c,c,c,255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            owned.Add(texture);
            return texture;
        }

        private Material Make(string name,Color tint,float smooth,Texture tex=null)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) shader=Shader.Find("Standard");
            if(!shader) shader=Shader.Find("Unlit/Color");
            var mat=new Material(shader){name=name};
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",tint);
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",smooth);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",smooth);
            if(tex && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
            if(tex && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",tex);
            owned.Add(mat);
            return mat;
        }

        private Material Flat(string name,Color tint,Texture tex=null)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) shader=Shader.Find(tex?"Unlit/Texture":"Unlit/Color");
            if(!shader) return Make(name,tint,.1f,tex);
            var mat=new Material(shader){name=name};
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",tint);
            if(tex&&mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
            if(tex&&mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",tex);
            owned.Add(mat);
            return mat;
        }

        private static Transform Group(Transform parent,string name)
        {
            var n=new GameObject(name).transform;
            n.SetParent(parent,false);
            return n;
        }

        private static void Spot(Transform parent,string name,Vector3 position,Vector3 focus,Color tint,float power,float range,float angle)
        {
            var node=Group(parent,name);
            node.localPosition=position;
            node.localRotation=Quaternion.LookRotation(focus-position);
            var light=node.gameObject.AddComponent<Light>();
            light.type=LightType.Spot;
            light.color=tint;
            light.intensity=power;
            light.range=range;
            light.spotAngle=angle;
            light.innerSpotAngle=angle*.60f;
            light.shadows=LightShadows.None;
        }

        private Transform Geom(Transform parent,string name,Mesh mesh,Material mat)
        {
            var node=Group(parent,name);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return node;
        }

        private Mesh cube, sphere;
        private Transform Box(Transform root,string name,Vector3 at,Vector3 dims,Material mat)
        {
            if(!cube)
            {
                var verts=new List<Vector3>(24);
                var uv=new List<Vector2>(24);
                var triangles=new List<int>(36);
                Face(Vector3.forward,Vector3.right,Vector3.up);
                Face(Vector3.back,Vector3.left,Vector3.up);
                Face(Vector3.right,Vector3.back,Vector3.up);
                Face(Vector3.left,Vector3.forward,Vector3.up);
                Face(Vector3.up,Vector3.right,Vector3.back);
                Face(Vector3.down,Vector3.right,Vector3.forward);
                cube=MeshAsset("Backlot rectangular stock",verts.ToArray(),uv.ToArray(),triangles.ToArray());
                void Face(Vector3 n,Vector3 r,Vector3 u)
                {
                    int i=verts.Count;
                    n*=.5f;r*=.5f;u*=.5f;
                    verts.AddRange(new[]{n-r-u,n+r-u,n+r+u,n-r+u});
                    uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                    triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                }
            }
            var node=Geom(root,name,cube,mat);
            node.localPosition=at;
            node.localScale=dims;
            return node;
        }

        private Transform RoundBox(Transform root,string name,Vector3 at,Vector3 dims,float rad,Material mat)
        {
            const int resolution=5;
            const int sides=resolution*4;
            float x=dims.x*.5f,z=dims.z*.5f,y=dims.y*.5f;
            float r=Mathf.Min(rad,Mathf.Min(x,z)*.98f);
            float bevel=Mathf.Min(dims.y*.23f,r*.65f);
            var verts=new Vector3[sides*4+2];
            var uv=new Vector2[verts.Length];
            var tri=new List<int>(sides*24);
            for(int layer=0;layer<4;layer++)
            {
                float inset=layer==0||layer==3?bevel:0;
                float yy=layer switch{0=>-y,1=>-y+bevel,2=>y-bevel,_=>y};
                for(int c=0;c<4;c++)
                for(int i=0;i<resolution;i++)
                {
                    float angle=(c+i/(float)(resolution-1))*Mathf.PI*.5f;
                    float cx=(c==0||c==3?1:-1)*(x-r),cz=(c<=1?1:-1)*(z-r);
                    Vector3 p=new(cx+Mathf.Cos(angle)*(r-inset),yy,cz+Mathf.Sin(angle)*(r-inset));
                    int id=layer*sides+c*resolution+i;
                    verts[id]=p;
                    uv[id]=new Vector2(p.x/dims.x+.5f,p.z/dims.z+.5f);
                }
            }
            int bottom=sides*4,top=bottom+1;
            verts[bottom]=new Vector3(0,-y,0);verts[top]=new Vector3(0,y,0);
            uv[bottom]=uv[top]=new Vector2(.5f,.5f);
            for(int i=0;i<sides;i++)
            {
                int next=(i+1)%sides;
                for(int layer=0;layer<3;layer++)
                {
                    int a=layer*sides+i,b=layer*sides+next,c=(layer+1)*sides+i,d=(layer+1)*sides+next;
                    tri.AddRange(new[]{a,c,b,b,c,d});
                }
                tri.AddRange(new[]{bottom,i,next,top,3*sides+next,3*sides+i});
            }
            var node=Geom(root,name,MeshAsset(name,verts,uv,tri.ToArray()),mat);
            node.localPosition=at;
            return node;
        }

        private Transform Ball(Transform root,string name,Vector3 at,Vector3 dims,Material mat)
        {
            if(!sphere)
            {
                const int rows=8,cols=14;
                var verts=new Vector3[(rows+1)*(cols+1)];
                var uv=new Vector2[verts.Length];
                var triangles=new List<int>(rows*cols*6);
                for(int r=0;r<=rows;r++)
                for(int c=0;c<=cols;c++)
                {
                    float y=r/(float)rows,v=c/(float)cols;
                    float h=Mathf.PI*(y-.5f),a=2*Mathf.PI*v;
                    int i=r*(cols+1)+c;
                    verts[i]=new Vector3(Mathf.Cos(h)*Mathf.Cos(a),Mathf.Sin(h),Mathf.Cos(h)*Mathf.Sin(a))*.5f;
                    uv[i]=new Vector2(v,y);
                    if(r==rows||c==cols)continue;
                    int next=(r+1)*(cols+1)+c;
                    triangles.AddRange(new[]{i,next,i+1,i+1,next,next+1});
                }
                sphere=MeshAsset("Backlot rounded child silhouette",verts,uv,triangles.ToArray());
                var normals=new Vector3[verts.Length];
                for(int i=0;i<verts.Length;i++)normals[i]=verts[i].normalized;
                sphere.normals=normals;
            }
            var node=Geom(root,name,sphere,mat);
            node.localPosition=at;
            node.localScale=dims;
            return node;
        }

        private Transform Loft(Transform root,string name,Vector3 at,Vector3[] rings,Material mat,int sides)
        {
            var verts=new Vector3[rings.Length*sides+2];
            var uv=new Vector2[verts.Length];
            var tris=new List<int>(sides*rings.Length*6);
            for(int y=0;y<rings.Length;y++)
            for(int r=0;r<sides;r++)
            {
                float angle=2*Mathf.PI*r/sides;
                int id=y*sides+r;
                verts[id]=new Vector3(rings[y].x*Mathf.Cos(angle),rings[y].y,rings[y].z*Mathf.Sin(angle));
                uv[id]=new Vector2(r/(float)(sides-1),y/(float)(rings.Length-1));
                if(y==rings.Length-1)continue;
                int a=id,b=y*sides+(r+1)%sides,c=id+sides,d=b+sides;
                tris.AddRange(new[]{a,c,b,b,c,d});
            }
            int low=rings.Length*sides,hi=low+1,last=(rings.Length-1)*sides;
            verts[low]=new Vector3(0,rings[0].y,0);verts[hi]=new Vector3(0,rings[^1].y,0);
            for(int i=0;i<sides;i++)
                tris.AddRange(new[]{low,i,(i+1)%sides,hi,last+(i+1)%sides,last+i});
            var node=Geom(root,name,MeshAsset(name,verts,uv,tris.ToArray()),mat);
            node.localPosition=at;
            return node;
        }

        private Transform Limb(Transform root,string name,Vector3 from,Vector3 to,float a,float b,Material mat)
        {
            Vector3 step=to-from;
            var node=Loft(root,name,from,new[]{new Vector3(a*.75f,-.005f,a*.75f),
                new Vector3(a,.018f,a),new Vector3(b,Mathf.Max(.019f,step.magnitude-.018f),b),
                new Vector3(b*.78f,step.magnitude+.007f,b*.78f)},mat,8);
            node.localRotation=Quaternion.FromToRotation(Vector3.up,step);
            return node;
        }

        private void PanelWall(Transform root,Vector3 at,Vector3 dimensions,Material mat)
            => Box(root,"Closed in by patterned plaster",at,dimensions,mat);

        private Transform Plane(Transform parent,string title,Vector3 pos,float w,float h,Material mat)
        {
            float x=w*.5f,z=h*.5f;
            var node=Surface(parent,title,new[]{new Vector3(-x,0,-z),new Vector3(-x,0,z),new Vector3(x,0,z),new Vector3(x,0,-z)},
                new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},new[]{0,1,2,0,2,3},mat,false);
            node.localPosition=pos;
            return node;
        }

        private Transform Surface(Transform root,string name,Vector3[] points,Vector2[] uv,int[] tris,Material mat,bool both)
        {
            if(both)
            {
                int n=points.Length;
                var p=new Vector3[n*2];var tex=new Vector2[n*2];var t=new int[tris.Length*2];
                Array.Copy(points,p,n);Array.Copy(points,0,p,n,n);
                Array.Copy(uv,tex,n);Array.Copy(uv,0,tex,n,n);
                Array.Copy(tris,t,tris.Length);
                for(int i=0;i<tris.Length;i+=3)
                { t[tris.Length+i]=tris[i]+n;t[tris.Length+i+1]=tris[i+2]+n;t[tris.Length+i+2]=tris[i+1]+n; }
                points=p;uv=tex;tris=t;
            }
            return Geom(root,name,MeshAsset(name,points,uv,tris),mat);
        }

        private Mesh MeshAsset(string name,Vector3[] p,Vector2[] uv,int[] t)
        {
            var mesh=new Mesh{name=name,vertices=p,uv=uv,triangles=t};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            return mesh;
        }

        private static float Ease(float t)=>t*t*(3f-2f*t);

        private void OnDestroy()
        {
            foreach(var resource in owned)
                if(resource) Destroy(resource);
            owned.Clear();
        }
    }
}
