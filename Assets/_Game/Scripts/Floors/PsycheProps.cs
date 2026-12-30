using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    internal static class PsycheProps
    {
        private static readonly int Warm = Shader.PropertyToID("_Warm");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Contact = Shader.PropertyToID("_Contact");
        private static readonly int WorldShadow = Shader.PropertyToID("_WorldShadow");

        internal static Transform Place(Transform parent, string name, Vector3 position, bool warm,
            float rotation = 0f, float size = 1f)
        {
            var prefab = Resources.Load<GameObject>("PsycheRooms/" + name);
            if (!prefab)
            {
                Debug.LogWarning($"Missing psyche room model {name}", parent);
                return Stage04BossSculpt.Joint(parent, name, position);
            }
            var part = Object.Instantiate(prefab, parent, false);
            part.name = name;
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, rotation, 0));
            part.transform.localScale = Vector3.one * size;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(Warm, warm ? 1f : .03f);
            foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.SetPropertyBlock(properties);
            }
            return part.transform;
        }

        // Exact second-floor visual slots only. Keep the existing imported root,
        // station anchor, item animation and two interaction points unchanged.
        // Old train is a two-car blocky mesh; the approved locomotive retains
        // realistic proportions by fitting uniformly, never elongating it.
        internal const string ApprovedToyVisual = "Approved Psyche toy visual";
        internal static bool FitApprovedConsolationToy(Transform part,Transform station,Transform art)
        {
            if(!part||!station||!art||part.parent!=station||part.Find(ApprovedToyVisual))return false;
            bool rabbit=part.name=="Rabbit";
            if(!rabbit&&part.name!="ToyTrain")return false;
            var expected=rabbit?new Vector3(.589764f,1.013245f,.538755f):new Vector3(1.78107f,.611528f,.60705f);
            var expectedModel=rabbit?new Vector3(.288f,.490575f,.206302f):new Vector3(.341f,.264f,.2205f);
            var existing=part.GetComponentsInChildren<MeshRenderer>(true);
            if(existing.Length!=1||part.GetComponentsInChildren<Collider>(true).Length!=0||
                !ChildhoodIFurnitureArt.TryBounds(part,out Bounds target)||!Close(target.size,expected,.035f))
                return false;
            var asset=Resources.Load<GameObject>(ChildhoodIFurnitureArt.ModelPath(rabbit?"SockRabbit":"WoodToyTrain"));
            if(!asset||asset.GetComponentsInChildren<Collider>(true).Length!=0||
                asset.GetComponentsInChildren<MonoBehaviour>(true).Length!=0||
                asset.GetComponentsInChildren<Light>(true).Length!=0)return false;

            var holder=new GameObject(ApprovedToyVisual);holder.layer=part.gameObject.layer;
            holder.transform.SetParent(part,false);
            bool installed=false;
            try
            {
                var model=Object.Instantiate(asset,holder.transform,false);
                model.name="Shared approved model";
                // The old engine points toward +X; the shared locomotive faces
                // -Z in Unity. Preserve its direction, not its old box length.
                Quaternion yaw=Quaternion.Euler(0,rabbit?0f:-90f,0);
                model.transform.SetLocalPositionAndRotation(yaw*asset.transform.localPosition,
                    yaw*asset.transform.localRotation);
                model.transform.localScale=asset.transform.localScale;
                foreach(Transform child in model.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer=holder.layer;
                if(!ChildhoodIFurnitureArt.TryBounds(holder.transform,out Bounds source)||
                    !Close(source.size,expectedModel,.018f))return false;
                Vector3 ratio=new(target.size.x/source.size.x,target.size.y/source.size.y,target.size.z/source.size.z);
                float fit=Mathf.Min(ratio.x,ratio.y,ratio.z);
                if(!Finite(fit)||fit<1.8f||fit>2.6f)return false;
                holder.transform.localScale=Vector3.one*fit;
                Vector3 position=new(target.center.x-fit*source.center.x,target.min.y-fit*source.min.y,
                    target.center.z-fit*source.center.z);

                // Inspected the actual Blender mesh contacts, not just envelopes.
                // The old placements straddle the blanket edge. A 12cm inner
                // shift seats the plush entirely on the quilt; a 25cm front
                // shift puts all four sets of locomotive wheels on rug/floor.
                // The authored slot/root remains exactly as shipped.
                position+=part.InverseTransformVector(station.TransformVector(
                    Vector3.forward*(rabbit?.12f:-.25f)));
                float supportY;
                if(rabbit)
                {
                    if(!station.Find("QuiltRest"))return false;
                    // Real quilt rays at the plush's shifted sole reach .1195m
                    // above the station floor. 5mm allowance avoids cloth clipping.
                    supportY=station.TransformPoint(Vector3.up*.1245f).y;
                }
                else
                {
                    supportY=station.position.y+.006f;
                    var braid=art.Find("Braid");
                    if(braid&&ChildhoodIFurnitureArt.TryBounds(braid,out Bounds rug))
                    {
                        Vector3 local=braid.InverseTransformPoint(part.TransformPoint(
                            position+new Vector3(source.center.x*fit,source.min.y*fit,source.center.z*fit)));
                        float u=(local.x-rug.center.x)/rug.extents.x,v=(local.z-rug.center.z)/rug.extents.z;
                        if(u*u+v*v<.95f)
                            supportY=braid.TransformPoint(new Vector3(local.x,rug.max.y,local.z)).y+.004f;
                    }
                }
                float bottomY=part.TransformPoint(new Vector3(0,position.y+fit*source.min.y,0)).y;
                float vertical=part.TransformVector(Vector3.up).y;
                if(vertical<.5f||vertical>1.5f)return false;
                position.y+=(supportY-bottomY)/vertical;
                if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z))return false;
                holder.transform.localPosition=position;
                if(!ChildhoodIFurnitureArt.TryBounds(holder.transform,out _))return false;
                SetStationShadows(holder.transform,true);
                foreach(var renderer in existing)renderer.enabled=false;
                installed=true;
                return true;
            }
            finally
            {
                if(!installed)
                {
                    holder.SetActive(false);
                    if(Application.isPlaying)Object.Destroy(holder);else Object.DestroyImmediate(holder);
                }
            }

            static bool Close(Vector3 a,Vector3 b,float e)=>Mathf.Abs(a.x-b.x)<=e&&Mathf.Abs(a.y-b.y)<=e&&Mathf.Abs(a.z-b.z)<=e;
            static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        }

        // Every other Psyche model still uses its existing shadowless styling.
        // Receive-only on the quilt's floor rug; actual caster pass only on
        // the selected volume, never on film, photos, thin cables or portals.
        internal static void SetStationShadows(Transform part,bool cast)
        {
            if(!part)return;
            var block=new MaterialPropertyBlock();
            foreach(var renderer in part.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!renderer.enabled)continue;
                renderer.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
                renderer.receiveShadows=true;
                if(renderer.sharedMaterial&&renderer.sharedMaterial.HasProperty(WorldShadow))
                {
                    renderer.GetPropertyBlock(block);
                    block.SetFloat(WorldShadow,.55f);
                    renderer.SetPropertyBlock(block);
                    block.Clear();
                }
            }
        }

        // A feathered floor shadow and light falloff keep these small objects grounded
        // even in rooms that already use the full local-light budget.
        internal static void Spill(Transform parent, Vector3 position, Vector2 size, Color light, float shadow)
        {
            var surface = Stage04BossSculpt.Joint(parent, "Reflected light", position);
            surface.localRotation = Quaternion.Euler(90f, 0, 0);
            surface.localScale = new Vector3(size.x, size.y, 1);
            var mesh = new Mesh { name = "Pool", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f),
                new Vector3(.5f,.5f), new Vector3(-.5f,.5f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var owner = parent.GetComponentInParent<Stage04BossMeshLease>(true);
            if (!owner) owner = surface.gameObject.AddComponent<Stage04BossMeshLease>();
            owner.Own(mesh);
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("PsycheRooms/LampSpill");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(Tint, light);
            block.SetFloat(Contact, shadow);
            renderer.SetPropertyBlock(block);
        }

        internal static Color Lamp(bool warm, bool red = true) => warm
            ? new Color(1f, .57f, .22f, .26f) : red ? new Color(.93f, .15f, .06f, .24f)
                : new Color(.17f, .61f, .78f, .19f);
    }
}
