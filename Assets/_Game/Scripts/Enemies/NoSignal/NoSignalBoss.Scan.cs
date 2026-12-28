using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private const float SweepTime = .57f, RetraceAt = 1.22f, HalfRow = .61f;
        private BossCueMesh voltage;
        private Light reflection;
        private bool vertical, scanHit;
        private float lockLine, previousSweep;
        private static readonly Color Phosphor = new(.49f,.95f,1f);
        private static readonly Color Socket = new(.11f,.17f,.19f);

        private void TuneLines()
        {
            // The axle follows the cabinet's row, independent of Adam's position.
            vertical = Mathf.Abs(facing.z) > Mathf.Abs(facing.x);
            lockLine = vertical ? attackOrigin.x : attackOrigin.z;
            scanHit = false;
            previousSweep = 0;
        }

        private bool Row(int index, out Vector3 start, out Vector3 end)
        {
            float line = lockLine + 2.08f*index;
            var bounds = broadcastBounds;
            start = vertical ? new Vector3(line,stageFloor,bounds.yMin) : new Vector3(bounds.xMin,stageFloor,line);
            end = vertical ? new Vector3(line,stageFloor,bounds.yMax) : new Vector3(bounds.xMax,stageFloor,line);
            if (((vertical ? facing.z : facing.x)<0) != (index!=0)) (start,end) = (end,start);
            return vertical ? line>=bounds.xMin && line<=bounds.xMax : line>=bounds.yMin && line<=bounds.yMax;
        }

        private void LaunchScan(bool returning)
        {
            emitted++;
            lastKick = Time.time;
            CameraFeedback?.Shake(returning ? .066f : .052f);
            Play(rasterScan != null ? rasterScan : broadcast, .62f, returning ? 1.23f : .92f);
        }

        private static float DrumTravel(float elapsed)
        {
            float t=Mathf.Clamp01(elapsed/SweepTime);
            return Mathf.Lerp(t,t*t*(3-2*t),.41f);
        }

        private void StepScan(float age)
        {
            if (previousSweep<SweepTime && age>=SweepTime && Row(0,out _,out var wall))
            {
                CameraFeedback?.Shake(.057f);
                if (powerOff) Stage02Audio.Active?.PlayEnemyCue(powerOff,wall,.46f,1.26f,1.29f);
            }
            if (age>=RetraceAt && emitted==1) LaunchScan(true);
            for (int i=-1; i<=1 && !scanHit; i++)
            {
                float start = i==0 ? 0 : RetraceAt;
                if (age < start || previousSweep>=start+SweepTime || !Row(i,out var a,out var b)) continue;
                float from = DrumTravel(previousSweep-start);
                float to = DrumTravel(age-start);
                var p = NoSignalPattern.Ground(target.transform.position);
                var oldHead = NoSignalPattern.Ground(Vector3.Lerp(a,b,from));
                var newHead = NoSignalPattern.Ground(Vector3.Lerp(a,b,to));
                if (ArenaLine.DistanceSquaredToSegment(p,oldHead,newHead)>HalfRow*HalfRow) continue;
                scanHit = true;
                target.ApplyDamage(1f,(b-a).normalized*2.35f,gameObject);
            }
            previousSweep = age;
        }

        // A single short-range light follows the contact, never the player.
        private void BounceLight(Vector3 p,Color dye,float level)
        {
            level*=CombatVisuals.Density*CombatVisuals.Flash();
            if (level<=.01f) return;
            if (!reflection)
            {
                var bulb=new GameObject("Receiver / reflected spark");
                bulb.transform.SetParent(transform,false);
                reflection=bulb.AddComponent<Light>();
                reflection.range=2.19f;
                reflection.type=LightType.Point;
                reflection.shadows=LightShadows.None;
            }
            reflection.transform.position=p+Vector3.up*.39f;
            reflection.color=dye;
            reflection.intensity=level*1.24f;
            reflection.enabled=true;
        }

        private void ClearVoltage()
        {
            if (reflection) reflection.enabled=false;
            voltage?.Clear();
        }

        private void DrawVoltage()
        {
            if (reflection) reflection.enabled=false;
            if (state is not (State.Warn or State.Attack or State.Switching or State.RasterWarn or State.RasterPass))
            {
                voltage?.Clear();
                return;
            }
            voltage ??= new BossCueMesh(transform,"NO SIGNAL / line transformer",true);
            var f=voltage.Begin();
            float t=Mathf.Clamp01((Time.time-started)/Mathf.Max(.01f,due-started));
            bool active=state==State.Attack;
            float age=active ? Time.time-started : Time.time-due;
            var hot=CombatVisuals.Hazard(Phosphor);
            if (state is State.Warn or State.Attack)
            {
                switch (mode)
                {
                    case NoSignalAttack.Scan: DrawScan(f,hot,age); break;
                    case NoSignalAttack.Broadcast: DrawTubes(f,hot,age,t); break;
                    case NoSignalAttack.Reel: DrawReel(f,hot,age,t); break;
                    case NoSignalAttack.Ram: DrawRam(f,hot,age,t); break;
                    case NoSignalAttack.Cable:
                        DrawLash(f,cableEnd,age-WhipFall,false,hot);
                        if (Channel==3) DrawLash(f,echoCableEnd,age-WhipFall-NoSignalPattern.CableEchoDelay,true,hot);
                        break;
                }
            }

            if (receiver!=null && CombatVisuals.Density>.01f)
            {
                var l=receiver["AntennaL"];
                var r=receiver["AntennaR"];
                var left=l.position+l.up*.35f-l.right*.18f;
                var right=r.position+r.up*.39f+r.right*.17f;
                float gain=state==State.Switching ? Mathf.Sin(t*Mathf.PI) :
                    state is State.RasterWarn or State.RasterPass ? .95f :
                    active ? 1f-t : FoeRig.Ease(.08f,.9f,t);
                if (gain>.01f)
                {
                    ReceiverParts.Spark(f,left,right,Time.time*19,.042f*gain,hot);
                    if (state==State.Switching)
                    {
                        var plug=CablePlug.position;
                        ReceiverParts.Spark(f,right,plug,Time.time*17,.03f*gain,ReceiverParts.Brass);
                        var origin=port ? port.position : transform.position+Vector3.up;
                        f.Debris(origin,t,.91f,.41f,.037f,Channel,CombatVisuals.Details(12),Socket,hot,stageFloor);
                    }
                }
            }
            voltage.Upload();
        }

        // Wind up on the wall. Only the moving spool pays out a loose tail,
        // and it always trails behind the actual contact point.
        private void DrawScan(AttackSolids f,Color hot,float age)
        {
            if (!Row(0,out var source,out var wall)) return;
            float split=age-SweepTime;
            if (split>=0 && split<.4f)
            {
                ReceiverParts.Swarf(f,wall+Vector3.up*.07f,(source-wall).normalized,split/.4f,18,hot);
                BounceLight(wall,hot,FoeRig.Beat(split,0,.06f,.4f));
            }
            for (int i=-1;i<=1;i++)
            {
                if ((i==0) != (age<SweepTime) || !Row(i,out var a,out var b)) continue;
                float clock=age-(i==0 ? 0 : RetraceAt);
                if (clock>SweepTime) continue;
                var dir=(b-a).normalized;
                var side=Vector3.Cross(Vector3.up,dir);
                float t=DrumTravel(clock);
                float load=FoeRig.Ease(i==0 ? -1.14f : SweepTime-RetraceAt,0,clock);
                var foot=Vector3.Lerp(a,b,t)+Vector3.up*.042f;
                float unfold=i==0 ? 1f : FoeRig.Ease(0,.52f,split);
                float hop=Mathf.Sin(Mathf.PI*unfold);
                if (i!=0 && clock<0)
                {
                    // The single spindle breaks in two against the far wall.
                    // Each half bounces sideways before its return stroke.
                    foot=Vector3.Lerp(wall,a,.11f+.89f*unfold)+dir*(hop*.42f)
                        +Vector3.up*(.042f+.51f*hop);
                    side=Quaternion.AngleAxis(i*hop*33,dir)*side;
                }
                float radius=i==0 ? .24f+.13f*load : .37f;
                var head=foot+Vector3.up*(radius+.037f*Mathf.Sin(21*load)*(1-load));
                float halfSpan=.22f+.29f*unfold;
                var spindle=side*halfSpan;
                float travel=(b-a).magnitude*t;
                float roll=-travel/.37f-load*5.2f+i*8*unfold;
                if (travel>.05f && CombatVisuals.Density>.01f)
                {
                    for (int j=0;j<=18;j++)
                    {
                        float u=j/18f;
                        var point=foot-dir*(Mathf.Min(1.47f,travel)*u)
                            +side*(u*.19f*Mathf.Sin(9*u+roll*.62f))
                            +Vector3.up*(.22f*(1-u)+.12f*u*Mathf.Sin(11*u+roll*.43f));
                        point.y=Mathf.Max(stageFloor+.046f,point.y);
                        f.Ring(point,-dir,.049f*(1-u*.86f),j<3 ? ReceiverParts.Brass : Socket,j==0,j==18);
                    }
                    ReceiverParts.Swarf(f,foot,-dir,Mathf.Repeat(travel*.29f,1),10,hot);
                }
                BossCueMesh.Cord(f,head-spindle,head+spindle,.19f,Socket);
                for (int j=-1;j<=1;j+=2)
                {
                    var p=head+spindle*j;
                    BossCueMesh.Cord(f,p-side*.077f,p+side*.077f,radius,ReceiverParts.Ceramic);
                    BossCueMesh.Cord(f,p-side*.09f,p+side*.09f,.14f,ReceiverParts.Brass);
                    for (int k=0;k<3;k++)
                    {
                        float angle=k*2.0944f+roll;
                        var screw=p+side*(.08f*j)+(dir*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle))*.19f;
                        BossCueMesh.Cord(f,screw,screw+side*(.03f*j),.045f,Socket);
                    }
                }
                // A continuous helical winding with an exposed live turn.
                for (int j=0;j<=80;j++)
                {
                    float u=j/80f, angle=u*37.7f+roll;
                    Vector3 radial=dir*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle);
                    var p=head+side*((u-.5f)*(2*halfSpan-.2f))+radial*.258f;
                    bool lit=j%13<5;
                    f.Ring(p,Vector3.Cross(radial,side),.061f,lit ? hot : ReceiverParts.Brass,
                        j==0,j==80,glow:lit ? load*.64f : 0);
                }
                if (clock>=0)
                {
                    ReceiverParts.Spark(f,foot-spindle,foot+spindle,clock*34,.058f,hot);
                    if (i==0) BounceLight(foot,hot,Mathf.Sin(Mathf.PI*t));
                }
            }
        }

    }
}
