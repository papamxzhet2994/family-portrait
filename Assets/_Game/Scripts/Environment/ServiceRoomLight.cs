using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class ServiceRoomLight : MonoBehaviour
    {
        [SerializeField] private ApartmentLook look;
        [SerializeField] private Texture2D grille;

        private void Awake()
        {
            if (!look || !look.rig || !grille) return;
            var rig = Instantiate(look.rig,transform,false);
            rig.GetComponent<Volume>().enabled = false; // Use the room's own grade.
            rig.StageProjection(new Vector3(7.5f,3.55f,6.95f),new Vector3(2.94f,2.85f,2.91f),
                new Vector3(-1.85f,.1f,-.35f),new Color(.44f,.69f,.76f),grille,14f,55f);
        }
    }
}
