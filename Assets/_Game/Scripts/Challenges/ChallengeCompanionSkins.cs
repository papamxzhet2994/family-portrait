using UnityEngine;

namespace FamilyPortrait.Challenges
{
    // A build-time reference keeps the original meshes and imported materials shared with the apartment.
    public sealed class ChallengeCompanionSkins : ScriptableObject
    {
        [SerializeField] private GameObject[] toys;
        [SerializeField] private Vector3[] sourceRotation;

        internal GameObject Pick(int index, out Quaternion orientation)
        {
            orientation = Quaternion.identity;
            if (toys == null || toys.Length == 0)
                return null;
            int slot = index % toys.Length;
            if (sourceRotation != null && slot < sourceRotation.Length)
                orientation = Quaternion.Euler(sourceRotation[slot]);
            return toys[slot];
        }
    }
}
