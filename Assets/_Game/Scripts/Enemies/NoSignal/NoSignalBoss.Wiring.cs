using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private Vector3 Feed => CablePlug ? CablePlug.position : transform.position+Vector3.up*1.23f;
        private const float WhipFall=.24f, PulseTime=.36f, LashEnd=.69f;
        private float previousWhip;

        private Vector3 PulsePosition(Vector2 end,float clock)
        {
            float t=Mathf.Clamp01(clock/PulseTime);
            var plug=new Vector3(end.x,stageFloor+.21f,end.y);
            return Vector3.Lerp(plug,attackOrigin+Vector3.up*.21f,t*(.72f+.28f*t));
        }

        private void StepWhip(float age)
        {
            for (int i=0;i<(Channel==3 ? 2 : 1);i++)
            {
                float impact=WhipFall+i*NoSignalPattern.CableEchoDelay;
                if (age<impact || previousWhip>=impact+PulseTime) continue;
                bool echo=i!=0;
                var end=echo ? echoCableEnd : cableEnd;
                if (emitted==i)
                {
                    emitted++;
                    lastKick=Time.time;
                    CameraFeedback?.Shake(echo ? .064f : .093f);
                    Play(cable,echo ? .61f : .82f,echo ? 1.17f : .96f);
                }
                var a=PulsePosition(end,previousWhip-impact);
                var b=PulsePosition(end,age-impact);
                // Both cables belong to one attack. The visual pulse and the
                // swept contact use the same positions, even on a long frame.
                Touch(a,b,cableWidth,Planar(a-attackOrigin)*(echo ? 2.8f : 3.2f));
            }
            previousWhip=age;
        }

        private void DrawLash(AttackSolids f,Vector2 end,float clock,bool echo,Color hot)
        {
            if (clock>=LashEnd) return;
            var ground=new Vector3(end.x,stageFloor+.21f,end.y);
            var axis=Planar(ground-attackOrigin);
            if (axis.sqrMagnitude<.01f) return;
            var side=Vector3.Cross(Vector3.up,axis);
            float reach=FoeRig.Ease(echo ? -1.26f : -1.14f,-WhipFall,clock);
            float retract=FoeRig.Ease(PulseTime,LashEnd,clock);
            float size=reach*(1-retract);
            if (size<=.005f) return;
            float strike=FoeRig.Ease(-WhipFall,0,clock);
            float bounce=FoeRig.Beat(clock,0,.069f,.17f);
            var start=Feed;
            // Pull a loop back over the cabinet. The far end leaves the
            // shoulder only on release, never stretching out as a sight line.
            var flank=side*(echo ? -1 : 1);
            var shoulder=attackOrigin+flank*(1.12f+.37f*reach)-axis*(.83f*reach)
                +Vector3.up*((echo ? 2.71f : 2.4f)+.21f*reach);
            var tip=Vector3.Lerp(start,Vector3.Lerp(shoulder,ground,strike),size);
            tip+=Vector3.up*(.87f*Mathf.Sin(strike*Mathf.PI)+.115f*bounce)*size;
            var dye=echo ? CombatVisuals.Hazard(new Color(1f,.65f,.29f)) : hot;
            var curl=Quaternion.AngleAxis((1-strike)*(echo ? -104 : 104),Vector3.up)*axis;
            Cable(f,start,tip,curl,flank,1-strike+.054f*bounce+retract,size,dye);
            if (clock<0 || clock>PulseTime) return;
            var pulse=PulsePosition(end,clock);
            float phase=clock/PulseTime;
            for (int j=0;j<3;j++)
            {
                float angle=j*2.0944f+phase*13;
                var edge=pulse+side*(Mathf.Cos(angle)*cableWidth)
                    +Vector3.up*(.15f+.29f*Mathf.Sin(angle));
                ReceiverParts.Spark(f,pulse-axis*.26f,edge,j*2.1f+clock*27,.056f,dye);
                ReceiverParts.Spark(f,edge,pulse+axis*.26f,j+clock*31,.044f,dye);
            }
            BossCueMesh.Cord(f,pulse-axis*.14f,pulse+axis*.14f,.15f,dye,.89f);
            ReceiverParts.Swarf(f,ground,axis,clock/.27f,14,dye);
            BounceLight(pulse,dye,FoeRig.Beat(clock,0,.042f,PulseTime));
        }

        private void Cable(AttackSolids f,Vector3 start,Vector3 tip,Vector3 axis,Vector3 side,
            float loft,float size,Color hot)
        {
            const int count=32;
            var end=tip-axis*(.34f*size);
            var previous=start;
            for (int i=0;i<=count;i++)
            {
                float t=i/(float)count;
                float arch=4*t*(1-t)*loft;
                // Feed the slack from the real socket, then pull the live length
                // onto the same radial segment used by the contact sweep.
                var axisStart=attackOrigin+Vector3.up*(end.y-stageFloor);
                var basePoint=Vector3.Lerp(start,axisStart,FoeRig.Ease(0,.18f,t)*size);
                var p=Vector3.Lerp(basePoint,end,t);
                p+=size*arch*(Vector3.up*(.73f+.31f*Mathf.Cos(8*t))+side*(.44f*Mathf.Sin(7*t)));
                var color=i%8==6 ? ReceiverParts.Brass : i%8==7 ? hot : ReceiverParts.Rubber;
                f.Ring(p,i==0 ? axis : p-previous,(i%8>=6 ? .102f : .079f)*size,color,i==0,i==count);
                previous=p;
            }
            ReceiverParts.Plug(f,tip,Quaternion.LookRotation(axis),size,hot);
        }

        private void DrawReel(AttackSolids f,Color hot,float age,float t)
        {
            float turn=age<0 ? 0 : previousTurn;
            ReelSpan(turn,out var a,out var b);
            float extend=age<0 ? FoeRig.Ease(0,.68f,t) : 1-FoeRig.Ease(ReelTime,ReelTime+.36f,age);
            if (extend<.005f) return;
            var dir=Planar(b-attackOrigin);
            if (dir.sqrMagnitude<.01f) return;
            var tangent=Vector3.Cross(Vector3.up,dir)*Handedness;
            float lift=1-FoeRig.Ease(-.26f,0,age)+1-extend;
            float uncoil=FoeRig.Ease(-.32f,0,age);
            var ready=attackOrigin+dir*.94f-tangent*.47f+Vector3.up*1.41f;
            var tip=Vector3.Lerp(Feed,Vector3.Lerp(ready,b,uncoil),extend)+Vector3.up*(.79f*lift*extend);
            Cable(f,Feed,tip,dir,-tangent,lift,extend,hot);
            if (age<0 || turn>=1 || (a-b).sqrMagnitude<.001f) return;
            ReceiverParts.Spark(f,a,b,age*26,.064f,hot);
            for (int j=0;j<=3;j++)
            {
                var p=Vector3.Lerp(a,b,.12f+j*.26f);
                ReceiverParts.Spark(f,p-tangent*ReelRadius-dir*.19f,p+tangent*.17f+dir*.16f,j+age*28,.038f,hot);
            }
            ReceiverParts.Swarf(f,b,-tangent,Mathf.Repeat(age*5,1),8,hot);
            BounceLight(b,hot,Mathf.Sin(turn*Mathf.PI));
        }

        private void DrawRam(AttackSolids f,Color hot,float age,float t)
        {
            var face=port ? port.position : transform.position+Vector3.up*1.2f+facing*.7f;
            var side=transform.right;
            float load=age<0 ? FoeRig.Ease(.14f,.83f,t) : 1-FoeRig.Ease(ramStopTime,ramStopTime+.24f,age);
            for (int j=-1;j<=1 && load>.005f;j+=2)
            {
                var joint=receiver!=null ? receiver[j<0 ? "Talon0" : "Talon1"].position :
                    transform.position+side*(j*.77f)+facing*.45f+Vector3.up*.49f;
                var heel=joint+facing*(.18f+.21f*load);
                heel.y=stageFloor+.063f;
                var claw=Vector3.Lerp(joint,heel,load);
                var sleeve=Vector3.Lerp(joint,claw,.55f);
                BossCueMesh.Cord(f,joint,sleeve,.11f*load,ReceiverParts.Rubber);
                BossCueMesh.Cord(f,sleeve,claw,.074f*load,ReceiverParts.Brass);
                BossCueMesh.Cord(f,claw-facing*(.17f*load),claw+facing*(.08f*load),.067f*load,Socket);
                if (CombatVisuals.Density>.01f && load>.3f)
                    ReceiverParts.Spark(f,face+side*(j*.38f),joint,age*18+j,.032f*load,hot);
                if (age>=0 && age<ramStopTime && CombatVisuals.Density>.01f)
                {
                    ReceiverParts.Swarf(f,heel,-facing,Mathf.Repeat(age*5.7f+j*.14f,1),12,
                        new Color(1f,.79f,.43f));
                }
            }
            if (age>=ramStopTime && emitted>0)
            {
                float elapsed=age-ramStopTime;
                BounceLight(ramStop+facing*.97f,ReceiverParts.Brass,FoeRig.Beat(elapsed,0,.057f,.36f));
                f.Debris(ramStop+facing*.91f+Vector3.up*.23f,elapsed/.41f,
                    1.26f,.62f,.063f,2.1f,CombatVisuals.Details(18),Socket,ReceiverParts.Brass,stageFloor);
            }
        }
    }
}
