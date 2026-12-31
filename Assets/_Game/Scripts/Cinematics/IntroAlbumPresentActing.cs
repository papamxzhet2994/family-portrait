using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        internal readonly AlbumRig Adam, Sonya, Elena, Viktor, Hall, Guest, Room;
        internal readonly Transform Phone, Cup, Bag, Messages;
        readonly Transform[] chairs;
        readonly AlbumRig[] performers;
        readonly IntroAlbumFilm.Cue[] cues;
        readonly AlbumGazeAtlas gazeAtlas=new();
        internal AlbumGazeAtlas Gaze=>gazeAtlas;
        readonly Camera sensor;
        readonly Light tableFill,hallFill,roomFill;
        readonly Transform dinnerPhones, hallPhones, roomPhones;
        readonly Transform parent;
        readonly AlbumCutSet book;
        readonly Transform[] glasses;
        readonly Vector3 sonyaGlassRest;
        readonly Transform napkin;
        readonly Quaternion napkinRest;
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

        internal IntroAlbumPresentActing(Transform parent,Transform[] nodes,IntroAlbumHeroProps props,Transform messages,
            AlbumCutSet set,IntroAlbumFilm.Cue[] cues)
        {
            this.cues=cues;
            this.parent=parent;
            book=set;
            Transform Node(string name)=>nodes.First(x=>x.name==name);
            foreach(var label in new[]{"Герой · за столом","Герой · спальня","Герой · коридор"})
                AlbumPortrait.Fit(Node(label));
            Adam=new AlbumRig(Node("Герой · за столом"));
            Room=new AlbumRig(Node("Герой · спальня"));
            Hall=new AlbumRig(Node("Герой · коридор"));
            AlbumRig Relative(string name)
            {
                var visual=Node(name+" · visual");
                // FamilyAppearance has already bound the Timeline clip. Only the
                // album should apply speech and arm corrections after a seek.
                if(visual.parent.TryGetComponent<Characters.FamilyAppearance>(out var appearance))
                    appearance.enabled=false;
                return new AlbumRig(visual);
            }
            Sonya=Relative("Sonya");
            Elena=Relative("Elena");
            Viktor=Relative("Viktor");
            var guest=Object.Instantiate(Resources.Load<GameObject>("FamilyAlbumCut/Portrait/SonyaPortrait"),parent,false);
            guest.name="Sonya • hallway farewell";
            Guest=new AlbumRig(AlignHallGuest(guest.transform,parent));
            hallLeftFootFrame=NeutralHallFoot(Guest,Guest.LeftLeg);
            hallRightFootFrame=NeutralHallFoot(Guest,Guest.RightLeg);
            hallGuestModel=guest.transform;
            hallMotion=Resources.Load<AnimationClip>("FamilyAlbumCut/Portrait/SonyaHallwayWalk");
            if(!hallMotion)throw new System.InvalidOperationException("Missing verified full-body Sonya motion clip");
            var hallBones=guest.GetComponentsInChildren<Transform>(true);
            hallMotionRoot=hallBones.Single(b=>b.name=="Root");
            hallMotionJoints=hallBones.Where(b=>b==hallMotionRoot||b.IsChildOf(hallMotionRoot)).ToArray();
            hallSettlePose=new Quaternion[hallMotionJoints.Length];
            hallLastStep=new Quaternion[hallMotionJoints.Length];
            hallGripMiddle=hallBones.Single(b=>b.name=="RightHandMiddle1");
            hallGripRing=hallBones.Single(b=>b.name=="RightHandRing1");
            performers=new[]{Adam,Sonya,Elena,Viktor,Hall,Guest,Room};
            chairs=Enumerable.Range(1,4).Select(i=>Node("Walnut dining chair · "+i)).ToArray();
            napkin=nodes.Where(n=>n.name=="Folded paper napkin" && n.parent && n.parent.name=="Birthday table")
                .OrderBy(n=>Distance(n.position,new(.58f,.825f,1.206f))).First();
            napkinRest=napkin.rotation;
            foreach(var item in nodes)
            {
                if(!item.parent || item.parent.name!="Birthday table" || Mathf.Abs(item.position.z-1.09f)>.155f)continue;
                if(item.position.x<.28f || item.position.x>.729f)continue;
                if(item.name=="Chipped plate" || item.name.StartsWith("Place setting") ||
                   item.name.StartsWith("Cutlery"))
                    item.position+=right*.223f;
            }
            Phone=props.Spawn("SonyaPhone");
            Phone.name="Adam's recording";
            Display(Phone);
            Bag=props.Spawn("TravelBag");
            Cup=props.Spawn("Tumbler");
            glasses=Enumerable.Range(0,3).Select(i=>Object.Instantiate(Cup,parent,false)).ToArray();
            // Sonya's old X=-.876 put the glass past the wooden edge, on the
            // air beyond the draped cloth. Use the actual imported tabletop
            // envelope (the flat supported area, not the overhanging fabric),
            // and the real crystal base rather than guessing its root pivot.
            var tabletop=Node("Solid walnut tabletop").GetComponent<Renderer>().bounds;
            var cloth=Node("Table cloth").GetComponent<Renderer>().bounds;
            var sonyaGlass=glasses[1];
            sonyaGlass.SetPositionAndRotation(new Vector3(tabletop.min.x+.115f,cloth.max.y,
                tabletop.max.z-.105f),Quaternion.identity);
            var crystal=sonyaGlass.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("Crystal__"));
            // The authored cloth has a few millimetres of weave undulation.
            // Its supported near corner sits slightly below the highest ripple.
            sonyaGlass.position+=up*(cloth.max.y-.0028f-crystal.bounds.min.y);
            sonyaGlassRest=sonyaGlass.position;
            var tea=Cup.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("Tea__"));
            liquid=new GameObject("Viktor's tea level").transform;
            liquid.SetParent(Cup,false);
            liquid.localPosition=up*(.01f/Cup.lossyScale.y);
            tea.transform.SetParent(liquid,true);
            drinks=glasses.Append(Cup).Select(g=>new AlbumDrinkSurface(g)).ToArray();
            stream=GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            stream.name="Pour into tumbler";
            stream.SetParent(parent,false);
            var collider=stream.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            stream.GetComponent<MeshRenderer>().sharedMaterial=tea.sharedMaterial;
            stream.gameObject.SetActive(false);
            bottle=nodes.Where(n=>n.name=="Empty glass bottle").OrderBy(n=>Vector3.Distance(n.position,new(1.62f,.819f,.89f))).First();
            // Bring the bottle on the far edge of the shared table within a seated reach.
            bottleRest=new Vector3(1.662f,.812f,1.228f);
            bottleRotation=bottle.rotation;
            adamBody=Adam.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Body");
            smile=adamBody.sharedMesh.GetBlendShapeIndex("Photo Smile");
            sensor=Node("Rear camera optical centre").GetComponent<Camera>();
            Node("Old table lamp").position=new Vector3(-.72f,.83f,.354f);
            Messages=messages;
            BuildKeyboard(messages.Find("Phone screen"));
            var shell=props.Spawn("SonyaPhone",messages);
            shell.localRotation=Quaternion.Euler(0,180,0);
            shell.localScale=new Vector3(171f,158f,67f);
            messages.Find("Phone screen").localPosition=back*.0074f;
            foreach(Transform piece in messages)
                if(piece!=shell && piece.name!="Phone screen")piece.gameObject.SetActive(false);
            AlbumPortrait.Style(Elena.Root);
            AlbumPortrait.Style(Sonya.Root);
            AlbumPortrait.Style(Guest.Root);
            gazeAtlas.PrepareEyes(Elena.Root);
            gazeAtlas.PrepareEyes(Viktor.Root);
            gazeAtlas.PrepareEyes(Sonya.Root);
            gazeAtlas.PrepareEyes(Guest.Root);
            dinnerPhones=AlbumPortrait.Headset(Adam,props);
            hallPhones=AlbumPortrait.Headset(Hall,props);
            roomPhones=AlbumPortrait.Headset(Room,props);
            tableFill=Fill("Window return",new Vector3(-.3f,1.92f,1.06f),new Color(1,.71f,.49f),.57f,3.8f);
            hallFill=Fill("Blue hall practical",new Vector3(8.47f,1.99f,-.58f),new Color(.41f,.68f,1),1.48f,3.4f);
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

        internal void Dispose()
        {
            gazeAtlas.Dispose();
            foreach(var drink in drinks)drink.Dispose();
        }

        internal void Apply(float time,int memory,string who,float level,float clock,float age,float duration,string lastSpeaker,float lastLevel,
            AdamSpeechShapes.Pose speech,AdamSpeechShapes.Pose tail)
        {
            t=time;seconds=clock;
            if(smile>=0)
                adamBody.SetBlendShapeWeight(smile,55*Pulse(207.78f,208.03f,208.04f,208.15f));
            foreach(var glass in glasses)glass.gameObject.SetActive(time<70);
            tableFill.enabled=t<70 && memory==0;
            hallFill.enabled=t>=70 && t<82;
            float arrival=E(154.34f,157.9f);
            roomFill.enabled=(t>=94 && t<146.4f && memory==0) || arrival>0;
            roomFill.intensity=t<154 ? .43f : arrival*2.35f;
            roomFill.color=Color.Lerp(new(.76f,.79f,1),new(1,.74f,.52f),arrival);
            Guest.Root.gameObject.SetActive(hallFill.enabled);
            Bag.gameObject.SetActive(hallFill.enabled);
            Phone.gameObject.SetActive(seconds>=9.8f && seconds<21.95f);
            Cup.gameObject.SetActive(t<70);
            stream.gameObject.SetActive(memory==0 && seconds>=3.88f && seconds<5.64f);
            if(memory!=0)return;
            float Voice(string role)=>who==role?level:lastSpeaker==role?lastLevel:0;
            AdamSpeechShapes.Pose Lips(string role)=>who==role?speech:lastSpeaker==role?tail:default;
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
                Adam.Face(seconds,2.6f,Voice("Адам"),208.65f,.41f*strain+.27f*Pulse(180,188,202,207),speech:Lips("Адам"));
                Sonya.Face(seconds,.29f,Voice("Соня"),208.94f,speech:Lips("Соня"));
                Elena.Face(seconds,1.42f,Voice("Елена"),208.4f,speech:Lips("Елена"));
                Viktor.Face(seconds,3.21f,Voice("Виктор"),208.75f,speech:Lips("Виктор"));
                Dinner();
                DinnerReactions();
                if(seconds>=19 && seconds<32)FamilyToast();
                AlbumPortrait.Wear(dinnerPhones,Adam,0);
                Adam.FinishPose(gazeAtlas);
                Sonya.FinishPose();
                FinishSonyaPhotoGesture();
                Elena.FinishPose();
                Viktor.FinishPose();
                FinishPortraitHands();
            }
            else if(t<82)
            {
                if(t>=70+HallWalkDuration)Act(Guest,"Соня",2.76f,.83f);
                Act(Hall,"Адам",.17f,.58f);
                Guest.Face(seconds,1.1f,Voice("Соня"),237.61f,speech:Lips("Соня"));
                Hall.Face(seconds,.15f,Voice("Адам"),228.32f,.38f*Pulse(224,228,245,248),speech:Lips("Адам"));
                Farewell();
                HallReactions();
                AlbumPortrait.Wear(hallPhones,Hall,0);
                Hall.FinishPose(gazeAtlas);
                Guest.FinishPose();
                float relax=Pulse(232.37f,234.32f,241.89f,242.57f)+F(245.51f,246.31f);
                Hall.Left.RelaxFingers(.82f*relax);
                Hall.Right.RelaxFingers(.87f*relax);
                Guest.Left.RelaxFingers(.83f*relax);
                PlaceHallBag(t-70f);
            }
            else if(t<147.4f)
            {
                if(seconds<384.75f)Act(Room,"Адам",1.14f,.79f);
                float impact=F(AlbumStory.Scream,385.17f)*(1-F(385.27f,386.34f));
                float recover=F(385.32f,385.54f)*(1-F(386.2f,387.12f));
                Room.Face(seconds,.4f,Voice("Адам")*(1-F(384.86f,384.98f)),300.6f,
                    Pulse(289,292,302,304)+.47f*impact+.20f*recover,
                    Mathf.Max(Pulse(286.6f,287.3f,290.14f,290.57f),.78f*impact+.12f*recover),Lips("Адам"));
                // One jaw envelope instead of a max-strength face held until a hard reset.
                if(seconds>=AlbumStory.Scream)
                    Room.SetMouth(68f*impact+6f*recover);
                Bedroom();
                RoomReactions();
                Room.FinishPose(gazeAtlas);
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
            // The chair only moves under load, then the actor steps out.
            float push=E(from+.02f,from+.46f);
            float settle=E(from+.46f,from+.63f);
            float slide=chair switch {0=>.165f,1=>.099f,2=>.079f,_=>.169f};
            float swivel=chair switch {0=>-3f,1=>3f,2=>5f,_=>6f};
            var nudge=chair==1?left*.131f*push:zero;
            chairs[chair].SetPositionAndRotation(seat-front*(.026f+slide*push-.006f*settle)+nudge,
                Quaternion.Euler(0,yaw+180+swivel*push,0));
            Vector3 takeoff=seat+front*(chair==3?.115f:.20f);
            Vector3 p=Mix(start,takeoff+up*height,stand)-front*(slide*.62f*push*(1-stand));
            Vector3 end=finish+up*height;
            float sign=chair==3?-1:1;
            p=Mix(p,end,step)+new Vector3(.026f*Mathf.Sin(step*4*Mathf.PI),.016f*Mathf.Abs(Mathf.Sin(step*4*Mathf.PI)),chair==1?-.056f*arc:0);
            // Follow the table edge until clear of Elena's seat, then take
            // the last step back beside her, in the gap between the chairs.
            Vector3 AlongTable(float u)
            {
                var lane=Mix(takeoff,finish,Mathf.SmoothStep(0,1,Mathf.Min(1,u*1.35f)));
                lane.z=Mathf.Lerp(takeoff.z,finish.z,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,u)));
                return lane;
            }
            float walk=Mathf.InverseLerp(from+1.3f,to,t);
            if(chair==2 && walk>0)
                p=AlongTable(walk)+up*(height+.014f*Mathf.Abs(Mathf.Sin(4*Mathf.PI*walk)));
            r.Place(p,Mathf.Lerp(yaw,endYaw,turn));
            r.Bend(17*(weight-E(from+.68f,from+1.55f))+2*arc,0,sign*4*arc);
            float feet=chair==0?E(from-.48f,from+.27f):1;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Vector3 planted=seat+front*Mathf.Lerp(.377f,chair==3?.12f:.213f,weight)+Cross(up,front)*side*.118f;
                bool first=(i==0)==(finish.x>start.x);
                float phase=first?E(from+1.3f,Mathf.Lerp(from+1.3f,to,.60f)):E(Mathf.Lerp(from+1.3f,to,.4f),to);
                Vector3 target=finish+r.Side*side*(chair==3?.089f:.114f)+r.Front*side*.029f;
                Vector3 foot=Mix(planted,target,phase)+up*((chair==0?.132f:chair==2?.09f:.077f)+.078f*Mathf.Sin(phase*Mathf.PI));
                if(chair==2 && walk>0)
                {
                    // Plant each foot in turn on the way round the seat.
                    foot=planted+up*.09f;
                    for(int stride=i==1?0:1;stride<4;stride+=2)
                    {
                        float lift=Mathf.Clamp01(4*walk-stride);
                        var mark=stride>=2?target:AlongTable((stride+1.45f)/4)+left*side*.088f;
                        foot=Mix(foot,mark+up*.09f,Mathf.SmoothStep(0,1,lift))+up*(.059f*Mathf.Sin(lift*Mathf.PI));
                    }
                }
                var leg=i==0?r.LeftLeg:r.RightLeg;
                var heading=(r.Front+side*r.Side*.086f).normalized;
                if(chair==3)foot+=up*((AlbumHallWalk.FlatAnkle-.077f)*phase);
                leg.Foot(foot,heading,feet);
                if(chair==3)
                {
                    // The MakeHuman sneakers have their own calibrated flat
                    // frame. Keep the standing soles planted on the floor.
                    r.Keep(leg.End);
                    var flat=Quaternion.LookRotation(heading,up)*(i==0?hallLeftFootFrame:hallRightFootFrame);
                    leg.End.rotation=Quaternion.Slerp(leg.End.rotation,flat,phase);
                }
            }
        }

        void Dinner()
        {
            photoFingerWeight=0;
            float share=Pulse(10.21f,12.28f,19.14f,21.52f);
            float offer=Pulse(12.69f,14.54f,17.29f,19.15f);
            float lean=Beat(6.06f,7.66f,11.76f,13.41f);
            float family=E(59.3f,62.12f);
            float collar=Beat(59.34f,60.09f,61.29f,62.2f);
            float shelter=Beat(60.66f,62.5f,66.85f,68.9f);
            float release=E(65.61f,67.48f);
            float shift=E(67.37f,69.92f);
            Gather(Sonya,3,new(-1.06f,.55f,1.648f),new(-1.013f,0,1.650f),54.15f,57.29f,132,155,AlbumHallWalk.NeutralPelvis);
            Gather(Elena,1,new(.55f,.55f,1.808f),new(.078f,0,1.763f),52.76f,56.48f,177,200,.856f);
            Gather(Viktor,2,new(1.51f,.568f,1.805f),new(.814f,0,1.949f),55.62f,60.24f,170,203,.909f);
            Gather(Adam,0,new(-.43f,.552f,1.829f),new(-.436f,0,1.737f),57.31f,59.42f,180,167,.844f);
            Sonya.PhotoStance(E(56.4f,58.8f),Adam.Hips.position);
            if(seconds>37.86f && seconds<46.99f)FetchAlbum();
            float twist=Beat(33.9f,35.85f,45.05f,46.6f);
            Adam.Bend(.97f*Mathf.Sin(1.47f*seconds)+6*offer+7*twist+9*shift,-13*twist+12*offer+14*shift,2*offer);
            Sonya.Bend(14*lean+2*shelter+1.5f*Mathf.Sin(seconds*1.63f),-7*lean+2*shelter,4*lean);
            Elena.Bend(11*collar+3*release+1.3f*Mathf.Sin(seconds*1.82f),-15*collar,-6*collar);
            float avoid=Beat(36.4f,37.88f,48.91f,50.57f);
            Viktor.Bend(11*avoid+4*family+Mathf.Sin(seconds*1.26f),-9*avoid,2*avoid);
            if(seconds>16f && seconds<20f)ShoulderNudge();
            if(seconds>24.46f && seconds<27.28f)
            {
                float offerGlass=Pulse(24.46f,25.71f,26.02f,27.28f);
                Sonya.ShiftInSeat(new Vector3(.057f,-.004f,-.018f)*offerGlass);
                Sonya.Bend(7*offerGlass,4*offerGlass,4*offerGlass);
            }
            PortraitBalance();
            var aim=new Vector3(-.104f,1.345f,1.726f);
            sensor.transform.rotation=Quaternion.LookRotation(aim-sensor.transform.position);
            sensor.fieldOfView=51;
            var lens=sensor.transform.position+up*.053f;
            Vector3 album=new(-.045f,.84f,1.018f);
            Vector3 phoneGoal=RecordingPose(share,offer);
            float ask=Beat(33.47f,34.4f,46.22f,47.41f);
            Adam.Look(Sonya.Eye,3*share-5*twist+5*release);
            Adam.Look(Viktor.Eye,-3,Pulse(2.1f,3.4f,8.52f,10.03f));
            Adam.Look(phoneGoal,3,Pulse(9.4f,11.36f,17.05f,18.43f));
            Adam.Look(album,-2,F(18.64f,20.23f));
            Adam.Look(Viktor.Eye,-5*twist,ask);
            Adam.Look(Elena.Eye,4,Beat(51.5f,52.73f,55.55f,56.6f));
            Adam.Look(lens,1,E(62.65f,64.68f)-release);
            Sonya.Look(Mix(Mix(Mix(Mix(Adam.Pupils,Viktor.Eye,Beat(36.58f,37.58f,44.9f,45.55f)),phoneGoal,lean),album,Beat(11.25f,12.61f,20.06f,21.5f)),lens,family-release),2*shelter,.96f);
            Elena.Look(Mix(Mix(Adam.Pupils,album,Beat(9.3f,11.53f,44.53f,46.14f)),lens,E(61.21f,62.54f)-.6f*release),-5*collar);
            PlaceTableProps();
            Viktor.Look(Mix(Mix(Adam.Pupils,Cup.position,avoid),lens,family-release),4*avoid);
            if(t<52.6f)
            {
                float seated=1-F(170.19f,171.97f);
                Sonya.Right.Hand(Sonya.Right.A.position+Sonya.Front*.246f+Sonya.Side*.058f-up*.349f,Sonya.Front,down,.39f,seated);
                Sonya.Left.Hand(Sonya.Left.A.position+Sonya.Front*.295f-Sonya.Side*.058f-up*.329f,Sonya.Front,down,.28f,seated);
                Viktor.Left.Hand(Viktor.Left.A.position+new Vector3(.045f,-.371f,-.261f),back,down,.27f,seated);
                Adam.Left.Hand(Adam.Left.A.position+new Vector3(.061f,-.445f,-.171f),down+back,right,0,seated);
                TableBusiness();
                HandleProps();
                return;
            }
            Sonya.Right.Hand(Sonya.Right.A.position+Sonya.Side*.082f+Sonya.Front*.121f-up*.414f,down,-Sonya.Side,.29f,E(55,56.5f));
            var seam=Adam.Left.A.position+new Vector3(.003f,-.064f,-.083f);
            seam+=up*.047f*Beat(60.13f,60.61f,60.78f,61.25f);
            if(collar>0)
                Elena.Right.Contact(seam+new Vector3(.086f,.005f,-.061f),left+up*.18f+forward*.43f,forward,
                    seam+new Vector3(.023f,.011f,-.012f),back+left*.075f+down*.84f,1,collar);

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
            PortraitHands();
            SonyaPhotoGesture(shelter);
        }

        // Elena stands, sidesteps the chair and lifts the closed book off the sideboard.
        void FetchAlbum()
        {
            float rise=Pulse(38.08f,39.36f,44.88f,46.24f);
            float face=Pulse(39.19f,40.78f,42.38f,44.19f);
            float bend=Pulse(40.61f,41.43f,41.74f,42.56f);
            float step=F(38.85f,40.78f)+F(43.06f,45.18f);
            float clear=Pulse(38.56f,40.22f,43.04f,45.11f);
            float turn=Pulse(39.62f,40.86f,43.04f,44.38f);
            var position=new Vector3(.55f+.412f*clear-.033f*face,.55f+.306f*rise+.012f*Mathf.Abs(Mathf.Sin(step*3*Mathf.PI)),
                1.808f+.303f*turn-.191f*rise);
            Elena.Place(position,177-171*face);
            // Short scrape under Elena's weight, then stationary until she sits.
            float scrape=Pulse(38.23f,38.86f,45.46f,46.19f);
            chairs[1].position+=(forward*.084f+left*.038f)*scrape;
            chairs[1].rotation=Quaternion.Euler(0,357+3*scrape,0);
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

        void ShoulderNudge()
        {
            // Lead with the near shoulder. The answering movement comes after
            // contact, with the feet left on their seated marks.
            float windup=Pulse(16.48f,17.13f,17.23f,17.74f);
            float nudge=Pulse(17.16f,17.91f,18.05f,18.88f);
            float recoil=Pulse(17.86f,18.34f,18.49f,19.53f);
            float laugh=Pulse(16.55f,17.41f,18.92f,19.73f);
            Sonya.ShiftInSeat(new Vector3(.109f,-.008f,.001f)*nudge+left*.013f*windup);
            Sonya.Bend(2*laugh+8*nudge-3*windup,11*nudge,12*nudge-5*windup);
            Adam.ShiftInSeat(new Vector3(.026f,-.007f,.004f)*recoil);
            Adam.Bend(3*laugh-5*recoil,-4*recoil,7*recoil-3*windup);
        }

        void SetNapkin()
        {
            // Start with the palm already on the linen. Slide and square it
            // alongside the fork before withdrawing over the edge of the table.
            float slide=F(.62f,2.77f);
            float square=F(1.86f,3.49f);
            var centre=Mix(new(.341f,.817f,1.303f),new(.398f,.817f,1.204f),slide);
            var rotation=Quaternion.AngleAxis(-13*(1-square),up);
            napkin.SetPositionAndRotation(centre,rotation*napkinRest);
            if(seconds>=9.3f)return;
            float lift=Pulse(3.82f,4.52f,5.23f,6.27f);
            float pull=F(4.37f,5.82f);
            float release=F(5.58f,6.57f);
            var target=centre+up*(.023f+.047f*lift)+rotation*(forward*.04f);
            target=Mix(target,new(.356f,.889f,1.549f),pull);
            var arm=Elena.Right;
            float lean=Pulse(-1,0,3.74f,5.8f)*(.52f+.48f*slide);
            Elena.Bend(8*lean,3*lean,-2*lean);
            Elena.Look(centre,-3,1-F(3.12f,4.31f));
            Elena.Look(Viktor.Pupils,3,Pulse(3.26f,4.78f,7.85f,9.3f));
            var along=rotation*(back+right*.13f);
            arm.Hand(Elena.Hips.position+new Vector3(-.176f,.10f,-.184f),back,down,.32f,1-F(7.7f,9.3f));
            arm.Grip(target,along,down,left*.74f+down*.35f+forward*.42f,1-release);
            arm.Digits.RestPortraitHand(along,down,1-release);
        }

        void TableBusiness()
        {
            float nudge=Pulse(16.38f,17.53f,18.5f,19.73f);
            Sonya.Left.Hand(Sonya.Hips.position+new Vector3(.202f,.097f,-.095f),
                right+back*.79f,down,.48f,nudge,elbowGuide:forward+down*.55f);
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
            Sonya.Look(Adam.Pupils,3,Pulse(83,84,89,91)+Pulse(135.4f,136.31f,141.9f,143.5f));
            Adam.Look(Elena.Eye,-4,admit);
            Adam.Look(Viktor.Eye,2,edge);
            Viktor.Look(Elena.Eye,3,Pulse(64.42f,65.6f,68.35f,69.26f)+Pulse(155.6f,157.52f,161.68f,163.31f));
            if(seconds>156.7f && seconds<172f)BreakOffArgument();
            float offer=Pulse(50.14f,51.18f,52.92f,54.1f);
            Sonya.Left.Hand(new(-.711f,.912f,1.227f),right+back*.56f,down,.21f,offer);
            float uncertain=Pulse(142.14f,143.93f,150.57f,152.13f);
            Sonya.Left.Hand(Sonya.Shoulder+Sonya.Front*.189f-up*.16f,-Sonya.Side+up*.31f,-Sonya.Front,.34f,uncertain);
            float sigh=Pulse(154.67f,155.49f,157.49f,158.67f);
            Elena.Right.Hand(Elena.Shoulder+Elena.Front*.256f-up*.152f+Elena.Side*.123f,back+up*.21f,up,.23f,sigh);
            if(seconds<10)Viktor.Look(Cup.position,0,1-F(5.43f,6.46f));
            SetNapkin();
            if(seconds<30)
            {
                float greet=Pulse(19.72f,21.32f,26.31f,28.27f);
                Adam.Look(Viktor.Eye,2,greet);
                Sonya.Look(Adam.Pupils,4,greet);
                Elena.Look(Adam.Pupils,-3,greet);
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

        void BreakOffArgument()
        {
            float stop=Pulse(156.74f,157.92f,158.79f,160.31f);
            float appeal=Pulse(159.08f,160.33f,161.14f,162.56f);
            float release=Pulse(160.55f,161.74f,162.83f,164.76f);
            // The hand starts to interrupt, opens towards Elena, then falls
            // short of the glass as the weight settles back into the chair.
            Viktor.Bend(3*stop+6*appeal,9*stop+12*appeal,2*appeal);
            var wrist=Viktor.Right.A.position+new Vector3(-.191f-.077f*appeal,.011f-.092f*appeal,-.228f);
            Viktor.Right.Hand(wrist,up*(1-.83f*appeal)+left*(.41f+.59f*appeal),
                left+back*.36f+up*appeal,.06f+.055f*appeal,
                Pulse(156.91f,157.94f,160.92f,162.41f),elbowGuide:down+back*.36f);
            Elena.Bend(-4*stop+5*release,-9*stop-6*appeal,2*release);
            float fold=Pulse(164.85f,166.37f,169.28f,171.51f);
            float lean=Pulse(166.77f,168.61f,169.32f,171.09f);
            Adam.ShiftInSeat((down*.012f+back*.016f)*fold);
            Adam.Bend(6*fold,8*lean,-2*fold);
            Sonya.Bend(4*lean,-5*lean,4*lean);
            Viktor.Bend(5*fold,-7*fold,2*fold);
            Elena.Bend(-4*Pulse(169.44f,170.63f,170.85f,171.99f),0,0);
        }

        void Farewell()
        {
            bool walking=t<HallWalkDuration+70f;
            float hug=Pulse(240.95f,242.68f,245.21f,246.89f);
            float stay=Beat(72.76f,74.62f,77.04f,78.03f);
            float check=Pulse(233.72f,235.04f,236.02f,237.13f);
            float leave=F(246.73f,247.97f);
            float follow=Pulse(246.27f,247.48f,247.83f,248.77f);
            float settle=F(247.82f,248.72f);
            float turn=E(71.5f,73.42f);
            Vector3 a=new(8.91f-.061f*hug,.843f-.019f*hug,-.062f-.032f*hug);
            Hall.Place(a,93-167*turn-12*hug);
            Hall.Bend(7*stay+13*hug+5*follow+2*settle,12*turn-11*hug-7*follow,2*stay-7*hug+2*follow);
            for(int i=0;i<2;i++)
                (i==0?Hall.LeftLeg:Hall.RightLeg).Foot(a-up*.711f+Hall.Side*(i==0?-.148f:.148f),Hall.Front);
            Hall.Look(a+Hall.Front+up*.64f,-4*stay);
            float tuck=Pulse(241.11f,241.65f,242.44f,243.37f)+Pulse(245.23f,245.71f,246.54f,247.33f);
            Hall.Right.Hand(Hall.Right.A.position+Hall.Side*.073f+Hall.Front*(.17f-.125f*tuck)-up*(.475f-.23f*stay),
                Hall.Front*stay+down*(1-stay),-Hall.Side,.43f-.24f*stay);
            if(walking)
            {
                // Full original Blender animation: both steps, weight, fingers,
                // shoulders and torso are one continuous authored action.
                SampleFullHallMotion(t-70f);
                Hall.Look(Guest.Eye,-4*stay,Pulse(218.27f,220.12f,247.21f,248.78f));
                return;
            }
            var s=HallPelvis(hug,check);
            Guest.Place(s,100-63*check-176*leave);
            float call=Pulse(233.54f,234.74f,236.11f,237.01f);
            float pivot=Pulse(246.68f,247.19f,247.32f,247.99f);
            float ask=Pulse(236.66f,237.69f,238.86f,240.27f);
            Guest.Bend(5*stay+10*hug+Mathf.Sin(seconds*1.6f)+5*ask+4*leave,
                -34*call-20*pivot,-4*stay+9*hug+3*call-4*ask);
            float falter=Pulse(224.43f,225.72f,230.3f,232.42f);
            float lower=Pulse(226.2f,227.68f,230.7f,232.09f);
            Guest.Bend(5*falter,3*falter,-3*falter);
            Hall.Bend(6*lower,-4*lower,3*lower);
            Guest.Look(Hall.Pupils,-6*stay+4*ask);
            Guest.Look(new Vector3(6,1.47f,.68f),3,call+F(246.94f,247.53f));
            Hall.Look(Guest.Eye,-4*stay+3*follow,F(218.27f,220.12f));
            Hall.Look(s+up*.28f,-5,lower);
            Guest.Look(a+right*.29f+up*.55f+forward*.25f,-11,hug);
            Hall.Look(s+left*.54f+up*.42f+back*.32f,9,hug);
            PlaceHallFeet(check);
            Guest.Right.Hand(Guest.Right.A.position+Guest.Side*(.087f+.056f*call)+Guest.Front*(.058f-.08f*pivot)
                -up*(.428f-.048f*check),down+Guest.Front*.08f,-Guest.Side);
            float reach=Beat(74.04f,75.61f,76.52f,77.68f);
            // Her free sleeve passes outside his elbow, then settles first.
            float lift=Pulse(240.95f,242.49f,245.54f,246.89f);
            Guest.Left.Hand(Mix(Guest.Left.A.position+Guest.Front*(.12f+.052f*ask)-Guest.Side*.055f-up*.42f,
                Hall.Right.A.position+left*.158f-up*.092f,reach),Mix(down,right+up*.28f,reach),Guest.Side,.43f-.17f*reach);
            Guest.Left.Hand(Hall.Shoulder+right*.094f+forward*.16f+down*.026f,back,-right,.25f,lift);
            float arc=4*lift*(1-lift);
            var outside=Guest.Left.A.position+right*.343f+forward*.168f+down*(.347f-.43f*lift);
            Guest.Left.Hand(outside,right+up*(1.9f*lift-1),back,.19f,arc*arc,elbowGuide:down+forward*.48f);
            float answer=Pulse(241.98f,243.53f,245.48f,246.62f);
            float hesitate=Pulse(245.56f,246.56f,246.94f,247.86f);
            Hall.Left.Hand(Hall.Left.A.position-Hall.Side*.062f+Hall.Front*.29f-up*.302f,
                Hall.Front+down*.55f,Hall.Side,.56f,hesitate);
            // Let the elbow pass outside the thick sleeve before the palm
            // settles on her back. Keep the answering gesture in the near plane.
            Hall.Left.Hand(Guest.Shoulder+left*.186f+back*.128f+down*.044f,forward+up*.18f,right,.22f,answer,
                elbowGuide:back*.72f+down*.62f+left*.38f);
            Hall.Right.Hand(Guest.Shoulder+left*.061f+forward*.155f+down*.216f,back,right,.12f,
                Pulse(242.14f,243.53f,245.22f,246.11f));
            SettleHallMotion(t-70f-HallWalkDuration);
        }
        float HeadsetLift()=>E(105.08f,105.77f)-E(112.04f,113.32f);

        void Bedroom()
        {
            if(seconds<265.43f)
            {
                float sit=F(262.37f,264.13f);
                float loose=1-F(264.32f,265.43f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var arm=sign<0?Room.Left:Room.Right;
                    var outside=Room.Side*sign;
                    var hanging=arm.A.position+outside*.058f+down*.509f+Room.Front*(.074f+.025f*sign);
                    var thigh=Room.Hips.position+outside*.156f+Room.Front*.31f+up*.127f;
                    var wrist=Mix(hanging,thigh,sit)+Room.Front*(.089f*Mathf.Sin(Mathf.PI*sit));
                    arm.Hand(wrist,Mix(down,Room.Front,sit),Mix(-outside,down,sit),.21f,loose);
                }
            }
            if(t<97.17f)return;
            float take=Pulse(268.7f,270.55f,283.2f,283.83f);
            float fold=Pulse(268.3f,270.61f,283.77f,285.03f);
            float wait=Pulse(263.8f,265.12f,268.65f,269.94f);
            if(t<105.09f)
            {
                Room.Bend(5*fold+8*wait,0,-2*fold);
                Room.Look(Room.Hips.position+Room.Front*.7f+up*.02f,-3,wait);
                ReadMessage(take,fold);
            }
            if(t>104.37f && t<114.65f)
            {
                float lift=HeadsetLift();
                AlbumPortrait.Wear(roomPhones,Room,lift);
                PlaceHand(Room.Left,-1,Pulse(283.54f,284.3f,284.85f,285.9f)+Beat(110.85f,111.94f,113.36f,114.32f));
                PlaceHand(Room.Right,1,Pulse(294.79f,295.78f,296.43f,297.35f)+Beat(104.48f,105.1f,105.93f,106.98f)+Beat(110.93f,111.97f,113.39f,114.18f));

                void PlaceHand(AlbumRig.Limb arm,int side,float contact)
                {
                    float control=side<0?F(283.54f,284.25f):E(104.37f,104.95f);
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
                float rise=F(360.08f,365.5f);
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
