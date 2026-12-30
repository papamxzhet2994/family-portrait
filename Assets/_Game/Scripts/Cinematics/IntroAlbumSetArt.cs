using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // Private intro visuals only. Existing stage transforms, table props, lights,
    // colliders, cameras and actors are never moved by this pass.
    internal static class IntroAlbumSetArt
    {
        private const string Furniture = "ChildhoodIFurniture/";
        private const string SetArt = "FamilyAlbumCut/SetArt/";
#if UNITY_EDITOR
        // The photo backlot is intentionally destroyed as soon as its final
        // camera print is baked. Inspect the live fitted stage before that.
        internal static Action<Transform> PhotoBacklotObserver;
        internal static void ObservePhotoBacklot(Transform stage)=>PhotoBacklotObserver?.Invoke(stage);
#endif

        internal static bool Replace(Transform root, string model, float yaw,
            IEnumerable<Renderer> source, string label, Bounds? exact = null,
            bool newlyAuthored = false)
        {
            if (!root || root.Find(label)) return false;
            var old = source.Where(r=>r && r.enabled && r.gameObject.activeSelf).ToArray();
            if (old.Length == 0) return false;
            var asset = Resources.Load<GameObject>(newlyAuthored ? SetArt+model : Furniture+model+"/Model");
            if (!asset) return false;
            var holder = new GameObject(label).transform;
            holder.SetParent(root,false);
            var view = Object.Instantiate(asset,holder,false).transform;
            view.localRotation=Quaternion.Euler(0,yaw,0)*view.localRotation;
            foreach(var collider in view.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled=false;
                Object.Destroy(collider);
            }
            var newRenderers=view.GetComponentsInChildren<MeshRenderer>(true);
            if (!TryBounds(root,old,out var target) || !TryBounds(root,newRenderers,out var imported))
            {
                Object.Destroy(holder.gameObject);
                return false;
            }
            if (exact.HasValue) target=exact.Value;
            if (Mathf.Min(imported.size.x,imported.size.y,imported.size.z)<.00001f)
            {
                Object.Destroy(holder.gameObject);
                return false;
            }
            Vector3 scale=new(target.size.x/imported.size.x,target.size.y/imported.size.y,
                target.size.z/imported.size.z);
            if (scale.x<=0 || scale.y<=0 || scale.z<=0 || scale.x>100 || scale.y>100 || scale.z>100)
            {
                Object.Destroy(holder.gameObject);
                return false;
            }
            holder.localScale=scale;
            holder.localPosition=target.center-Vector3.Scale(imported.center,scale);
            foreach(var renderer in old) renderer.enabled=false;
            return true;
        }

        // Derive exact authored shape bounds in the same local space. The common
        // parent already owns any movement; replacements inherit it unchanged.
        private static bool TryBounds(Transform parent,IEnumerable<Renderer> renderers,out Bounds result)
        {
            result=default;
            bool first=true;
            foreach(var r in renderers)
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var b=f.sharedMesh.bounds;
                var matrix=parent.worldToLocalMatrix*r.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    Vector3 p=matrix.MultiplyPoint3x4(new Vector3(
                        (i&1)==0?b.min.x:b.max.x,
                        (i&2)==0?b.min.y:b.max.y,
                        (i&4)==0?b.min.z:b.max.z));
                    if(first){result=new Bounds(p,Vector3.zero);first=false;}
                    else result.Encapsulate(p);
                }
            }
            return !first;
        }

        // Tablecloth/runner are visible load-bearing surfaces. Preserve horizontal
        // placement and the old thickness, but register the new utensil bottom to
        // the actual support instead of carrying over the original levitating box.
        private static bool TableSupport(Transform table,Bounds footprint,out float top)
        {
            top=float.NegativeInfinity;
            foreach(var name in new[]{"Table cloth","Printed table runner","Solid walnut tabletop"})
            {
                var surface=table.Find(name);
                if(!surface || !surface.gameObject.activeSelf || !surface.TryGetComponent<Renderer>(out var r)
                    || !r.enabled || !TryBounds(table,new[]{r},out var bounds))continue;
                if(footprint.min.x<bounds.min.x-.002f || footprint.max.x>bounds.max.x+.002f ||
                    footprint.min.z<bounds.min.z-.002f || footprint.max.z>bounds.max.z+.002f)continue;
                // The old handle was placed immediately above the table; reject
                // accidental selection of any high prop or distant surface.
                if(Mathf.Abs(bounds.max.y-footprint.min.y)>.05f)continue;
                top=Mathf.Max(top,bounds.max.y);
            }
            return !float.IsNegativeInfinity(top);
        }

        // Run AFTER IntroAlbumPresentActing shifts the original place settings.
        // Match only the static plate-side pairs on Birthday table, never the
        // animated bottle, cup, glasses, phone, album, candle or chair.
        internal static Action Cutlery(Transform[] nodes)
        {
            var table=nodes.FirstOrDefault(x=>x && x.name=="Birthday table");
            if (!table) return null;
            // In the actual Intro scene the DiningCloseup FBX already replaced
            // each "Cutlery handle" with a complete fork/knife (and disabled
            // every obsolete head). Never resurrect or duplicate those heads.
            var handles=table.Cast<Transform>().Where(x=>x.name=="Cutlery handle"&&x.gameObject.activeSelf)
                .OrderBy(x=>x.localPosition.z).ThenBy(x=>x.localPosition.x).ToArray();
            int number=0;
            var installed = new List<(Transform holder,Renderer[] originals)>();
            foreach(var handle in handles)
            {
                if(!handle.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled ||
                    !handle.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)continue;
                string oldName=filter.sharedMesh.name;
                if(oldName!="Fork" && oldName!="Knife")continue;
                var old=new Renderer[]{renderer};
                if(!TryBounds(table,old,out var footprint)||!TableSupport(table,footprint,out float support))continue;
                footprint.center=new Vector3(footprint.center.x,support+.0004f+footprint.extents.y,footprint.center.z);
                // Both Blender assets have the same head direction (+Y in Blender,
                // -Z in Unity); preserve authored alternate row rotations.
                if(Replace(table,oldName=="Fork"?"DinnerFork":"TeaSpoon",handle.localEulerAngles.y,
                    old,"Authored dinner utensil "+number,footprint,true))
                {
                    installed.Add((table.Find("Authored dinner utensil "+number),old));
                    number++;
                }
            }
            return () =>
            {
                foreach(var piece in installed)
                {
                    if(piece.holder)
                    {
                        piece.holder.gameObject.SetActive(false);
                        Object.Destroy(piece.holder.gameObject);
                    }
                    foreach(var original in piece.originals)
                        if(original) original.enabled=true;
                }
            };
        }
    }
}