using UnityEngine;
namespace FamilyPortrait.Cinematics
{
    // The approach is now a complete Blender clip. This helper remains only for
    // the existing planted feet during the later conversation, hug and departure.
    internal static class AlbumHallWalk
    {
        internal const float NeutralPelvis=.873254f, FlatAnkle=.083146f;
        internal static void Foot(AlbumRig rig,AlbumRig.Limb leg,Vector3 ankle,float roll,float yaw,Quaternion neutralFacingFoot)
        {
            Vector3 direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            leg.Solve(ankle,direction);rig.Keep(leg.End);
            Quaternion flat=Quaternion.LookRotation(direction,Vector3.up)*neutralFacingFoot;
            leg.End.rotation=Quaternion.AngleAxis(roll,Vector3.Cross(Vector3.up,direction))*flat;
        }
    }
}