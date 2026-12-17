using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed class IntroAlbumPresentActing
    {
        internal readonly AlbumRig Adam, Sonya, Elena, Viktor, Hall, Guest, Room;
        internal readonly Transform Phone, Cup, Bag, Messages;
        readonly Transform[] chairs;
        readonly AlbumRig[] performers;
        readonly Camera sensor;
        readonly Light tableFill,hallFill,roomFill;
        readonly Transform dinnerPhones, hallPhones, roomPhones;
        readonly Transform parent;
        readonly AlbumCutSet book;
        readonly Transform[] glasses;
        readonly Transform bottle;
        readonly Vector3 bottleRest;
        readonly Quaternion bottleRotation;
        readonly SkinnedMeshRenderer adamBody;
        readonly int smile;
        float t,seconds;
        float F(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,seconds));
        float Pulse(float a,float b,float c,float d)=>F(a,b)-F(c,d);
        float E(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        float Beat(float a,float b,float c,float d)=>E(a,b)-E(c,d);
        static Vector3 Mix(Vector3 a,Vector3 b,float w)=>Lerp(a,b,w);

        internal IntroAlbumPresentActing(Transform parent,Transform[] nodes,IntroAlbumHeroProps props,Transform messages,AlbumCutSet set)
        {
            this.parent=parent;
            book=set;
            Transform Node(string name)=>nodes.First(x=>x.name==name);
            foreach(var label in new[]{"Герой · за столом","Герой · спальня","Герой · коридор"})
                AlbumPortrait.Fit(Node(label));
            Adam=new AlbumRig(Node("Герой · за столом"));
            Room=new AlbumRig(Node("Герой · спальня"));
            Hall=new AlbumRig(Node("Герой · коридор"));
            Sonya=new AlbumRig(Node("Sonya · visual"));
            Elena=new AlbumRig(Node("Elena · visual"));
            Viktor=new AlbumRig(Node("Viktor · visual"));
            var guest=Object.Instantiate(Resources.Load<GameObject>("FamilyAlbumCut/Portrait/SonyaPortrait"),parent,false);
            guest.name="Sonya • hallway farewell";
            Guest=new AlbumRig(guest.transform);
            performers=new[]{Adam,Sonya,Elena,Viktor,Hall,Guest,Room};
            chairs=Enumerable.Range(1,4).Select(i=>Node("Walnut dining chair · "+i)).ToArray();
            foreach(var item in nodes)
            {
                if(!item.parent || item.parent.name!="Birthday table" || Mathf.Abs(item.position.z-1.09f)>.155f)continue;
                if(item.position.x<.28f || item.position.x>.729f)continue;
                if(item.name=="Chipped plate" || item.name.StartsWith("Place setting") ||
                   item.name.StartsWith("Cutlery") || item.name=="Folded paper napkin")
                    item.position+=right*.223f;
            }
            Phone=props.Spawn("SonyaPhone");
            Phone.name="Adam's recording";
            Display(Phone);
            Bag=props.Spawn("TravelBag");
            Cup=props.Spawn("Tumbler");
            glasses=Enumerable.Range(0,3).Select(i=>Object.Instantiate(Cup,parent,false)).ToArray();
            bottle=nodes.Where(n=>n.name=="Empty glass bottle").OrderBy(n=>Vector3.Distance(n.position,new(1.62f,.819f,.89f))).First();
            bottleRest=bottle.position;
            bottleRotation=bottle.rotation;
            adamBody=Adam.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Body");
            smile=adamBody.sharedMesh.GetBlendShapeIndex("Photo Smile");
            sensor=Node("Rear camera optical centre").GetComponent<Camera>();
            Node("Old table lamp").position=new Vector3(-.72f,.83f,.354f);
            Messages=messages;
            var shell=props.Spawn("SonyaPhone",messages);
            shell.localRotation=Quaternion.Euler(0,180,0);
            shell.localScale=new Vector3(171f,158f,67f);
            messages.Find("Phone screen").localPosition=back*.0074f;
            foreach(Transform piece in messages)
                if(piece!=shell && piece.name!="Phone screen")piece.gameObject.SetActive(false);
            AlbumPortrait.Style(Elena.Root);
            AlbumPortrait.Style(Sonya.Root);
            AlbumPortrait.Style(Guest.Root);
            dinnerPhones=AlbumPortrait.Headset(Adam,props);
            hallPhones=AlbumPortrait.Headset(Hall,props);
            roomPhones=AlbumPortrait.Headset(Room,props);
            tableFill=Fill("Window return",new Vector3(-.3f,1.92f,1.06f),new Color(1,.79f,.58f),1.25f,3.8f);
            hallFill=Fill("Blue hall practical",new Vector3(8.47f,1.99f,-.58f),new Color(.57f,.76f,1),2.68f,3.4f);
            roomFill=Fill("Desk bounce",new Vector3(10.49f,1.73f,.12f),new Color(.76f,.79f,1),1.76f,3.2f);

        }

        Light Fill(string label,Vector3 point,Color color,float power,float radius)
        {
            var l=new GameObject(label).AddComponent<Light>();
            l.transform.SetParent(parent,false);l.transform.position=point;l.type=LightType.Point;
            l.range=radius;l.intensity=power;l.color=color;
            return l;
        }

        static void Display(Transform device)
        {
            var canvas=new GameObject("Recording player",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            var rect=(RectTransform)canvas.transform;
            rect.SetParent(device,false);
            rect.localPosition=forward*(.0094f/device.lossyScale.x);
            rect.localRotation=Quaternion.Euler(0,180,0);
            rect.localScale=one*(.00030f/device.lossyScale.x);
            rect.sizeDelta=new Vector2(188,360);
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            void Label(string str,int y,int size,Color tint)
            {
                var text=new GameObject("Tape label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                text.rectTransform.SetParent(rect,false);text.rectTransform.sizeDelta=new Vector2(186,47);
                text.rectTransform.anchoredPosition=new Vector2(0,y);
                text.text=str;text.font=font;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=tint;
            }
            Label("МОИ ЗАПИСИ",117,18,Color.white);
            Label("Дубль 07",72,30,Color.white);
            Label("0:00     /     2:14",-65,18,Color.white);
            Label("СЛУШАТЬ",-117,21,new Color(1,.37f,.29f));
            for(int i=0;i<32;i++)
            {
                var bar=new GameObject("Audio peak",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                bar.rectTransform.SetParent(rect,false);
                bar.rectTransform.anchoredPosition=new Vector2((i-15.5f)*5,3);
                bar.rectTransform.sizeDelta=new Vector2(3,5+55*Mathf.PerlinNoise(i*.32f,2.1f)*Mathf.Abs(Mathf.Cos(i*.73f)));
                bar.color=new Color(1,.32f,.22f);
            }
        }

        internal void Restore()
        {
            foreach(var r in performers)r.Restore();
        }

        internal void Apply(float time,int memory,string who,float level,float clock,float age,float duration,string lastSpeaker,float lastLevel,
            AdamSpeechShapes.Pose speech)
        {
            t=time;seconds=clock;
            if(smile>=0)
                adamBody.SetBlendShapeWeight(smile,28*Pulse(12.58f,14.4f,19.34f,20.54f)
                    +55*Pulse(207.78f,208.03f,208.04f,208.15f));
            if(seconds>=30 && seconds<AlbumStory.Hall)
            {
                bottle.SetPositionAndRotation(bottleRest,bottleRotation);
                glasses[0].SetPositionAndRotation(new(.868f,.812f,1.298f),Quaternion.identity);
                glasses[1].SetPositionAndRotation(new(-.876f,.812f,1.278f),Quaternion.identity);
                glasses[2].SetPositionAndRotation(new(-.369f,.812f,1.309f),Quaternion.identity);
            }
            foreach(var glass in glasses)glass.gameObject.SetActive(time<70);
            tableFill.enabled=t<70 && memory==0;
            hallFill.enabled=t>=70 && t<82;
            float arrival=E(154.34f,157.9f);
            roomFill.enabled=(t>=94 && t<146.4f && memory==0) || arrival>0;
            roomFill.intensity=t<154 ? 1.76f : arrival*2.35f;
            roomFill.color=Color.Lerp(new(.76f,.79f,1),new(1,.74f,.52f),arrival);
            Guest.Root.gameObject.SetActive(hallFill.enabled);
            Bag.gameObject.SetActive(hallFill.enabled);
            Phone.gameObject.SetActive(t>=4.6f && t<19.97f);
            Cup.gameObject.SetActive(t<70);
            if(memory!=0)return;
            float Voice(string role)=>who==role?level:lastSpeaker==role?lastLevel:0;
            void Act(AlbumRig actor,string name,float phase,float force)
                =>actor.Phrase(seconds,age,who==name?duration:0,phase,force);
            if(t<70)
            {
                float release=F(170.78f,172.39f);
                Adam.BlendFromSeat(release);Sonya.BlendFromSeat(release);
                Elena.BlendFromSeat(release);Viktor.BlendFromSeat(release);
                Act(Adam,"Адам",1.3f,.85f); Act(Sonya,"Соня",3.42f,1.06f);
                Act(Elena,"Елена",.5f,1.24f); Act(Viktor,"Виктор",2.57f,.73f);
                float strain=Pulse(65,74,152,175);
                Adam.Face(seconds,2.6f,Voice("Адам"),208.65f,.41f*strain+.27f*Pulse(180,188,202,207),speech:speech);
                Sonya.Face(seconds,.12f,Voice("Соня"),208.94f,.55f*strain+.26f*Pulse(192,196,202,206));
                Elena.Face(seconds,1.42f,Voice("Елена"),208.4f,.19f*Pulse(129,133,156,163));
                Viktor.Face(seconds,3.21f,Voice("Виктор"),208.75f,.33f*Pulse(105,111,125,133));
                Dinner();
                AlbumPortrait.Wear(dinnerPhones,Adam,0);
                Adam.FinishPose();Sonya.FinishPose();Elena.FinishPose();Viktor.FinishPose();
                if(Phone.gameObject.activeSelf)
                    Phone.position=Adam.Right.Knuckles+Phone.up*.034f+Phone.forward*.018f+Phone.right*.007f;
            }
            else if(t<82)
            {
                Act(Guest,"Соня",2.76f,.83f); Act(Hall,"Адам",.17f,.58f);
                Guest.Face(seconds,1.1f,Voice("Соня"),237.61f,.48f*Pulse(221,224,242,246));
                Hall.Face(seconds,.15f,Voice("Адам"),228.32f,.38f*Pulse(224,228,245,248),speech:speech);
                Farewell();
                AlbumPortrait.Wear(hallPhones,Hall,0);
                Hall.FinishPose();Guest.FinishPose();
            }
            else if(t<147.4f)
            {
                if(seconds<384.75f)Act(Room,"Адам",1.14f,.79f);
                float impact=F(AlbumStory.Scream,385.17f)*(1-F(385.27f,386.34f));
                float recover=F(385.32f,385.54f)*(1-F(386.2f,387.12f));
                Room.Face(seconds,.4f,Voice("Адам")*(1-F(384.86f,384.98f)),300.6f,
                    Pulse(289,292,302,304)+.47f*impact+.20f*recover,
                    Mathf.Max(Pulse(286.6f,287.3f,290.14f,290.57f),.78f*impact+.12f*recover),speech);
                // One jaw envelope instead of a max-strength face held until a hard reset.
                if(seconds>=AlbumStory.Scream)
                    Room.SetMouth(68f*impact+6f*recover);
                Bedroom();
                Room.FinishPose();
                AlbumPortrait.Wear(roomPhones,Room,HeadsetLift());
            }
            else Room.SetMouth(0f);
        }

        void Gather(AlbumRig r,int chair,Vector3 start,Vector3 finish,float from,float to,float yaw,float endYaw,float height)
        {
            float weight=E(from,from+.47f);
            float stand=E(from+.27f,from+1.31f);
            float step=E(from+1.3f,to);
            float turn=E(from+1.1f,to-.15f);
            Vector3 front=Quaternion.Euler(0,yaw,0)*forward;
            float arc=Mathf.Sin(Mathf.PI*step);
            Vector3 seat=start-up*start.y;
            chairs[chair].SetPositionAndRotation(seat-front*(.026f+.62f*E(from+.15f,from+1.22f)),Quaternion.Euler(0,yaw+180,0));
            Vector3 takeoff=seat+front*.09f;
            Vector3 p=Mix(start,takeoff+up*height,stand)+front*(weight-stand)*.12f;
            Vector3 end=finish+up*height;
            float sign=chair==3?-1:1;
            p=Mix(p,end,step)+new Vector3(.026f*Mathf.Sin(step*4*Mathf.PI),.016f*Mathf.Abs(Mathf.Sin(step*4*Mathf.PI)),.13f*arc);
            r.Place(p,Mathf.Lerp(yaw,endYaw,turn));
            r.Bend(17*(weight-E(from+.68f,from+1.55f))+2*arc,0,sign*4*arc);
            if(stand<=0 && chair==0)return;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Vector3 planted=seat+front*Mathf.Lerp(.377f,.12f,weight)+Cross(up,front)*side*.118f;
                bool first=(i==0)==(finish.x>start.x);
                float phase=first?E(from+1.3f,Mathf.Lerp(from+1.3f,to,.60f)):E(Mathf.Lerp(from+1.3f,to,.4f),to);
                Vector3 target=finish+r.Side*side*(chair==3?.089f:.114f)+r.Front*side*.029f;
                Vector3 foot=Mix(planted,target,phase)+up*((chair==0?.132f:chair==2?.09f:.077f)+.078f*Mathf.Sin(phase*Mathf.PI));
                (i==0?r.LeftLeg:r.RightLeg).Foot(foot,r.Front+side*r.Side*.086f);
            }
        }

        void Dinner()
        {
            float share=Beat(4.65f,6.45f,17.92f,19.94f);
            float offer=Beat(6.76f,8.64f,11.38f,13.28f);
            float lean=Beat(6.06f,7.66f,11.76f,13.41f);
            float family=E(59.3f,62.12f);
            float collar=Beat(59.34f,60.09f,61.29f,62.2f);
            float shelter=Beat(60.66f,62.5f,66.45f,68.9f);
            float release=E(65.61f,67.48f);
            float shift=E(67.37f,69.92f);
            Gather(Sonya,3,new(-1.06f,.55f,1.648f),new(-.856f,0,1.815f),54.15f,57.29f,132,152,.823f);
            Gather(Elena,1,new(.55f,.55f,1.808f),new(.078f,0,1.763f),52.76f,56.48f,177,200,.856f);
            Gather(Viktor,2,new(1.51f,.568f,1.805f),new(.626f,0,1.951f),55.62f,60.24f,170,193,.909f);
            Gather(Adam,0,new(-.43f,.552f,1.829f),new(-.436f,0,1.737f),57.31f,59.42f,180,167,.844f);
            if(seconds>37.86f && seconds<46.99f)FetchAlbum();
            float twist=Beat(33.9f,35.85f,45.05f,46.6f);
            Adam.Bend(.97f*Mathf.Sin(1.47f*seconds)+6*offer+7*twist+9*shift,-13*twist+12*offer+14*shift,2*offer);
            Sonya.Bend(14*lean+9*shelter+1.5f*Mathf.Sin(seconds*1.63f),-7*lean,4*lean+9*shelter);
            Elena.Bend(11*collar+3*release+1.3f*Mathf.Sin(seconds*1.82f),-15*collar,-6*collar);
            float avoid=Beat(36.4f,37.88f,48.91f,50.57f);
            Viktor.Bend(11*avoid+4*family+Mathf.Sin(seconds*1.26f),-9*avoid,2*avoid);
            var aim=new Vector3(-.254f,1.411f,1.804f);
            sensor.transform.rotation=Quaternion.LookRotation(aim-sensor.transform.position);
            sensor.fieldOfView=37;
            var lens=sensor.transform.position+up*.053f;
            Vector3 album=new(-.045f,.84f,1.018f);
            Vector3 phoneGoal=new(-.631f,1.071f,1.327f);
            float ask=Beat(33.47f,34.4f,46.22f,47.41f);
            Adam.Look(Sonya.Eye,3*share-5*twist+5*release);
            Adam.Look(Viktor.Eye,-3,Pulse(2.1f,3.4f,8.52f,10.03f));
            Adam.Look(phoneGoal,3,Pulse(9.4f,11.36f,17.05f,18.43f));
            Adam.Look(album,-2,F(18.64f,20.23f));
            Adam.Look(Viktor.Eye,-5*twist,ask);
            Adam.Look(Elena.Eye,4,Beat(51.5f,52.73f,55.55f,56.6f));
            Adam.Look(lens,1,E(62.65f,64.68f)-release);
            Sonya.Look(Mix(Mix(Mix(Mix(Adam.Eye,Viktor.Eye,Beat(36.58f,37.58f,44.9f,45.55f)),phoneGoal,lean),album,Beat(11.25f,12.61f,20.06f,21.5f)),lens,family-release),6*shelter,.96f);
            Elena.Look(Mix(Mix(Adam.Eye,album,Beat(9.3f,11.53f,44.53f,46.14f)),lens,E(61.21f,62.54f)-.6f*release),-5*collar);
            Cup.position=new Vector3(1.272f+.089f*Beat(39.3f,41.05f,43.04f,44.94f),.812f,1.273f);
            Cup.rotation=Quaternion.Euler(0,51*Beat(38.21f,40.5f,46.16f,48.26f),0);
            Viktor.Look(Mix(Mix(Adam.Eye,Cup.position,avoid),lens,family-release),4*avoid);
            if(t<52.6f)
            {
                float seated=1-F(170.19f,171.97f);
                Sonya.Right.Hand(Sonya.Right.A.position+Sonya.Front*.246f+Sonya.Side*.058f-up*.349f,Sonya.Front,down,.39f,seated);
                Sonya.Left.Hand(Sonya.Left.A.position+Sonya.Front*.295f-Sonya.Side*.058f-up*.329f,Sonya.Front,down,.28f,seated);
                Vector3 grip=Mix(new(-.64f,.71f,1.586f),phoneGoal,share)+new Vector3(-.071f*offer,.04f*offer,0);
                Adam.Right.Hand(grip+new Vector3(.037f,-.086f,.056f),new(-.42f,.72f,-.64f),up,.79f,E(4.26f,5.4f)-E(19.31f,20.45f));
                Phone.SetPositionAndRotation(Adam.Right.Knuckles+new Vector3(-.026f,.036f,.009f),
                    Quaternion.LookRotation(new Vector3(-.7f-.35f*offer,.56f,.67f-.54f*offer),up));
                Sonya.Left.Hand(Phone.position+new Vector3(-.124f,-.053f,.033f),right+up*.22f-forward*.24f,down,.46f,lean*Pulse(10.43f,12.18f,13.85f,14.98f));
                Viktor.Left.Hand(Viktor.Left.A.position+new Vector3(.045f,-.371f,-.261f),back,down,.27f,seated);
                Adam.Left.Hand(Adam.Left.A.position+new Vector3(.061f,-.445f,-.171f),down+back,right,0,seated);
                float touch=Beat(36.68f,38.26f,47.42f,49.34f);
                Viktor.Right.Hand(Cup.position+new Vector3(-.061f,.063f,.105f),new(.21f,-.12f,-1),right,.84f,touch);
                TableBusiness();
                return;
            }
            Sonya.Right.Hand(Sonya.Right.A.position+Sonya.Side*.082f+Sonya.Front*.121f-up*.414f,down,-Sonya.Side,.29f,E(55,56.5f));
            var seam=Adam.Left.A.position+new Vector3(.003f,-.064f,-.083f);
            seam+=up*.047f*Beat(60.13f,60.61f,60.78f,61.25f);
            if(collar>0)
                Elena.Right.Contact(seam+new Vector3(.086f,.005f,-.061f),left+up*.18f+forward*.43f,forward,
                    seam+new Vector3(.023f,.011f,-.012f),back+left*.075f+down*.84f,1,collar);
            Sonya.Left.Hand(Adam.Right.A.position+new Vector3(-.033f,.052f,.041f),
                back+right*.24f+down*.42f,down,.24f,shelter,elbowGuide:forward+left*.09f-down*.19f);
            float jacket=Beat(60.47f,61.44f,62.21f,63.26f);
            Viktor.Left.Hand(Viktor.Shoulder+Viktor.Front*.213f-up*(.16f+.15f*E(61.34f,62.28f))-Viktor.Side*.094f,
                Viktor.Side+up*.36f,-Viktor.Front,.55f,jacket);
            float pose=E(61.72f,63.15f);
            Elena.Left.Hand(Elena.Left.A.position+new Vector3(.079f,-.433f,-.127f),down+left*.23f,left,.26f,pose);
            Elena.Right.Hand(Elena.Right.A.position+new Vector3(-.003f,-.408f,-.234f),down+right*.34f,right,.32f,pose,elbowGuide:left+back*.45f+down*.6f);
            Viktor.Right.Hand(Viktor.Right.A.position+new Vector3(-.006f,-.477f,-.096f),down+right*.35f,right,.39f,pose);
            if(t>57)
            {
                float loose=E(57,58.4f);
                Adam.Left.Hand(Adam.Left.A.position+Adam.Front*.09f-Adam.Side*.065f-up*.51f,down,Adam.Side,0,loose);
                Adam.Right.Hand(Adam.Right.A.position+Adam.Front*.06f+Adam.Side*.08f-up*.51f,down,-Adam.Side,0,loose);
            }
        }

        // Elena stands, sidesteps the chair and lifts the closed book off the sideboard.
        void FetchAlbum()
        {
            float rise=Pulse(38.08f,39.36f,44.88f,46.24f);
            float walk=Pulse(38.87f,40.86f,43.04f,45.21f);
            float face=Pulse(39.19f,40.78f,42.38f,44.19f);
            float bend=Pulse(40.61f,41.43f,41.74f,42.56f);
            float step=F(38.85f,40.78f)+F(43.06f,45.18f);
            var position=new Vector3(.55f+.275f*walk+.104f*face,.55f+.306f*rise+.012f*Mathf.Abs(Mathf.Sin(step*3*Mathf.PI)),
                1.808f+.173f*walk-.061f*rise);
            Elena.Place(position,177-171*face);
            chairs[1].position+=forward*.287f*rise-left*.004f*rise;
            Elena.Bend(13*Pulse(37.86f,38.39f,38.49f,39.37f)+22*bend+11*Pulse(44.65f,45.57f,46.21f,46.98f),0,1.8f*Mathf.Sin(3*Mathf.PI*step));
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                float stride=Mathf.Sin(Mathf.PI*step*3)*side;
                var home=new Vector3(.55f-.109f*side,.091f,1.425f);
                var foot=new Vector3(position.x,.09f,position.z)+Elena.Side*side*.108f+Elena.Front*(.032f+.079f*stride)+up*(Mathf.Max(0,stride)*.075f);
                var leg=i==0?Elena.LeftLeg:Elena.RightLeg;
                leg.Foot(Mix(home,foot,Pulse(37.98f,38.8f,45.62f,46.47f)),Elena.Front+Elena.Side*.095f*side);
            }
        }

        void AlbumHands()
        {
            float page=Pulse(55.01f,56.59f,58.4f,59.42f);
            float open=Pulse(45.12f,46.43f,48.46f,49.34f);
            float shut=Pulse(150.31f,151.86f,153.55f,154.69f);
            float reach=open+page+shut;
            float fetch=Pulse(37.89f,39.23f,45.78f,46.94f);
            float hold=Pulse(40.54f,41.52f,45.68f,47.02f);
            // Retain wrist control through the approach and withdrawal. Blending straight
            // from the cover to the seated pose would pull both hands through the table.
            float action=Pulse(37.93f,39.35f,48.91f,49.58f)
                        +Pulse(54.81f,55.8f,58.83f,59.61f)
                        +Pulse(150.1f,151.02f,154f,154.72f);
            if(reach>0)
            {
                Elena.Keep(Elena.Root);
                Elena.Root.position+=(left*.118f+back*.053f)*reach;
            }
            Elena.Bend(16*reach,7*reach,-3*reach);
            book.Carry(seconds,Elena);
            if(action<=0)return;
            var album=book.AlbumTransform;
            Elena.Look(album.position,-3,Mathf.Max(reach,fetch));
            var edge=page>0?book.PageEdge:book.Edge(.247f,.134f);
            float release=Pulse(44.73f,45.46f,45.77f,46.34f);
            float seated=F(46.43f,47.51f);
            float setDown=Mathf.Max(reach,Pulse(44.2f,45.55f,47.76f,48.48f));
            for(int i=0;i<2;i++)
            {
                var arm=i==0?Elena.Left:Elena.Right;
                float side=i==0?-1:1;
                var outside=Elena.Side*side;
                var rest=arm.A.position+outside*.081f+Elena.Front*.145f-up*.414f;
                var under=album.TransformPoint(new Vector3(-.143f-side*.18f,.012f+.063f*release,.088f));
                var raised=arm.A.position+outside*.121f+Elena.Front*.023f-up*.139f;
                var target=Mix(Mix(rest,under,hold),raised,seated);
                if(seconds>46.43f)target+=up*(.145f*Mathf.Sin(reach*Mathf.PI));
                var facing=Mix(Mix(down,album.right*side-album.forward,hold),Elena.Front+down*.19f,seated);
                var palm=Mix(-outside*.78f+down*.45f,down*.53f+right*.63f+forward*.13f,reach);
                if(i==1)
                {
                    target=Mix(target,edge+new Vector3(.009f,.038f,.083f),reach);
                    facing=Mix(facing,back+left*.12f+down*.16f,reach);
                }
                else
                {
                    target=Mix(target,new(.638f,.856f,1.422f),reach);
                    facing=Mix(facing,back+left*.24f,reach);
                }
                // Follow each shoulder independently through the turn. Even when the
                // right hand crosses the spine of the book its elbow stays outside.
                var pole=Mix(outside*.72f+down-Elena.Front*.21f,outside*.93f+down*.24f+forward*.16f,setDown);
                if(i==1 && reach>0)
                {
                    var point=edge+up*.027f+forward*.019f;
                    arm.Contact(target,facing,palm,point,pole,reach*reach,action);
                }
                else arm.Hand(target,facing,palm,.19f+.26f*hold,action,elbowGuide:pole);
            }
        }

        void TableBusiness()
        {
            float bump=Pulse(17.66f,18.16f,18.28f,19.01f);
            float laugh=Pulse(16.55f,17.41f,18.92f,19.73f);
            Sonya.Bend(2* laugh,4*bump,-14*bump);
            Adam.Bend(3*laugh,-2*bump,7*bump);
            var gaze=new Vector3(.01f,.858f,1.016f);
            float recall=Pulse(49.76f,51.57f,55.25f,57.4f);
            float admit=Pulse(81.88f,83.32f,86.84f,90.13f);
            float edge=Pulse(104.55f,106.45f,123.05f,125.85f);
            float glance=Pulse(113.8f,115.43f,117.89f,119.18f);
            float retreat=Pulse(67.78f,71.25f,76.32f,78.16f);
            Adam.Bend(7*recall-4*admit+5*edge-5*retreat,-9*admit-11*edge,2*retreat);
            Sonya.Bend(6*recall-3*glance,-11*glance+6*recall,4*glance);
            Viktor.Bend(4*Pulse(60,63,70,72)-6*glance,13*glance,-3*glance);
            Sonya.Look(gaze,3,recall);
            Sonya.Look(Viktor.Eye,2,glance);
            Sonya.Look(Adam.Eye,3,Pulse(83,84,89,91)+Pulse(135.4f,136.31f,141.9f,143.5f));
            Adam.Look(Elena.Eye,-4,admit);
            Adam.Look(Viktor.Eye,2,edge);
            Viktor.Look(Elena.Eye,3,Pulse(64.42f,65.6f,68.35f,69.26f)+Pulse(155.6f,157.52f,161.68f,163.31f));
            float offer=Pulse(50.14f,51.18f,52.92f,54.1f);
            Sonya.Left.Hand(new(-.711f,.912f,1.227f),right+back*.56f,down,.21f,offer);
            float uncertain=Pulse(142.14f,143.93f,150.57f,152.13f);
            Sonya.Left.Hand(Sonya.Shoulder+Sonya.Front*.189f-up*.16f,-Sonya.Side+up*.31f,-Sonya.Front,.34f,uncertain);
            float sigh=Pulse(154.67f,155.49f,157.49f,158.67f);
            Elena.Right.Hand(Elena.Shoulder+Elena.Front*.256f-up*.152f+Elena.Side*.123f,back+up*.21f,up,.23f,sigh);
            if(seconds<10)
            {
                float pour=Pulse(.8f,3.8f,5.74f,7.36f);
                float turn=Pulse(3.55f,4.2f,5.35f,6.17f);
                bottle.SetPositionAndRotation(Mix(bottleRest,new(1.59f,1.038f,1.321f),pour),
                    Quaternion.Euler(0,0,94f*turn)*bottleRotation);
                var hold=bottle.position+bottle.up*.129f+forward*.064f;
                Viktor.Left.Hand(hold+right*.022f,bottle.up*.35f+left,back,.71f,Pulse(.24f,1.36f,7.18f,8.48f));
                Viktor.Look(Cup.position,0,1-F(5.43f,6.46f));
                Elena.Right.Hand(new(.238f,.91f,1.237f),left+back*.36f,down,.23f,Pulse(1,3.1f,4.54f,5.69f));
            }
            else if(seconds<30)bottle.SetPositionAndRotation(bottleRest,bottleRotation);
            if(seconds<30)
            {
                Toast(0,Viktor,Cup,new(1.272f,.812f,1.273f),19.71f,25.92f);
                Toast(1,Elena,glasses[0],new(.868f,.812f,1.298f),21.39f,26.4f);
                Toast(2,Sonya,glasses[1],new(-.876f,.812f,1.278f),21.68f,26.96f);
                Toast(3,Adam,glasses[2],new(-.369f,.812f,1.309f),22.28f,27.23f);
                float greet=Pulse(19.72f,21.32f,26.31f,28.27f);
                Adam.Look(Viktor.Eye,2,greet);
                Sonya.Look(Adam.Eye,4,greet);
                Elena.Look(Adam.Eye,-3,greet);
            }
            Elena.Bend(5*Pulse(63,66,69,72),0,0);
            AlbumHands();
            float response=Pulse(73.77f,74.62f,83.33f,84.6f)+Pulse(143.7f,144.92f,151.76f,153.6f);
            Sonya.Bend(7*response,8*response,-4*response);
            Sonya.Look(Elena.Eye,-4,response);
            Elena.Look(Sonya.Eye,3,response);
            Adam.Look(Elena.Eye,-3, Pulse(77.9f,79,89,90.16f)+Pulse(129.4f,130.23f,144.41f,145.78f));
            Viktor.Look(Sonya.Eye,3,Pulse(114.53f,115.36f,118.84f,120.23f));
            float defend=Pulse(129.39f,131.24f,133.7f,136.02f)+Pulse(139.22f,140.74f,142.02f,143.84f);
            Elena.Left.Hand(Elena.Left.A.position+new Vector3(.096f,-.2f,-.365f),left*.52f+back,up,.21f,defend);
            float withdraw=Pulse(136.23f,138.3f,157.34f,162.92f);
            Adam.Bend(9*withdraw,-4*withdraw,1.3f*withdraw);
            Adam.Look(gaze,-7,withdraw);
            Adam.Left.Hand(Adam.Hips.position+new Vector3(.086f,.11f,-.247f),back,down,.36f,withdraw);
        }

        void Toast(int id,AlbumRig actor,Transform glass,Vector3 start,float grab,float release)
        {
            float hold=Pulse(grab,grab+.81f,release+1.06f,release+1.86f);
            float upstroke=Pulse(grab+.76f,grab+1.73f,release,release+1.09f);
            bool leftHand=id==3 || id==2;
            var arm=leftHand?actor.Left:actor.Right;
            var side=actor.Side*(leftHand?-1:1);
            float settle=Pulse(grab+1.79f,grab+2.35f,release-.25f,release+.29f);
            Vector3 raise=arm.A.position+actor.Front*(.349f+.029f*settle)+side*(id==0?.084f:.021f)
                +up*((id==0?.016f:-.018f)-.025f*settle);
            glass.position=Mix(start,raise,upstroke);
            glass.rotation=Quaternion.AngleAxis(upstroke*(id==0?-9:5),actor.Front);
            arm.Hand(glass.position+up*.057f-actor.Front*.077f+side*.051f,actor.Front-side*.31f+down*.17f,-side,1.12f,hold);
            var grip=Mix(arm.End.position,arm.Knuckles,.93f)-side*.033f-up*.047f;
            glass.position=Mix(glass.position,grip,upstroke);
        }

        void Farewell()
        {
            float arrive=E(70,73.43f);
            float hug=Pulse(240.95f,242.68f,245.21f,246.89f);
            float stay=Beat(72.76f,74.62f,77.04f,78.03f);
            float leave=E(80.57f,82.01f);
            float check=Beat(77.29f,78.29f,78.86f,79.48f);
            float turn=E(71.5f,73.42f);
            Vector3 a=new(8.91f-.061f*hug,.843f-.019f*hug,-.062f-.032f*hug);
            Hall.Place(a,93-167*turn-12*hug);
            Hall.Bend(7*stay+13*hug,12*turn-11*hug,2*stay-7*hug);
            Vector3 s=new(6.34f+1.93f*arrive-.76f*leave+.33f*hug,.846f,.113f-.04f*hug);
            Guest.Place(s,100-101*check-176*leave);
            Guest.Bend(5*stay+10*hug+Mathf.Sin(seconds*1.6f),-12*check,-4*stay+9*hug);
            float falter=Pulse(224.43f,225.72f,230.3f,232.42f);
            float lower=Pulse(226.2f,227.68f,230.7f,232.09f);
            Guest.Bend(5*falter,3*falter,-3*falter);
            Hall.Bend(6*lower,-4*lower,3*lower);
            Guest.Look(Hall.Eye,-6*stay,1-Mathf.Max(check,leave));
            Guest.Look(new Vector3(6,1.31f,.68f),4,Mathf.Max(check,leave));
            Hall.Look(a+Hall.Front+up*.64f,-4*stay);
            Hall.Look(Guest.Eye,-4*stay,Pulse(218.27f,220.12f,247.21f,248.78f));
            Hall.Look(s+up*.28f,-5,lower);
            Guest.Look(a+right*.29f+up*.55f+forward*.25f,-11,hug);
            Hall.Look(s+left*.54f+up*.42f+back*.32f,9,hug);
            for(int i=0;i<2;i++)
            {
                float phase=E(70+i*.45f,70.54f+i*.45f)+E(71.08f+i*.46f,71.62f+i*.46f)+E(72.16f+i*.43f,72.88f+i*.43f);
                float exit=E(80.59f+i*.45f,81.29f+i*.45f);
                Vector3 step=new(6.37f+.635f*phase-.79f*exit+(i==0?.24f:.365f)*hug,.08f+.065f*Mathf.Abs(Mathf.Sin(Mathf.PI*(phase+exit))),.237f-i*.215f);
                (i==0?Guest.LeftLeg:Guest.RightLeg).Foot(step,Guest.Front);
                (i==0?Hall.LeftLeg:Hall.RightLeg).Foot(a-up*.711f+Hall.Side*(i==0?-.148f:.148f),Hall.Front);
            }
            Guest.Right.Hand(Guest.Right.A.position+Guest.Side*.087f+Guest.Front*(.058f+.095f*Mathf.Sin(7*t)*(1-arrive))-
                up*(.428f-.048f*check),down+Guest.Front*.34f,-Guest.Side,1);
            Bag.SetPositionAndRotation(Guest.Right.End.position+down*.292f+Guest.Front*.03f,
                Quaternion.LookRotation(Guest.Side)*Quaternion.Euler(0,0,9*(1-arrive)*Mathf.Sin(t*7)+11*leave));
            float reach=Beat(74.04f,75.61f,76.52f,77.68f);
            Guest.Left.Hand(Mix(Guest.Left.A.position+Guest.Front*.12f-Guest.Side*.055f-up*.42f,
                Hall.Right.A.position+left*.158f-up*.092f,reach),Mix(down,right+up*.28f,reach),Guest.Side,.26f);
            Hall.Right.Hand(Hall.Right.A.position+Hall.Side*.073f+Hall.Front*.17f-up*(.475f-.23f*stay),
                Hall.Front*stay+down*(1-stay),-Hall.Side);
            Guest.Left.Hand(Hall.Shoulder+right*.094f+forward*.16f+down*.026f,back,-right,.25f,hug);
            float answer=Pulse(241.98f,243.53f,245.48f,246.62f);
            Hall.Left.Hand(Guest.Shoulder+left*.115f+back*.13f+down*.081f,forward+up*.24f,right,0,answer);
            Hall.Right.Hand(Guest.Shoulder+left*.061f+forward*.155f+down*.216f,back,right,.12f,answer);
        }

        float HeadsetLift()=>E(105.08f,105.77f)-E(112.04f,113.32f);

        void Bedroom()
        {
            if(t<97.17f)return;
            float take=Pulse(268.7f,270.55f,283.1f,284.04f);
            float fold=Pulse(268.3f,270.61f,283.77f,285.03f);
            float wait=Pulse(263.8f,265.12f,268.65f,269.94f);
            if(t<105.09f)
            {
                Room.Bend(5*fold+8*wait,0,-2*fold);
                Room.Look(Room.Hips.position+Room.Front*.7f+up*.02f,-3,wait);
                var hold=Mix(new(11.04f,.59f,-.802f),new(11.218f,.817f,-.444f),take);
                Messages.SetPositionAndRotation(hold,Quaternion.LookRotation(new(.07f,-.78f,1),up));
                Room.Left.Hand(hold-Messages.up*.095f-Messages.right*.096f+Messages.forward*.022f,Messages.up,Messages.right,0,take);
                float tap=Beat(99.15f,99.48f,103.62f,104.11f);
                Vector3 press=hold-Messages.up*(.059f+.008f*Mathf.Sin(11*t))-Messages.forward*(.025f+.009f*Mathf.Cos(24*t));
                Room.Right.Hand(press+Messages.right*.141f-Messages.up*.047f,-Messages.right+Messages.up*.22f,Messages.forward,0,tap);
                Room.Look(hold,-4*fold,.78f*take);
            }
            if(t>104.37f && t<114.65f)
            {
                float lift=HeadsetLift();
                AlbumPortrait.Wear(roomPhones,Room,lift);
                float control=E(104.37f,104.95f);
                PlaceHand(Room.Left,-1,Beat(104.39f,105.06f,105.87f,106.89f)+Beat(110.85f,111.94f,113.36f,114.32f));
                PlaceHand(Room.Right,1,Pulse(294.79f,295.78f,296.43f,297.35f)+Beat(104.48f,105.1f,105.93f,106.98f)+Beat(110.93f,111.97f,113.39f,114.18f));

                void PlaceHand(AlbumRig.Limb arm,int side,float contact)
                {
                    var capsule=AlbumPortrait.Cup(roomPhones,side);
                    Vector3 lateral=Room.Side*side;
                    Vector3 lap=Room.Hips.position+lateral*.15f+up*.112f+Room.Front*.351f;
                    Vector3 outside=capsule.right*side;
                    Vector3 grip=capsule.position+outside*.041f+capsule.forward*.012f+lateral*(.025f*(1-lift));
                    float swing=Mathf.Sin(Mathf.PI*contact);
                    Vector3 wrist=Mix(lap,grip-up*.074f+Room.Front*.03f,contact)+(Room.Front*.143f+lateral*.049f)*swing;
                    Vector3 fingers=Mix(Room.Front-lateral*.41f-up*.19f,up-Room.Front*.35f,contact);
                    Vector3 guide=lateral*.73f-up*.89f+Room.Front*Mathf.Lerp(-.69f,1.24f,contact);
                    arm.Contact(wrist,fingers,-Mix(lateral,outside,contact*.6f),grip,guide,contact*contact,control);
                }
            }
            if(t<114.65f)return;
            if(seconds<365.5f)
            {
                float foldIn=Pulse(330.74f,334.28f,347.76f,349.07f);
                float tension=Pulse(317.22f,317.72f,319.36f,321.3f)+Pulse(347.88f,348.31f,349.16f,351.47f);
                float rise=F(360.82f,365.5f);
                Room.Bend(12*foldIn-7*tension+1.52f*Mathf.Sin(seconds*2.35f),4*foldIn,-4*tension);
                Room.Look(new(9.73f,1.31f-1.6f*foldIn,-.45f),-6*foldIn,.87f*F(303.5f,305.8f));
                foreach(var arm in new[]{Room.Left,Room.Right})
                {
                    float sign=arm==Room.Left?-1:1;
                    var lap=Room.Hips.position+Room.Side*sign*(.15f+.035f*tension)+Room.Front*.351f+up*(.112f+.065f*tension);
                    arm.Hand(lap,Room.Front-Room.Side*.41f*sign-up*.19f,-Room.Side*sign,.28f,1-rise);
                }
                float rub=Pulse(325.27f,326.33f,330.63f,332.33f);
                var cheek=Room.Head.position+Room.Side*.145f+Room.Front*.077f;
                Room.Right.Hand(cheek-up*(.131f+.042f*F(326.74f,330.61f)),up,-Room.Side,.09f,rub,true);
                return;
            }
            float recoil=Beat(123.92f,124.5f,125.06f,126.6f)+E(138.39f,142.26f);
            float cover=F(381.85f,383.86f);
            float relax=1-F(386.42f,387.39f);
            Room.Bend((-6*recoil+13*cover)*relax,5*recoil*relax,3*recoil*relax);
            Room.Look(new(9.73f,1.53f-.51f*Beat(124.34f,125.4f,136.2f,138.66f),-.45f),-5*recoil,.71f*relax);
            Vector3 ears=Room.Head.position+Room.Head.up*(-.04f)+Room.Front*.078f;
            float brace=F(378.8f,380.4f)*relax;
            for(int side=-1;side<=1;side+=2)
            {
                var arm=side<0?Room.Left:Room.Right;
                var lateral=Room.Side*side;
                float reach=side<0?F(381.68f,383.54f):cover;
                var start=arm.A.position+lateral*.09f-up*.42f+Room.Front*.18f;
                var point=Mix(start,ears+lateral*.125f,reach)
                    +Mathf.Sin(reach*Mathf.PI)*(Room.Front*.23f+lateral*.09f);
                arm.Hand(point,Mix(Room.Front-up*.62f,up-Room.Front*.25f,reach),-lateral,.12f,brace,true);
            }
        }
    }
}
