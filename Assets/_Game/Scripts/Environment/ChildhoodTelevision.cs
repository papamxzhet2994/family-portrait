using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class ChildhoodTelevision : MonoBehaviour
    {
        [SerializeField] private GameObject picture;
        [SerializeField] private Light spill;
        [SerializeField] private AudioClip switchClick;
        [SerializeField, Min(.1f)] private float reach = 1.95f;

        public bool IsOn { get; private set; }
        internal string ActionLabel => IsOn ? "Выключить ТВ" : "Включить ТВ";

        internal bool InRange(Vector3 position, out float distance)
        {
            Vector3 offset = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
            distance = offset.sqrMagnitude;
            // Face is local -Z; allow access from the sides, not through the back or the wall.
            return isActiveAndEnabled && picture != null && distance <= reach * reach &&
                Vector3.Dot(offset, transform.forward) <= .12f;
        }

        // Reuse the curved, UV-mapped glass from the intro TV. The original picture
        // object retains its shader, IsOn toggle, save identity, and spill light.
        internal bool TryConfigurePictureGlass(MeshRenderer glass)
        {
            if (glass == null || picture == null ||
                !glass.TryGetComponent(out MeshFilter glassFilter) ||
                glassFilter.sharedMesh == null || glassFilter.sharedMesh.subMeshCount != 1 ||
                !glassFilter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) ||
                !picture.TryGetComponent(out MeshFilter pictureFilter) ||
                !picture.TryGetComponent(out MeshRenderer pictureRenderer) ||
                pictureRenderer.sharedMaterial == null || glass.transform.parent == null)
                return false;

            var cabinet = glass.transform.parent.Find("Cabinet");
            if (cabinet == null || !cabinet.TryGetComponent(out MeshFilter cabinetFilter) ||
                cabinetFilter.sharedMesh == null)
                return false;
            bool facePositive = glassFilter.sharedMesh.bounds.center.z > cabinetFilter.sharedMesh.bounds.center.z;
            Vector3 faceDirection = facePositive ? Vector3.forward : Vector3.back;

            // Both renderers use exactly the same mesh; shift toward the real
            // physical glass face in mesh coordinates to avoid depth fighting.
            pictureFilter.sharedMesh = glassFilter.sharedMesh;
            picture.transform.SetParent(glass.transform.parent, false);
            picture.transform.localRotation = glass.transform.localRotation;
            picture.transform.localScale = glass.transform.localScale;
            picture.transform.localPosition = glass.transform.localPosition +
                glass.transform.localRotation * faceDirection * .0015f;

            // World-correct new screen centre; preserve original light range,
            // intensity, colour, shadow settings and offset relative to the TV.
            if (spill != null)
            {
                Bounds bounds = glassFilter.sharedMesh.bounds;
                Vector3 front = new Vector3(bounds.center.x, bounds.center.y, facePositive ? bounds.max.z : bounds.min.z);
                Vector3 screenLocal = transform.InverseTransformPoint(glass.transform.TransformPoint(front));
                spill.transform.position = transform.TransformPoint(screenLocal + new Vector3(0, .04f, -.39f));
            }
            return true;
        }

        internal void Toggle()
        {
            RestoreCheckpointState(!IsOn);
            Stage02Audio.Active?.PlayPropCue(switchClick, transform.position);
        }

        internal void RestoreCheckpointState(bool value)
        {
            IsOn = value;
            if (picture != null)
                picture.SetActive(value);
            if (spill != null)
                spill.enabled = value;
        }
    }
}