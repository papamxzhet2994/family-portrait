using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private const float SweepTime = .57f, RetraceAt = 1.22f, HalfRow = .61f;
        private BossCueMesh voltage;
        private bool vertical, scanHit;
        private float lockLine, previousSweep;
        private static readonly Color Phosphor = new(.49f,.95f,1f);
        private static readonly Color Socket = new(.11f,.17f,.19f);

        private void TuneLines()
        {
            // The first pass crosses Adam's last position. The returning pair
            // brackets that same spot. At a wall we simply omit the outside row.
            vertical = Mathf.Abs(facing.z) > Mathf.Abs(facing.x);
            lockLine = vertical ? target.transform.position.x : target.transform.position.z;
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

        private void StepScan(float age)
        {
            if (age>=RetraceAt && emitted==1) LaunchScan(true);
            for (int i=-1; i<=1 && !scanHit; i++)
            {
                float start = i==0 ? 0 : RetraceAt;
                if (age < start || previousSweep>=start+SweepTime || !Row(i,out var a,out var b)) continue;
                float from = Mathf.Clamp01((previousSweep-start)/SweepTime);
                float to = Mathf.Clamp01((age-start)/SweepTime);
                var p = NoSignalPattern.Ground(target.transform.position);
                var oldHead = NoSignalPattern.Ground(Vector3.Lerp(a,b,from));
                var newHead = NoSignalPattern.Ground(Vector3.Lerp(a,b,to));
                if (ArenaLine.DistanceSquaredToSegment(p,oldHead,newHead)>HalfRow*HalfRow) continue;
                scanHit = true;
                target.ApplyDamage(1f,(b-a).normalized*2.35f,gameObject);
            }
            previousSweep = age;
        }

        private void DrawVoltage()
        {
            bool raster = state==State.RasterPass;
            if (!raster && (state is not (State.Warn or State.Attack) ||
                mode is not (NoSignalAttack.Scan or NoSignalAttack.Broadcast)))
            {
                voltage?.Clear();
                return;
            }

            voltage ??= new BossCueMesh(transform,"NO SIGNAL / line transformer");
            var form = voltage.Begin();
            float t = Mathf.Clamp01((Time.time-started)/(due-started));
            var hot = CombatVisuals.Hazard(Phosphor);
            Vector3 up = Vector3.up;
            if (raster)
            {
                var safe = NoSignalPattern.RasterSafe(broadcastBounds,rasterFirstLane,rasterPass);
                float z = NoSignalPattern.RasterCenter(broadcastBounds,RasterReverse,t);
                for (int i=0;i<2;i++)
                {
                    float l = i==0 ? broadcastBounds.xMin : safe.xMax;
                    float r = i==0 ? safe.xMin : broadcastBounds.xMax;
                    if (r-l < .03f) continue;
                    var a = new Vector3(l,stageFloor+.17f,z);
                    var b = new Vector3(r,stageFloor+.17f,z);
                    Discharge(form,a,b,hot,Time.time,1);
                }
            }
            else if (mode == NoSignalAttack.Scan)
            {
                float age = Time.time-started-(state==State.Warn ? due-started : 0f);
                for (int i=-1; i<=1; i++)
                {
                    if (i!=0 && age<SweepTime || !Row(i,out var a,out var b)) continue;
                    float clock = age-(i==0 ? 0 : RetraceAt);
                    if (clock>SweepTime) continue;
                    Vector3 dir = (b-a).normalized;
                    Vector3 side = Vector3.Cross(up,dir);
                    float progress = Mathf.Clamp01(clock/SweepTime);
                    var head = Vector3.Lerp(a,b,progress)+up*.11f;
                    float load = Mathf.InverseLerp(i==0 ? -1.14f : SweepTime-RetraceAt,0,clock);
                    for (int s=-1; s<=1; s+=2)
                    {
                        Vector3 edge = side*(s*HalfRow);
                        BossCueMesh.Cord(form,head+edge,b+edge+up*.11f,.027f+load*.018f,hot);
                        for (int j=1; j<=7; j++)
                        {
                            float u = j/8f;
                            if (u<=progress) continue;
                            var p = Vector3.Lerp(a,b,u)+up*.105f;
                            BossCueMesh.Cord(form,p+edge*.61f,p+dir*.24f,.033f,hot);
                        }
                    }
                    if (clock<0)
                    {
                        var pin = head+up*.38f;
                        BossCueMesh.Cord(form,head,pin,.112f,Socket);
                        form.Chip(pin,side*.17f,up*(.17f+load*.18f),dir*.21f,Socket,hot);
                    }
                    else
                    {
                        Discharge(form,head-side*HalfRow,head+side*HalfRow,hot,clock,1.43f);
                        form.Chip(head+up*.21f,side*.49f,up*.32f,dir*HalfRow,Socket,hot);
                        form.Debris(head,progress,.81f,.81f,.073f,4f,CombatVisuals.Details(9),Socket,hot,stageFloor);
                    }
                }
            }
            else
            {
                if (state==State.Warn)
                {
                    int count = NoSignalPattern.BroadcastCount(Channel,false);
                    var origin = new Vector3(broadcastOrigin.x,stageFloor+.14f,broadcastOrigin.z);
                    for (int i=0;i<count;i++)
                    {
                        var aim = NoSignalPattern.BroadcastDirection(NoSignalPattern.Ground(facing),count,i,false);
                        var ray = new Vector3(aim.x,0,aim.y);
                        var tip = origin+ray*(1.16f+.84f*t);
                        form.Chip(tip,Vector3.Cross(up,ray)*.085f,up*.15f,ray*.34f,Socket,hot);
                    }
                }
                // Compact muzzle effect. It does NOT signal a new area of damage.
                DrawBroadcastAperture(form, hot, t);
            }
            if (!raster && receiver!=null && CombatVisuals.Density>.01f &&
                (state==State.Warn || mode==NoSignalAttack.Scan && emitted==1))
            {
                var left = receiver["AntennaL"].position;
                var right = receiver["AntennaR"].position;
                var midpoint = (left+right)*.5f+up*(.62f+.34f*t);
                form.Arc(left,midpoint,right,.06f,Socket,hot);
                form.Arc(left,midpoint+up*.24f,right,.035f,hot,hot);
            }
            voltage.Upload();
        }

        private void DrawBroadcastAperture(AttackSolids form, Color hot, float warning)
        {
            if (CombatVisuals.Density <= .01f || facing.sqrMagnitude < .01f)
                return;
            Vector3 axis = facing.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, axis).normalized;
            bool fired = state == State.Attack;
            float age = Time.time - started - (fired && emitted > 1 ? .30f : 0f);
            float travel = fired ? Mathf.Clamp01(age / .26f) : 0f;
            float envelope = fired ? (1f - travel) : Mathf.SmoothStep(.35f, 1f, warning);
            if (envelope <= .015f)
                return;
            float flash = AccessibilitySettings.FlashIntensity;
            int arcs = CombatVisuals.Details(3, 1);
            // The arc occupies a short distance in front of the screen and
            // remains distinct from the on-floor projectile direction markers.
            float size = fired ? Mathf.Lerp(.32f, .82f, travel) : Mathf.Lerp(.76f, .29f, warning);
            float distance = fired ? Mathf.Lerp(.06f, .78f, travel) : Mathf.Lerp(.30f, .07f, warning);
            float strength = Mathf.Lerp(.50f, 1f, flash);
            Color warm = CombatVisuals.Hazard(new Color(.82f, .68f, .40f));
            for (int arc = 0; arc < arcs; arc++)
            {
                float radius = size * (1f - arc * .17f);
                Vector3 center = broadcastOrigin + axis * (distance + arc * .13f);
                center.y = Mathf.Max(stageFloor + radius * .65f + .12f, center.y);
                // Open horizontal gaps make the silhouette read like a broadcast
                // from the CRT rather than a solid expanding damage circle.
                for (int half = 0; half < 2; half++)
                {
                    float baseAngle = half * Mathf.PI + .20f + arc * .12f;
                    const int steps = 9;
                    for (int j = 0; j <= steps; j++)
                    {
                        float u = j / (float)steps;
                        float theta = baseAngle + u * (Mathf.PI - .40f);
                        Vector3 point = center + side * (radius * Mathf.Cos(theta)) +
                            Vector3.up * (radius * .63f * Mathf.Sin(theta));
                        Vector3 tangent = -side * Mathf.Sin(theta) +
                            Vector3.up * (.63f * Mathf.Cos(theta));
                        float thickness = (.014f + .019f * Mathf.Sin(Mathf.PI * u)) *
                            envelope * strength;
                        form.Ring(point, tangent, thickness,
                            Color.Lerp(Socket, arc == 0 ? hot : warm, Mathf.Sin(Mathf.PI * u) * .85f),
                            j == 0, j == steps, .72f);
                    }
                }
            }
        }

        private static void Discharge(AttackSolids form, Vector3 a, Vector3 b, Color hot, float age, float height)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt((b-a).magnitude/.23f),8,56);
            BossCueMesh.Cord(form,a,b,.065f,Socket);
            for (int j=0; j<=steps; j++)
            {
                float u = (float)j/steps;
                float wave = .22f+.12f*Mathf.Sin(age*14+u*18)+.14f*Mathf.Cos(j*2.87f-age*11);
                var p = Vector3.Lerp(a,b,u)+Vector3.up*(wave*height);
                form.Ring(p,b-a,.068f,hot,j==0,j==steps,.79f);
                if (j%3==0)
                    form.Chip(p,Vector3.right*.075f,Vector3.up*(.23f+.34f*wave),Vector3.forward*.074f,Socket,hot);
            }
        }
    }
}
