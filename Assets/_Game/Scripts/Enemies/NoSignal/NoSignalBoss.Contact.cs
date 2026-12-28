using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private const float RamTime=.56f, ReelTime=1.65f, ReelRadius=.42f;
        private float ramLength, ramStopTime, ramSetback, previousTurn;
        private Vector3 ramStop;
        private bool contactSpent;
        private float Handedness => ((index+offset+(index+offset)/6)&1)==0 ? 1f : -1f;

        private float AttackTime => mode switch
        {
            NoSignalAttack.Ram => RamTime+.43f,
            NoSignalAttack.Reel => ReelTime+.36f,
            NoSignalAttack.Scan => RetraceAt+SweepTime+.15f,
            NoSignalAttack.Broadcast => VolleyBeat(VolleyBeats-1)+.34f,
            NoSignalAttack.Cable => WhipFall+LashEnd+(Channel==3 ? NoSignalPattern.CableEchoDelay : 0f),
            _ => .68f
        };

        // Stop at the first wall along the locked heading. Clamping endpoints on
        // both axes separately would steer the cabinet sideways near a corner.
        private float Reach(Vector3 dir,float length,float margin)
        {
            var area=Rect.MinMaxRect(arena.min.x+margin,arena.min.z+margin,arena.max.x-margin,arena.max.z-margin);
            return ArenaLine.Travel(area,NoSignalPattern.Ground(attackOrigin),NoSignalPattern.Ground(dir),length);
        }

        private void BeginContact()
        {
            previousTurn=0;
            contactSpent=false;
            lastKick=Time.time;
            Play(mode==NoSignalAttack.Ram ? tuning : cable,.73f,mode==NoSignalAttack.Ram ? .74f : .86f);
        }

        private void Touch(Vector3 start,Vector3 end,float radius,Vector3 impulse)
        {
            if (contactSpent || target==null || target.IsDead) return;
            if (ArenaLine.DistanceSquaredToSegment(NoSignalPattern.Ground(target.transform.position),
                    NoSignalPattern.Ground(start),NoSignalPattern.Ground(end))>radius*radius) return;
            contactSpent=true;
            target.ApplyDamage(1f,impulse,gameObject);
        }

        private void StepRam(float age)
        {
            if (emitted!=0)
            {
                // Once the cabinet has bottomed out, the feet catch and push
                // the body back. This part of the movement is harmless.
                float rebound=FoeRig.Ease(.035f,.37f,age-ramStopTime);
                float remain=ramSetback*rebound-Vector3.Dot(ramStop-transform.position,facing);
                if (body.enabled && remain>.0001f) body.Move(-facing*remain);
                return;
            }
            float t=FoeRig.Ease(0,RamTime,age);
            var prior=transform.position;
            float distance=ramLength*t-Vector3.Dot(prior-attackOrigin,facing);
            var flags=distance>0 && body.enabled ? body.Move(facing*distance) : CollisionFlags.None;
            // Sweep only the actual travel, including the front lip of the glass.
            var lip=facing*.59f;
            Touch(prior+lip,transform.position+lip,.98f,facing*3.65f);
            bool blocked=(flags&CollisionFlags.Sides)!=0 &&
                Vector3.Dot(transform.position-prior,facing)<distance*.56f;
            if (age<RamTime && !blocked) return;
            emitted=1;
            ramStop=transform.position;
            ramStopTime=Mathf.Min(age,RamTime);
            ramSetback=Mathf.Clamp(Vector3.Dot(ramStop-attackOrigin,facing)*.21f,0,.68f);
            due=started+ramStopTime+.43f;
            lastKick=Time.time;
            Play(powerOff,.65f,1.31f);
            CameraFeedback?.Shake(.108f);
        }

        private void ReelSpan(float turn,out Vector3 a,out Vector3 b)
        {
            var dir=Quaternion.AngleAxis(Handedness*(360f*turn-112f),Vector3.up)*facing;
            var center=attackOrigin+Vector3.up*.29f;
            // Slack disappears into the cabinet during the last half-turn.
            float reach=Reach(dir,4.68f-1.37f*FoeRig.Ease(.49f,1f,turn),.18f);
            a=center+dir*Mathf.Min(reach,2.24f);
            b=center+dir*reach;
        }

        private void StepReel(float age)
        {
            if (previousTurn>=1) return;
            float turn=FoeRig.Ease(0,ReelTime,age);
            // Sample the intervening arc as well as the tip to cover slow frames.
            int steps=Mathf.Max(1,Mathf.CeilToInt((turn-previousTurn)*72));
            for (int j=0;j<=steps && !contactSpent;j++)
            {
                ReelSpan(Mathf.Lerp(previousTurn,turn,(float)j/steps),out var a,out var b);
                if ((b-a).sqrMagnitude<.001f) continue;
                Touch(a,b,ReelRadius,Vector3.Cross(Vector3.up,(b-a).normalized)*(Handedness*2.7f));
            }
            if (previousTurn<.31f && turn>=.31f) Play(cable,.58f,1.23f);
            if (turn>=1)
            {
                lastKick=Time.time;
                Play(tuning,.5f,1.27f);
            }
            previousTurn=turn;
        }
    }
}
