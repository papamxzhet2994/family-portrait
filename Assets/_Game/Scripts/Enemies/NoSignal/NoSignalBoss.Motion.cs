using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private FoeRig receiver;
        private Light glassLight;
        private float tubeClock, screenLoad, brace, surge, brake, wind, reelLean, reelTwist;
        private static readonly int OriginId=Shader.PropertyToID("_ScreenOrigin");
        private static readonly int AxisId=Shader.PropertyToID("_ScreenRight");
        private static readonly int UpId=Shader.PropertyToID("_ScreenUp");
        private static readonly int TuneId=Shader.PropertyToID("_Tuning");

        private void TuneScreen(float dt,Color tint,float load,float death,float comfort)
        {
            if (!port) return;
            tubeClock+=dt;
            screenLoad=Mathf.Lerp(screenLoad,load,1-Mathf.Exp(-dt*12));
            Vector3 p=port.position-port.right*.12f;
            screenState.SetVector(OriginId,new Vector4(p.x,p.y,p.z,1));
            screenState.SetVector(AxisId,port.right);
            screenState.SetVector(UpId,port.up);
            screenState.SetVector(TuneId,new Vector4(tubeClock,screenLoad,death,comfort));
            if (glassLight)
            {
                glassLight.color=tint;
                glassLight.intensity=(.29f+screenLoad*1.63f)*comfort*(1-FoeRig.Ease(.16f,.74f,death));
            }
        }

        private void ContactPose(float age,float anticipation,float blend)
        {
            bool ram=mode==NoSignalAttack.Ram;
            bool launch=ram && state==State.Attack;
            bool reel=mode==NoSignalAttack.Reel;
            float turn=state==State.Attack && reel ? previousTurn : 0;
            float strain=reel ? (state==State.Attack ? 1-FoeRig.Ease(ReelTime,ReelTime+.31f,age) : anticipation) : 0;
            float swing=2*Mathf.PI*turn;
            brace=Mathf.Lerp(brace,ram ? anticipation : 0,blend);
            surge=Mathf.Lerp(surge,launch ? FoeRig.Beat(age,0,Mathf.Min(.17f,ramStopTime),ramStopTime+.06f) : 0,blend);
            brake=Mathf.Lerp(brake,launch ? FoeRig.Beat(age,ramStopTime-.12f,ramStopTime+.04f,ramStopTime+.37f) : 0,blend);
            wind=Mathf.Lerp(wind,strain,blend);
            reelLean=Mathf.Lerp(reelLean,Handedness*strain*Mathf.Cos(swing),blend);
            reelTwist=Mathf.Lerp(reelTwist,Handedness*strain*Mathf.Sin(swing),blend);
        }
        internal Transform CablePlug => receiver?["Plug"];
        private static readonly string[] Legs = { "Spider0","Spider1","Spider2","Spider3","Spider4" };
        private static readonly string[] Tips = { "Talon0","Talon1","Talon2","Talon3","Talon4" };

        private void PoseReceiver(float step, float hum, float squat, float rear, float coil, float lash,
            float raised, float scan, float kick, float sag, float tuning, float fall)
        {
            // Cabinet and screen are rigid. Put the pitch on the chassis and counter-rotate the legs.
            var rig = receiver;
            float nod = 8*rear-12*raised-8*squat-8*kick+9*sag-9*tuning+14*fall-5*hitPose;
            nod+=7*brace-9*surge-6*brake+6*reelTwist;
            rig.Turn("Cabinet",nod,-12*coil+11*lash+scan+24*reelTwist,-4*step+2*hum+10*fall+7*reelLean);
            float trail=19*brace-37*surge+28*brake;
            rig.Turn("AntennaL",8*hum-22*kick+14*squat+trail,-11*step,-19*raised+17*tuning+39*fall-18*reelLean);
            rig.Turn("AntennaR",-6*hum-28*kick+12*squat+trail*.8f,9*step,22*raised-12*tuning-33*fall-24*reelLean);
            float jiggle = Mathf.Sin((Time.time-lastKick)*25f)*kick;
            rig.Turn("Wires",8*step+11*jiggle,6*hum,9*coil-11*lash);
            // Take up the slack from the base. The plug overtakes the loop on the release.
            rig.Turn("Cable",-31*coil+47*lash+9*step+24*fall-25*surge,23*coil-36*lash+40*reelTwist,-13*raised+14*coil+23*reelLean);
            rig.Turn("Loop",16*coil+27*lash-11*step+trail,17*coil-22*lash-29*reelLean,-13*hum+15*fall-24*wind);
            rig.Turn("Plug",-21*coil+20*jiggle+12*hum,-19*step+31*lash,8*hum+21*raised);
            for (int i=0;i<Legs.Length;i++)
            {
                float side = i is 0 or 4 ? -1 : 1;
                float cycle = gait+i*2.51f;
                float swing = Mathf.Sin(cycle)*strideWeight;
                float lift = Mathf.Max(0,Mathf.Cos(cycle))*strideWeight;
                float buckle=FoeRig.Ease(.08f*i,.58f+.08f*i,fall);
                float splay=18*squat+21*raised+35*buckle+23*brace+11*wind+14*brake;
                float rake=(i<2 ? 1 : -.6f)*(19*brace-26*surge+32*brake);
                rig.Turn(Legs[i],-nod+19*swing+7*rear+rake,side*12*swing-18*reelTwist,side*(splay+13*lift-8*kick)-9*step);
                rig.Turn(Tips[i],-12*swing-rake*.72f+23*buckle,0,-side*(splay*.83f+20*lift-18*kick));
            }
        }
    }
}
