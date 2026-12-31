using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // Art only. The already measured original prop defines the exact fitted envelope,
    // pose, collision, source lookup, checkpoint and attack mechanics.
    internal static class ChildhoodIIHazardArt
    {
        internal const string Resource="ChildhoodIIHazardModels/";
        internal const string DetailRoot="Hazard model authored detail";
        private static string ModelId(string source) => source switch
        {
            "Signal bundle"=>"WireJunction",
            "Rounded CRT with mute dial"=>"FaultCRT",
            "Wonky armoire"=>"FallingArmoire",
            "Tall pendulum cabinet"=>"PendulumCabinet",
            "Wall mirror splinter"=>"FracturedMirror",
            "Toy wind-up snail"=>"WindupSnail",
            "Soft toy loop"=>"SplitToy",
            "Chair without back"=>"SlidingChair",
            "Hollow nightstand"=>"SlidingNightstand",
            "Long tuning receiver"=>"FaultReceiver",
            "Hall sequence meter"=>"SequenceMeter",
            _=>null
        };
        private static string RequiredPart(string source)=>source switch
        {
            "Rounded CRT with mute dial"=>"Convex cold glass",
            "Wall mirror splinter"=>"Mirror sliver",
            "Toy wind-up snail"=>"Spiral",
            "Soft toy loop"=>"Split seam",
            _=>null
        };

        // Called only by BuildHazardArt after the original copied source was fitted.
        // Old renderers remain available if a resource is absent. A replacement is committed
        // only after every mesh/material + critical anchor and the complete fitted bounds validate.
        internal static bool TryReplace(string source, Transform sizing, Bounds raw)
        {
            if(!sizing||sizing.Find(DetailRoot)||raw.size.x<.0001f||raw.size.y<.0001f||raw.size.z<.0001f)
                return false;
            string id=ModelId(source);
            if(id==null)return false;
            var prefab=Resources.Load<GameObject>(Resource+id);
            if(!prefab||prefab.GetComponentsInChildren<Collider>(true).Length!=0||
               prefab.GetComponentsInChildren<Rigidbody>(true).Length!=0||
               prefab.GetComponentsInChildren<Light>(true).Length!=0||
               prefab.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)return false;
            var renderers=prefab.GetComponentsInChildren<MeshRenderer>(true);
            string anchor=RequiredPart(source);
            if(renderers.Length!=(anchor==null?1:2)||!renderers.All(Valid)||
               (anchor!=null&&renderers.Count(r=>r.name==anchor)!=1))return false;
            if(!Measure(prefab.transform,renderers,out Bounds normalized)||
               Vector3.Distance(normalized.min,new Vector3(-.5f,0f,-.5f))>.00001f||
               Vector3.Distance(normalized.max,new Vector3(.5f,1f,.5f))>.00001f)return false;
            var old=sizing.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
            if(old.Length==0)return false;
            var detail=Object.Instantiate(prefab,sizing,false);
            detail.name=DetailRoot;
            detail.transform.localPosition=new Vector3(raw.center.x,raw.min.y,raw.center.z);
            detail.transform.localRotation=Quaternion.identity;
            detail.transform.localScale=raw.size;
            var added=detail.GetComponentsInChildren<MeshRenderer>(true);
            if(!Measure(sizing,added,out Bounds fitted)||
               Vector3.Distance(fitted.min,raw.min)>.00006f||
               Vector3.Distance(fitted.max,raw.max)>.00006f)
            {
                detail.SetActive(false);
                if(Application.isPlaying)Object.Destroy(detail);else Object.DestroyImmediate(detail);
                return false;
            }
            // Retain original room lighting and shadow mode; no new light/collider.
            bool casts=old.Any(r=>r.shadowCastingMode!=ShadowCastingMode.Off);
            bool receives=old.Any(r=>r.receiveShadows);
            foreach(var renderer in added)
            {
                renderer.shadowCastingMode=casts?ShadowCastingMode.On:ShadowCastingMode.Off;
                renderer.receiveShadows=receives;
                renderer.lightProbeUsage=LightProbeUsage.Off;
            }
            foreach(var renderer in old)renderer.enabled=false;
            return true;
        }

        private static bool Valid(MeshRenderer r)
        {
            if(!r||!r.enabled||!r.TryGetComponent(out MeshFilter f)||!f.sharedMesh)return false;
            Mesh m=f.sharedMesh;
            return m.HasVertexAttribute(VertexAttribute.Normal)&&m.HasVertexAttribute(VertexAttribute.Tangent)&&
                m.HasVertexAttribute(VertexAttribute.TexCoord0)&&r.sharedMaterials.Length==m.subMeshCount&&
                r.sharedMaterials.All(p=>p&&p.shader&&p.shader.name=="Universal Render Pipeline/Lit"&&p.GetTexture("_BaseMap")&&p.GetTexture("_BumpMap"));
        }
        private static bool Measure(Transform root,MeshRenderer[] renderers,out Bounds bounds)
        {
            bounds=default;bool found=false;
            foreach(var renderer in renderers)
            {
                if(!renderer||!renderer.TryGetComponent(out MeshFilter f)||!f.sharedMesh)return false;
                Matrix4x4 projection=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
                Bounds b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    Vector3 e=b.extents;Vector3 v=projection.MultiplyPoint3x4(b.center+new Vector3(
                        (i&1)==0?-e.x:e.x,(i&2)==0?-e.y:e.y,(i&4)==0?-e.z:e.z));
                    if(found)bounds.Encapsulate(v);else{bounds=new Bounds(v,Vector3.zero);found=true;}
                }
            }
            return found;
        }
    }
}
