using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class NoSignalBoss
    {
        private FoeRig receiver;
        internal Transform CablePlug => receiver?["Plug"];
        private static readonly string[] Legs = { "Spider0","Spider1","Spider2","Spider3","Spider4" };
        private static readonly string[] Tips = { "Talon0","Talon1","Talon2","Talon3","Talon4" };

        private void PoseReceiver(float step, float hum, float squat, float rear, float coil, float lash,
            float raised, float scan, float kick, float sag, float tuning, float fall)
        {
            // Cabinet and screen are rigid. Put the pitch on the chassis and counter-rotate the legs.
            var rig = receiver;
            float nod = 8*rear-12*raised-8*squat-8*kick+9*sag-9*tuning+14*fall-5*hitPose;
            rig.Turn("Cabinet",nod,-12*coil+11*lash+scan,-4*step+2*hum+10*fall);
            rig.Turn("AntennaL",8*hum-22*kick+14*squat,-11*step,-19*raised+17*tuning+24*fall);
            rig.Turn("AntennaR",-6*hum-28*kick+12*squat,9*step,22*raised-12*tuning-22*fall);
            float jiggle = Mathf.Sin((Time.time-lastKick)*25f)*kick;
            rig.Turn("Wires",8*step+11*jiggle,6*hum,9*coil-11*lash);
            // Take up the slack from the base. The plug overtakes the loop on the release.
            rig.Turn("Cable",-31*coil+47*lash+9*step+24*fall,23*coil-36*lash,-13*raised+14*coil);
            rig.Turn("Loop",16*coil+27*lash-11*step,17*coil-22*lash,-13*hum+15*fall);
            rig.Turn("Plug",-21*coil+20*jiggle+12*hum,-19*step+31*lash,8*hum+21*raised);
            for (int i=0;i<Legs.Length;i++)
            {
                float side = i is 0 or 4 ? -1 : 1;
                float cycle = gait+i*2.51f;
                float swing = Mathf.Sin(cycle)*strideWeight;
                float lift = Mathf.Max(0,Mathf.Cos(cycle))*strideWeight;
                float splay = 18*squat + 21*raised + 31*fall;
                rig.Turn(Legs[i],-nod+19*swing+7*rear,side*12*swing,side*(splay+13*lift-8*kick)-9*step);
                rig.Turn(Tips[i],-12*swing,0,-side*(splay*.83f+20*lift-18*kick));
            }
        }
    }
}
