using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        // Sample after the editable base takes and additive body accent. The second layer
        // changes the gesture, not the actor transform or the locked sweep direction.
        private void PoseSecondSkin(FoeRig skin)
        {
            bool strike = CurrentState == State.Attack;
            bool tell = CurrentState == State.Telegraph;
            float age = strike ? stateAge : -1f;
            float t = Mathf.Clamp01(age / Mathf.Max(.01f,secondDuration));
            float at = SecondContactAt;
            float wind = tell ? Ease(0,warningTime,stateAge) : strike ?
                (warningTime>0 ? 1f : Ease(0,at*.73f,age)) * (1f-Ease(at*.70f,at,age)) : 0f;
            float snap = Beat(age,at-.126f,at,at+.21f);
            float tail = Beat(age,at,at+.09f,at+.27f);
            float echo = secondMove == SecondMove.Repeat ? Beat(age,SecondEchoAt-.14f,SecondEchoAt,SecondEchoAt+.21f) : 0f;
            float cut = secondMove == SecondMove.Scissor
                ? Beat(age,at+.012f,at+ScissorGap,at+ScissorGap+.18f) : 0;
            if (secondMove == SecondMove.Repeat)
                wind += Beat(age,at+.14f,SecondEchoAt-.08f,SecondEchoAt);
            float stride = floorGait != null ? Mathf.Sin(floorGait.normalizedTime*2f*Mathf.PI)*skinStride : 0f;
            float drive = SecondRush ? Beat(t,0,.26f,1) : 0f;
            float breath = Mathf.Sin(Time.time*3.1f);
            float left = Mathf.Max(0,stride), right = Mathf.Max(0,-stride);
            skin.Turn("KneeL",19*left + 9*drive);
            skin.Turn("KneeR",19*right + 12*drive);
            skin.Turn("FootL",-12*left);
            skin.Turn("FootR",-12*right);
            switch (archetype)
            {
                case Archetype.Puppet:
                    skin.Turn("Bar",-13*wind+18*snap,22*(cut-snap),7*stride+19*wind-22*cut);
                    skin.Turn("Jaw",5+22*wind+13*tail);
                    skin.Turn("ArmLFlex",8*wind,-21*snap,17*snap);
                    skin.Turn("ArmRFlex",-21*cut,22*cut,-23*cut);
                    skin.Turn("ElbowL",-24*wind-6*left,0,11*tail);
                    skin.Turn("ElbowR",-22*wind-17*cut,0,-12*tail);
                    skin.Turn("HandL",28*wind-40*snap+14*tail);
                    skin.Turn("HandR",22*wind-39*cut+10*stride);
                    skin.Accent("Bar","Control bar",.62f);
                    skin.Accent("Jaw","Hinged jaw",.46f);
                    break;
                case Archetype.Hollow:
                    float spread = secondMove == SecondMove.Fork ? 1 : .22f;
                    skin.Turn("HeadFlex",17*snap-10*wind+3*breath,6*breath);
                    skin.Turn("TorsoFlex",7*wind-9*tail);
                    skin.Turn("ElbowL",-21*wind-15*snap,0,-22*spread*snap);
                    skin.Turn("ElbowR",-21*wind-15*snap,0,22*spread*snap);
                    skin.Turn("HandL",24*tail,28*wind);
                    skin.Turn("HandR",24*tail,-28*wind);
                    skin.Accent("HeadFlex","Inner glaze",.73f);
                    break;
                case Archetype.Twins:
                    float punch = SecondRanged ? 0f : snap;
                    float cast = SecondRanged ? snap+echo : 0f;
                    skin.Turn("HeadFlex",-11*drive+10*cast,12*wind-14*echo,TwinEnraged ? 10 : 0);
                    skin.Turn("ElbowL",-31*wind-17*drive-12*left,-13*punch);
                    skin.Turn("ElbowR",-18*wind-24*cast-11*right,13*cast);
                    skin.Turn("HandL",20*wind-31*punch+11*drive,-17*punch);
                    skin.Turn("HandR",26*wind-39*cast,15*echo,14*tail);
                    skin.Turn("ArmLFlex",twinSecondary ? -48*drive-33*echo : -19*drive,0,-15*cast);
                    skin.Turn("ArmRFlex",twinSecondary ? -28*drive : -57*cast,0,14*cast);
                    if (twinSecondary) skin.Accent("HandR","Receiver bell",.75f);
                    else skin.Accent("HandL","Striker knuckles",.57f);
                    break;
                case Archetype.Grudge:
                    float brace = secondMove == SecondMove.LongRush ? drive*1.35f : drive;
                    skin.Turn("TorsoFlex",11*brace,9*wind-13*snap,5*stride);
                    skin.Turn("HeadFlex",-9*brace-5*rage,7*tail);
                    skin.Turn("ElbowL",-18*wind-29*brace-11*left);
                    skin.Turn("ElbowR",-26*wind-17*brace-13*right);
                    skin.Turn("HandL",30*wind-24*snap+12*tail);
                    skin.Turn("HandR",19*wind-36*snap+9*tail);
                    skin.Accent("TorsoFlex","Coat fold",.32f);
                    break;
                case Archetype.Reflection:
                    float answer = snap-echo;
                    skin.Turn("HeadFlex",14*(snap+echo),-19*answer,6*wind+8*tail);
                    skin.Turn("TorsoFlex",6*wind,17*answer);
                    skin.Turn("ArmLFlex",-32*wind-59*snap,19*snap,-12*wind);
                    skin.Turn("ArmRFlex",-29*wind-62*echo,-21*echo,12*wind);
                    skin.Turn("ElbowL",-34*wind-9*left);
                    skin.Turn("ElbowR",-30*wind-9*right);
                    skin.Turn("HandL",27*wind-32*snap);
                    skin.Turn("HandR",27*wind-32*echo);
                    skin.Accent("ElbowL","Lagging shard 1",.43f);
                    skin.Accent("HandL","Lagging shard 2",.58f);
                    skin.Accent("ElbowR","Lagging shard 3",.43f);
                    skin.Accent("HandR","Lagging shard 4",.58f);
                    break;
            }
            skin.Settle(skinDelta,Mathf.Max(snap,Mathf.Max(echo,cut)));
            if (archetype != Archetype.Puppet && archetype != Archetype.Hollow)
                skin.Plant(transform.position.y, .84f);
            if (archetype == Archetype.Twins) UpdateTwinCord();
        }
    }
}
