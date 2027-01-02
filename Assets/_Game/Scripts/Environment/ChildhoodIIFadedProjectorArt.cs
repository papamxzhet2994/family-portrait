using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // The only lying Stage04 cart in the second floor's faded projection room.
    // Art and beam share the measured native optical pose; no new light, gameplay
    // marker, screen, reward, or room route is created.
    internal static class ChildhoodIIFadedProjectorArt
    {
        internal const string RoomId="ch2-faded-projection";
        internal const string VisualName="Upright faded projector visual";
        internal const string BeamName="Faded projector optical air";
        internal const string Resource="ChildhoodIIFadedProjector/";
        internal static readonly Vector3 LensLip=new(-.085811764f,.867466927f,-.212300703f);
        internal static readonly Vector3 LensDirection=new(-.703154624f,.128858089f,-.699263275f);
        private static readonly Vector3 OldSize=new(.69f,.533f,1.0053467f), OldCenter=new(0f,-.0115f,.50332665f);
        internal static readonly Vector3 UprightSize=new(.69f,1.0053467f,.533f), UprightCenter=new(0f,.50332665f,.0115f);

        internal static bool Install(Transform environment, string roomId) => Fit(environment, roomId, true);

        // Special rooms inherit the cart but do not play the slide event.
        internal static bool InstallUnlit(Transform environment, string roomId) => Fit(environment, roomId, false);

        private static bool Fit(Transform environment, string roomId, bool projection)
        {
            if (!environment || roomId!=RoomId) return false;
            Transform cart=null,screen=null;
            foreach(Transform t in environment.GetComponentsInChildren<Transform>(true))
            {
                if (t.name=="SlideProjectorCart") { if (cart) return false; cart=t; }
                else if (t.name=="Blank projection patch") { if (screen) return false;screen=t; }
            }
            if (!cart || !screen || !cart.gameObject.activeSelf || !screen.gameObject.activeSelf) return false;
            if (cart.Find(VisualName)) return (environment.Find(BeamName)!=null)==projection;
            if (!cart.TryGetComponent(out MeshRenderer previous) || !previous.enabled ||
                !cart.TryGetComponent(out BoxCollider box) || !box.enabled || box.isTrigger ||
                !cart.TryGetComponent(out MeshFilter oldMesh) || !oldMesh.sharedMesh ||
                Vector3.Distance(box.size,OldSize)>.002f || Vector3.Distance(box.center,OldCenter)>.002f ||
                cart.GetComponentsInChildren<Collider>(true).Length!=1) return false;
            var baseMesh=Resources.Load<Mesh>(Resource+"CartNative");
            var headMesh=Resources.Load<Mesh>(Resource+"OpticalHeadNative");
            var material=Resources.Load<Material>("ChildhoodIFurniture/SlideProjectorCart/FP_SlideProjectorCart");
            if (!baseMesh || !headMesh || !material || baseMesh.subMeshCount!=1 || headMesh.subMeshCount!=1 ||
                !material.shader || material.shader.name=="Hidden/InternalErrorShader") return false;
            Bounds visual=baseMesh.bounds;visual.Encapsulate(headMesh.bounds);
            if (Vector3.Distance(visual.min,new Vector3(-.345f,.00065323f,-.2550001f))>.002f ||
                Vector3.Distance(visual.max,new Vector3(.345f,1.00600004f,.25759557f))>.002f) return false;
            // Measure the actual front surface of the existing unit cube patch;
            // aim at the wall face nearest the cart, not at a new floating image.
            Vector3 from=cart.TransformPoint(LensLip);
            Vector3 to=screen.TransformPoint(new Vector3(0f,0f,-.5f));
            Vector3 axis=cart.TransformVector(LensDirection).normalized;
            Vector3 ray=to-from;
            if (ray.sqrMagnitude<.04f || ray.sqrMagnitude>16f || Vector3.Angle(axis,ray)>1f) return false;
            Vector3 across=screen.TransformVector(new Vector3(.5f,0f,0f));
            Vector3 up=screen.TransformVector(new Vector3(0f,.5f,0f));
            var holder=new GameObject(VisualName);holder.layer=cart.gameObject.layer;holder.transform.SetParent(cart,false);
            AddPart(holder.transform,"Cart",baseMesh,material,previous);
            AddPart(holder.transform,"OpticalHead",headMesh,material,previous);
            var lip=new GameObject("Optical lens lip");lip.transform.SetParent(holder.transform,false);lip.transform.localPosition=LensLip;
            lip.transform.localRotation=Quaternion.LookRotation(LensDirection,Vector3.up);
            if (projection && !FamilySlideProjectorLight.InstallFadedProjection(environment,BeamName,from,ray,across,up))
            {
                holder.SetActive(false);
                if(Application.isPlaying) Object.Destroy(holder);else Object.DestroyImmediate(holder);
                return false;
            }
            // Only after the complete visual + optical effect succeeded: rotate the
            // legacy Z-up collision envelope onto upright Y, leaving actual root,
            // layer, collider identity/material/flags and every other collider intact.
            box.size=UprightSize;box.center=UprightCenter;previous.enabled=false;
            return true;
        }
        private static void AddPart(Transform holder,string name,Mesh mesh,Material mat,MeshRenderer previous)
        {
            var node=new GameObject(name);node.layer=holder.gameObject.layer;node.transform.SetParent(holder,false);
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=node.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=previous.shadowCastingMode;r.receiveShadows=previous.receiveShadows;
            r.lightProbeUsage=previous.lightProbeUsage;r.reflectionProbeUsage=previous.reflectionProbeUsage;
            r.renderingLayerMask=previous.renderingLayerMask;
        }
    }
}
