using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private int PrimaryBeats => (NoSignalPattern.BroadcastCount(Channel,false)+1)/2;
        private int VolleyBeats => PrimaryBeats+(Channel==3 ? 1 : 0);

        // Outer sockets release first. A separate pair heats up in the empty
        // sockets on the last channel, after the central valve has fired.
        private float VolleyBeat(int beat) => beat<PrimaryBeats ? beat*.165f : (PrimaryBeats-1)*.165f+.46f;

        private void TubeSocket(int count,int lane,bool answer,float load,out Vector3 p,out Vector3 dir)
        {
            var ray=NoSignalPattern.BroadcastDirection(NoSignalPattern.Ground(facing),count,lane,answer);
            dir=new Vector3(ray.x,0,ray.y);
            var center=port ? port.position : attackOrigin+Vector3.up*1.42f+facing*.69f;
            float offset=lane-(count-1)*.5f;
            p=center+dir*(.12f+.31f*load)+transform.right*(offset*.235f*load);
            p+=Vector3.up*((.095f*Mathf.Abs(offset)-.065f)*load);
        }

        private void StepVolley(float age)
        {
            while (emitted<VolleyBeats && age>=VolleyBeat(emitted))
            {
                int beat=emitted++;
                bool answer=beat==PrimaryBeats;
                int count=NoSignalPattern.BroadcastCount(Channel,answer);
                int first=answer ? 0 : beat;
                int last=count-1-first;
                lastKick=Time.time;
                broadcastOrigin=port ? port.position+facing*.22f : attackOrigin+Vector3.up*1.42f+facing*.91f;
                bool center=first==last;
                CameraFeedback?.Shake(center ? .051f : .032f);
                Play(broadcast,center ? .65f : .49f,answer ? .79f : .91f+beat*.117f);
                for (int i=first;i<=last;i+=Mathf.Max(1,last-first))
                {
                    TubeSocket(count,i,answer,1,out var p,out var dir);
                    float speed=5.0f+Channel*.56f+(answer ? .48f : 0);
                    shots?.SpawnEnemy(p,dir,gameObject,1f,speed,NoSignalPattern.BroadcastRange,2.4f,
                        HostileShot.Broadcast,NoSignalPattern.BroadcastRadius);
                }
            }
        }

        private void DrawTubes(AttackSolids f,Color hot,float age,float t)
        {
            int released=age<0 ? 0 : emitted;
            bool answer=released>=PrimaryBeats;
            int count=NoSignalPattern.BroadcastCount(Channel,answer);
            if (released<VolleyBeats)
            {
                for (int i=0;i<count;i++)
                {
                    int beat=answer ? PrimaryBeats : Mathf.Min(i,count-1-i);
                    if (beat<released) continue;
                    float open=answer ? FoeRig.Ease(VolleyBeat(beat)-.41f,VolleyBeat(beat)-.06f,age) :
                        age<0 ? FoeRig.Ease(.035f+beat*.11f,.71f+beat*.095f,t) : 1;
                    if (open<=.003f) continue;
                    float heat=FoeRig.Ease(-.28f,-.015f,age-VolleyBeat(beat));
                    float load=open*(.79f+.21f*heat);
                    TubeSocket(count,i,answer,load,out var p,out var dir);
                    var rim=answer ? CombatVisuals.Hazard(new Color(1f,.66f,.31f)) : hot;
                    var dye=Color.Lerp(ReceiverParts.Brass,rim,heat);
                    ReceiverParts.Tube(f,p,Quaternion.LookRotation(dir)*Quaternion.Euler(-24*(1-open),0,70*load),
                        NoSignalPattern.BroadcastRadius*open,Color.Lerp(Socket,rim,.15f+.51f*heat),dye);
                    if (heat>.05f && CombatVisuals.Density>.01f)
                    {
                        var pin=p-dir*.26f;
                        ReceiverParts.Spark(f,pin-transform.right*.09f,pin+transform.right*.09f,
                            age*28+i,.025f*heat,dye);
                    }
                }
            }
            if (released==0 || CombatVisuals.Density<=.01f) return;
            float elapsed=age-VolleyBeat(released-1);
            ReceiverParts.Swarf(f,broadcastOrigin,facing,elapsed/.29f,10,hot);
        }
    }
}
