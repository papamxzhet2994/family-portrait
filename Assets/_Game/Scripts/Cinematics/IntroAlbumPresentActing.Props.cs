using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        readonly Transform liquid,stream;
        readonly AlbumDrinkSurface[] drinks;
        readonly System.Collections.Generic.Dictionary<char,Text> keys=new();
        Text pressed;

        void BuildKeyboard(Transform screen)
        {
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string[] rows={"йцукенгшщзхъ","фывапролджэ","ячсмитьбю←",", .↵"};
            for(int row=0;row<rows.Length;row++)
            for(int i=0;i<rows[row].Length;i++)
            {
                char key=rows[row][i];
                var label=new GameObject("Key "+key,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                keys.Add(key,label);
                var rect=label.rectTransform;
                rect.SetParent(screen,false);
                float x=(i-(rows[row].Length-1)*.5f)*19;
                if(row==3)x=i switch {0=>-94,1=>-22,2=>50,_=>92};
                if(key=='←')x=94;
                rect.anchoredPosition=new Vector2(x,-98-27*row);
                rect.sizeDelta=new Vector2(key==' '?99:key=='↵'?44:18,25);
                label.font=font;
                label.fontSize=key=='↵'?12:15;
                label.alignment=TextAnchor.MiddleCenter;
                label.raycastTarget=false;
                label.color=new Color(.74f,.79f,.79f);
                label.text=key switch {' '=>"пробел",'↵'=>"Отпр.",_=>key.ToString()};
            }
        }

        Vector2 KeyPosition(float age,float letters,float pressure,float erase,float send)
        {
            string line=age<6?AlbumStory.Draft:AlbumStory.Reply;
            Text Key(int index)=>keys[char.ToLowerInvariant(line[Mathf.Clamp(index,0,line.Length-1)])];
            int current=Mathf.FloorToInt(letters);
            float phase=letters-current;
            var key=Key(current);
            var next=Key(phase<.5f?current-1:current+1);
            var point=Vector2.Lerp(key.rectTransform.anchoredPosition,next.rectTransform.anchoredPosition,
                .5f*(1-pressure));
            point=Vector2.Lerp(point,keys['←'].rectTransform.anchoredPosition,erase);
            point=Vector2.Lerp(point,keys['↵'].rectTransform.anchoredPosition,send);
            if(pressed)pressed.color=new Color(.74f,.79f,.79f);
            pressed=send>.8f?keys['↵']:erase>.8f?keys['←']:pressure>.7f?key:null;
            if(pressed)pressed.color=new Color(1,.46f,.28f);
            return point*.00045f;
        }
        // Work in film seconds here. The underlying seated take is held, and the
        // editorial pose clock changes speed several times during a single reach.
        void PlaceTableProps()
        {
            bottle.SetPositionAndRotation(bottleRest,bottleRotation);
            liquid.localScale=new Vector3(1,Mathf.Lerp(.12f,1,F(3.99f,5.64f)),1);
            Cup.SetPositionAndRotation(new(1.272f,.812f,1.273f),Quaternion.identity);
            glasses[0].SetPositionAndRotation(new(.868f,.812f,1.298f),Quaternion.identity);
            glasses[1].SetPositionAndRotation(sonyaGlassRest,Quaternion.identity);
            glasses[2].SetPositionAndRotation(new(-.369f,.812f,1.309f),Quaternion.identity);
            if(seconds<19 || seconds>=32)
                foreach(var drink in drinks)drink.Sample(up,seconds>=32?SipDrop:0);
        }

        void HandleProps()
        {
            if(seconds<9)Pour();
            if(seconds>=9 && seconds<23)ShareRecording();
            if(seconds>=109 && seconds<151)TurnGlass();
        }

        const float SipDrop=.004f;
        void FamilyToast()
        {
            Toast(Viktor,Viktor.Right,drinks[3],19.65f,20.56f,21.64f,24.33f,26.14f,27.19f,new(1.136f,1.092f,1.451f));
            Toast(Elena,Elena.Left,drinks[0],20.96f,22.17f,23.28f,25.18f,26.98f,28.04f,new(.516f,1.061f,1.463f));
            Toast(Sonya,Sonya.Left,drinks[1],21.53f,22.54f,23.39f,27.57f,29.24f,30.23f,new(-.638f,1.037f,1.395f));
            Toast(Adam,Adam.Left,drinks[2],22.12f,23.18f,24.37f,27.93f,29.61f,30.68f,new(-.321f,1.014f,1.356f));
        }

        // Load the sitting bone on the working side, then let the shoulder lead
        // the elbow. Both feet remain planted by Gather.
        static void Lean(AlbumRig actor,AlbumRig.Limb arm,float reach,float lift)
        {
            if(reach<=0 && lift<=0)return;
            float side=arm==actor.Left?-1:1;
            var outside=actor.Side*side;
            actor.ShiftInSeat((actor.Front*.024f+outside*.015f+down*.006f)*reach
                -(actor.Front*.011f+outside*.014f)*lift);
            actor.Bend(9*reach-3*lift,-side*(7*reach+4*lift),side*(-4*reach+2*lift));
            actor.Keep(arm.A.parent);
            arm.A.parent.rotation=Quaternion.AngleAxis(-side*8*reach,up)*
                Quaternion.AngleAxis(side*(4*lift-3*reach),actor.Front)*arm.A.parent.rotation;
        }

        void Pour()
        {
            float reach=Pulse(.12f,1.11f,7.53f,8.65f);
            float contact=Pulse(.73f,1.19f,7.24f,7.72f);
            float lift=Pulse(1.27f,2.77f,6.11f,7.22f);
            float tilt=Pulse(2.77f,4.14f,5.29f,6.37f);
            float load=Pulse(.03f,.89f,1.46f,2.62f)+Pulse(5.96f,7.07f,7.48f,8.7f);
            Lean(Viktor,Viktor.Left,load,.73f*lift);
            Viktor.Bend(6*tilt,-9*tilt,3*tilt);
            float height=.354f*bottle.lossyScale.y;
            float radius=.066f*bottle.lossyScale.x;
            var turn=Quaternion.AngleAxis(107*tilt+2*Pulse(4.37f,4.82f,5.07f,5.52f),forward);
            // Pivot about the pouring lip once over the tumbler, clear its rim on the return.
            var neck=Cup.position+up*(.174f+.034f*(1-tilt));
            var carry=Mix(bottleRest,new(1.537f,1.039f,1.293f),lift)+up*(.045f*Mathf.Sin(Mathf.PI*lift));
            var basePoint=Mix(carry,neck-turn*up*height,tilt);
            bottle.SetPositionAndRotation(basePoint,turn*bottleRotation);
            if(stream.gameObject.activeSelf)
            {
                var lip=basePoint+bottle.up*(height-.004f)-up*.008f;
                var surface=Cup.position+up*(.009f+.047f*liquid.localScale.y);
                var start=Mix(lip,surface,F(5.49f,5.64f));
                var end=Mix(lip,surface,F(3.88f,4.01f));
                float width=.005f*Pulse(3.88f,4.03f,5.37f,5.64f)*(1+.084f*Mathf.Sin(22*seconds));
                stream.SetPositionAndRotation((start+end)*.5f,Quaternion.FromToRotation(down,end-start));
                stream.localScale=new Vector3(width,Distance(start,end)*.5f,width);
            }
            var grip=basePoint+bottle.up*.092f;
            Cylinder(Viktor,Viktor.Left,grip,bottle.up,turn*back,radius,reach,contact,.13f*lift,.64f*tilt);
        }

        void Toast(AlbumRig actor,AlbumRig.Limb arm,AlbumDrinkSurface drink,float begin,float leave,
            float peak,float sip,float lower,float land,Vector3 raised)
        {
            float reach=Pulse(begin,leave-.14f,land+.28f,land+1.16f);
            if(reach<=0){drink.Sample(up,seconds>=land?SipDrop:0);return;}
            var glass=drink.Glass;
            float close=Pulse(leave-.43f,leave-.035f,land+.07f,land+.48f);
            float lift=Pulse(leave,peak,lower,land);
            float lead=Pulse(begin-.17f,leave-.33f,leave+.03f,peak-.07f)
                +Pulse(lower-.14f,land-.09f,land+.17f,land+1.09f);
            float settle=Pulse(peak-.08f,peak+.51f,lower-.26f,lower+.18f);
            Lean(actor,arm,lead,lift);
            float side=arm==actor.Left?-1:1;
            var start=glass.position;
            raised+=left*(.028f*settle)+down*(.019f*settle)+up*(.003f*Mathf.Sin(3.2f*seconds+peak));
            float arc=Mathf.Sin(Mathf.PI*lift);
            var centre=Mix(start,raised,lift)+arc*(up*.031f-actor.Front*.046f);
            var cant=Quaternion.AngleAxis(side*(4*lift-2*settle),actor.Front);
            var aim=actor.Front-actor.Side*side*(.29f+.36f*lift);
            if(actor==Viktor)
            {
                aim=Mix(aim,back+left*.88f,lift);
                cant=Quaternion.AngleAxis(7*lift-4*settle,forward);
            }
            if(actor==Sonya || actor==Adam)
                TouchGlasses(actor,ref centre,ref cant,ref aim);
            float swallow=F(sip+.24f,sip+.67f);
            float take=Pulse(sip-.82f,sip,sip+.79f,lower+.06f);
            if(take>0)Drink(actor,sip,take,swallow,ref centre,ref cant,ref aim);
            glass.SetPositionAndRotation(centre,cant);
            // Sample each impulse from the film clock so a seek also restores
            // the phase of the wave. The two glasses kick in opposite directions.
            float Wave(float start)
            {
                float age=seconds-start;
                return age<=0 || age>=.69f ? 0 : Mathf.Sin(22*age)*Mathf.Exp(-7*age)*(1-F(start+.52f,start+.69f));
            }
            Vector3 slope=actor.Front*(.061f*Wave(leave)-.041f*Wave(peak)+.049f*Wave(land));
            if(actor==Sonya || actor==Adam)
                slope+=new Vector3(.8f,0,-.6f)*(actor==Sonya?-.129f:.129f)*Wave(25.82f);
            drink.Sample(up+slope,SipDrop*swallow);
            float gripHeight=actor==Sonya?.044f:.051f;
            Cylinder(actor,arm,centre+glass.up*gripHeight,glass.up,aim,.036f,reach,close,.29f*lift+.55f*take);
        }

        // The rim is the pivot. Move the bottom away from the face while
        // tipping, then separate the lip before lowering the forearm.
        void Drink(AlbumRig actor,float sip,float take,float swallow,
            ref Vector3 centre,ref Quaternion cant,ref Vector3 aim)
        {
            float pitch=Pulse(sip-.08f,sip+.32f,sip+.61f,sip+1.08f);
            float gulp=Pulse(sip+.58f,sip+.77f,sip+.83f,sip+1.19f);
            actor.Swallow(Pulse(sip-.22f,sip,sip+.79f,sip+1.08f),gulp);
            var face=actor==Viktor?back+left*.54f:actor==Elena?back+left*.38f:
                actor==Sonya?back+right*.86f:back+left*.43f;
            var focus=actor.Pupils+face+up*(-.18f+.36f*pitch-.07f*gulp);
            actor.Look(focus,actor==Viktor?2:-2,Mathf.SmoothStep(0,1,Mathf.Min(1,take*1.52f)));
            actor.Look(centre,0,0,take*(.65f-.36f*pitch));
            var mouth=Mouth(actor);
            var outwards=ProjectOnPlane(actor.Eyes?actor.Eyes.forward:actor.Head.forward,up).normalized;
            var tip=Quaternion.AngleAxis(20+28*pitch+2*swallow*pitch,Cross(outwards,up));
            var contact=mouth-tip*(up*.095f-outwards*.038f);
            centre=Mix(centre,contact,take)+outwards*(.033f*Mathf.Sin(take*Mathf.PI));
            cant=Quaternion.Slerp(cant,tip,take);
            var cross=Cross(up,outwards);
            aim=Mix(aim,outwards*.20f+cross*(actor==Viktor?-1:1),take);
        }

        Vector3 Mouth(AlbumRig actor)
        {
            var frame=actor.Eyes?actor.Eyes:actor.Head;
            float lip=actor==Sonya?.064f:actor==Elena?.070f:actor==Viktor?.079f:.047f;
            float profile=actor==Adam?.021f:actor==Sonya?.019f:actor==Elena?.027f:.030f;
            return actor.Pupils-frame.up*lip+frame.forward*profile;
        }

        void TouchGlasses(AlbumRig actor,ref Vector3 centre,ref Quaternion cant,ref Vector3 aim)
        {
            bool sister=actor==Sonya;
            // Sonya offers first. Both rims meet at one mark and the hands
            // recoil on different beats, without making either wrist a parent.
            float touch=sister?Pulse(24.67f,25.82f,25.88f,26.86f):Pulse(25.08f,25.82f,25.91f,26.98f);
            if(touch<=0)return;
            var along=new Vector3(.8f,0,-.6f)*(sister?1:-1);
            var lean=Quaternion.AngleAxis(16f,Cross(up,along));
            // Top ring of the tapered crystal in AlbumHeroProps/Details.py.
            var rim=new Vector3(-.535f,1.111f,1.368f);
            var target=rim-lean*(up*.095f+along*.038f);
            var spring=Pulse(25.87f,26.09f,26.11f,26.49f);
            centre=Mix(centre,target,touch)-along*(.009f*spring);
            cant=Quaternion.Slerp(cant,lean,touch);
            aim=Mix(aim,sister?back+right*.22f:back+left*.92f,touch);
        }

        void TurnGlass()
        {
            float reach=Pulse(109.86f,111.77f,146.52f,149.33f);
            if(reach<=0)return;
            float pressure=Pulse(111.35f,112.13f,146.22f,147.2f);
            float nudge=Pulse(112.32f,114.06f,123.82f,126.27f);
            float turn=22*Pulse(112.06f,113.62f,117.88f,121.13f)-8*Pulse(123.14f,124.4f,134.7f,138.6f);
            Lean(Viktor,Viktor.Right,.48f*reach,0);
            Cup.SetPositionAndRotation(Cup.position+right*(.038f*nudge),Quaternion.AngleAxis(turn,up));
            Cylinder(Viktor,Viktor.Right,Cup.position+up*.051f,up,Cup.rotation*(back+right*.37f),
                .036f,reach,pressure,0);
        }

        static void Cylinder(AlbumRig actor,AlbumRig.Limb arm,Vector3 centre,Vector3 axis,Vector3 tangent,
            float radius,float reach,float close,float pitch,float elbowOut=0)
        {
            float side=arm==actor.Left?-1:1;
            var along=ProjectOnPlane(tangent,axis).normalized;
            var inward=Cross(along,axis)*side;
            var approach=1-close;
            var direction=(along+axis*pitch).normalized;
            var joint=centre-inward*(radius+.013f+.022f*approach)+along*.002f+up*(.027f*approach);
            var pole=actor.Side*side*(.62f+elbowOut)+down*.87f-actor.Front*.33f;
            arm.Grip(joint,direction,inward,pole,reach);
            arm.Digits.Wrap(centre,axis,along,inward,radius,close,reach);
        }

        Vector3 RecordingPose(float share,float offer)
        {
            float lift=Pulse(10.08f,12.17f,19.37f,21.64f);
            var position=Mix(new(-.612f,.715f,1.66f),new(-.611f,1.059f,1.414f),share)
                +new Vector3(-.087f*offer,.042f*offer+.057f*(lift-share),.012f*offer);
            float show=Pulse(11.57f,12.49f,13.28f,14.18f);
            float recoil=Pulse(17.91f,18.34f,18.54f,19.37f);
            float lower=Pulse(16.08f,17.58f,18.88f,20.19f);
            position+=new Vector3(-.022f,.012f,0)*show+new Vector3(.049f,-.022f,.008f)*recoil
                +new Vector3(.053f,-.099f,-.024f)*lower;
            var normal=new Vector3(-.38f-.016f*offer-.11f*show,.98f,.77f-.036f*offer);
            Phone.SetPositionAndRotation(position,Quaternion.LookRotation(normal,up)*
                Quaternion.AngleAxis(-12+7*offer-5*recoil+3*show,forward));
            return position;
        }

        void ShareRecording()
        {
            float reach=Pulse(9.02f,10.05f,21.62f,22.94f);
            Lean(Adam,Adam.Right,.33f*reach,0);
            // His thumb hovers below Play, then draws back as she starts speaking.
            float hover=Pulse(11.76f,12.42f,12.71f,13.37f);
            HoldPhone(Adam,Adam.Right,Phone.position,Phone.forward,Phone.up,reach,hover);
        }

        void ReadMessage(float take,float fold)
        {
            float reach=Pulse(267.87f,268.83f,283.58f,284.48f);
            float age=AlbumStory.MessageAge(t);
            float hover=Pulse(270.25f,271.39f,282.32f,283.21f);
            float hesitate=Beat(100.04f,100.51f,100.86f,101.16f);
            float erase=Beat(101.02f,101.17f,101.59f,101.82f);
            float send=Pulse(281.56f,AlbumStory.Send,282.2f,282.61f);
            float letters=AlbumStory.Letters(age);
            float tap=Mathf.Sin(Mathf.PI*letters);
            float pressure=Mathf.Max(tap*tap,erase,send);
            float breath=Mathf.Sin(seconds*1.52f);
            var hold=Mix(new(11.12f,.628f,-.648f),new Vector3(11.208f,.88f,-.565f)
                +up*(.004f*breath-.017f*hesitate-.0014f*pressure),take);
            Messages.SetPositionAndRotation(hold,Quaternion.LookRotation(new(.07f,-.78f,1),up)*
                Quaternion.AngleAxis(44*(1-take),right)*
                Quaternion.Euler(4*hesitate,.7f*breath,-2*hesitate+.52f*pressure));
            Room.Look(hold,-4*fold,.78f*take);
            HoldPhone(Room,Room.Left,hold,-Messages.forward,Messages.up,reach);
            var key=KeyPosition(age,letters,tap*tap,erase,send);
            var pad=hold+Messages.up*key.y+Messages.right*key.x-Messages.forward*(.024f+.017f*hesitate-.010f*pressure);
            Room.Right.Tap(pad,-Messages.right+Messages.up*.26f+Messages.forward*.42f,
                Messages.forward,Room.Side+down*.68f-Room.Front*.4f,hover);
        }

        static void HoldPhone(AlbumRig actor,AlbumRig.Limb arm,Vector3 centre,Vector3 screen,Vector3 top,float weight,float hover=0)
        {
            if(weight<=0)return;
            float side=arm==actor.Left?-1:1;
            var edge=Cross(screen,top)*side;
            bool recording=side>0;
            var along=(top+edge*(recording?1.12f:-.68f)).normalized;
            var joint=centre+edge*(recording?-.012f:.044f)-top*(recording?.032f:.042f)-screen*.018f;
            var pole=actor.Side*side*.63f+down-actor.Front*.24f;
            arm.Grip(joint,along,screen,pole,weight);
            arm.Digits.Cradle(centre,edge,top,screen,weight,recording,hover);
        }
    }
}
