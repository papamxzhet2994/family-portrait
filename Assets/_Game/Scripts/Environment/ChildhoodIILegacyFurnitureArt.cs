using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // Hand-placed CHILDHOOD II props and the four original Stage04 interaction anchors.
    internal static class ChildhoodIILegacyFurnitureArt
    {
        internal const string VisualName = "Childhood II approved furniture visual";
        private const string GroupName = "Authoring · Distorted furnishings";
        private const string Root = "ChildhoodIFurniture/";
        private enum Kind { None, Chair, Wardrobe, Bed, TelevisionStand, Television }

        internal static int Install(Transform environment, string roomId)
        {
            if (!environment) return 0;
            string path = roomId switch
            {
                "ch2-disconnected-room" => "Authored set/IronChildBed",
                "ch2-supply-counter" => "Authored set/KitchenRoundTable",
                "ch2-folded-luggage" => "Authored set/HardshellSuitcase",
                "ch2-negative-darkroom" => "Silver nitrate darkroom/HardshellSuitcase",
                _ => null
            };
            // These roots retain their Z-up geometry and now carry the same import
            // rotation as the approved first-floor models. Keep their interaction IDs.
            if (path != null && environment.Find(path) is Transform anchor)
                return ChildhoodIFurnitureArt.TryInstall(anchor.gameObject) ? 1 : 0;
            Transform group = environment.Find(GroupName);
            if (!group) return 0;
            int installed = 0;
            // Fit stands before TVs so the support plane is the actual fitted stand.
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < group.childCount; i++)
            {
                Transform prop = group.GetChild(i);
                Kind kind = Select(roomId, prop.name);
                if (kind == Kind.None || !prop.gameObject.activeSelf || (kind == Kind.Television) != (pass == 1))
                    continue;
                Transform stand = kind != Kind.Television ? null : group.Find(prop.name == "Tall CRT"
                    ? "Shelf under a swollen television" : "Split level shelf");
                if (TryInstall(prop, kind, stand)) installed++;
                else Debug.LogWarning($"CHILDHOOD II: legacy visual retained for {roomId}/{prop.name}.", prop);
            }
            return installed;
        }

        private static Kind Select(string roomId, string name) => (roomId, name) switch
        {
            ("ch2-landing", "Chair turned away") or
            ("ch2-crooked-gallery", "Over-tall side chair") or
            ("ch2-sideways-kitchen", "Chair with the wrong proportions") or
            ("ch2-sideways-kitchen", "Chair at the far end of the ceiling") or
            ("ch2-television-tide", "Waiting chair") or
            ("ch2-unclaimed-gifts", "Child chair alone") => Kind.Chair,
            ("ch2-linen-canyon", "Swollen wardrobe") => Kind.Wardrobe,
            ("ch2-nursery-after", "Narrow and too long") => Kind.Bed,
            ("ch2-television-tide", "Shelf under a swollen television") or
            ("ch2-television-tide", "Split level shelf") => Kind.TelevisionStand,
            ("ch2-television-tide", "Tall CRT") or
            ("ch2-television-tide", "Smaller set facing the wall") => Kind.Television,
            _ => Kind.None
        };

        private static bool TryInstall(Transform prop, Kind kind, Transform stand)
        {
            if (prop.Find(VisualName)) return true;
            (string sourceName, string modelPath, Vector3 expectedSize) = kind switch
            {
                Kind.Chair => ("Chair Mesh", "KitchenSpindleChair/Model", new Vector3(.66f,1.45f,.66f)),
                Kind.Wardrobe => ("Wardrobe Mesh", "TallWardrobe/Model", new Vector3(1.93f,2.67f,1.03f)),
                Kind.Bed => ("Bed Mesh", "IronChildBed/Model", new Vector3(1.77f,1.21f,2.98f)),
                Kind.TelevisionStand => ("TVStand Mesh", "TelevisionStand/Model", new Vector3(1.65f,.685f,1f)),
                Kind.Television => ("Television Mesh", "FamilyCRT/Model", new Vector3(1.30f,1.60f,1.12f)),
                _ => ((string)null,(string)null,Vector3.zero)
            };
            var source = prop.Find(sourceName);
            if (!source || source.GetComponentsInChildren<Collider>(true).Length != 0 ||
                source.GetComponentsInChildren<Light>(true).Length != 0 ||
                source.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                return false;
            var old = source.GetComponentsInChildren<MeshRenderer>(true);
            if (old.Length == 0) return false;
            // Root bounds are safe here only because all enabled renderers belong to
            // this exact original nested visual. Reject unexpected authored children.
            foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.enabled && renderer.transform != source && !renderer.transform.IsChildOf(source))
                    return false;
            if (!ChildhoodIFurnitureArt.TryBounds(prop, out Bounds target) ||
                !ExpectedSize(target.size, expectedSize))
                return false;
            Bounds envelope = target;
            var asset = Resources.Load<GameObject>(Root + modelPath);
            if (!asset) return false;
            GameObject holder = null;
            bool installed = false;
            try
            {
                holder = new GameObject(VisualName);
                holder.layer = prop.gameObject.layer;
                holder.transform.SetParent(prop, false);
                // The old Props outer root is already Unity Y-up. Do not apply
                // the Stage04 Z-up correction or alter the authored world TRS.
                var model = Object.Instantiate(asset, holder.transform, false);
                model.name = "Imported furniture geometry";
                model.transform.localPosition = asset.transform.localPosition;
                model.transform.localRotation = asset.transform.localRotation;
                model.transform.localScale = asset.transform.localScale;
                foreach (var child in model.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = holder.layer;
                if (model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    model.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                    model.GetComponentsInChildren<Light>(true).Length != 0)
                    return false;

                if (kind == Kind.Television)
                {
                    if (!OrientTelevision(model.transform, holder.transform) ||
                        !TryTelevisionBody(prop, stand, target, out target))
                        return false;
                }
                if (!ChildhoodIFurnitureArt.TryBounds(holder.transform, out Bounds imported) ||
                    !TryFit(imported, target, kind == Kind.Television, out Vector3 scale, out Vector3 position))
                    return false;
                // The replacement occupies exactly the old visual envelope, not
                // the shortened body blocker of a chair or bed. Only the CRT has
                // a smaller antenna-free envelope and a real shelf contact.
                holder.transform.localScale = scale;
                holder.transform.localPosition = position;
                Bounds fitted = new(position + Vector3.Scale(imported.center, scale), Vector3.Scale(imported.size, scale));
                if (!Inside(fitted, envelope) ||
                    (kind != Kind.Television && (Vector3.Distance(fitted.center, envelope.center) > .003f ||
                     Vector3.Distance(fitted.size, envelope.size) > .003f)) ||
                    (kind == Kind.Television && Mathf.Abs(fitted.min.y - target.min.y) > .003f))
                    return false;
                foreach (var renderer in old) renderer.enabled = false;
                installed = true;
                return true;
            }
            catch (Exception problem)
            {
                Debug.LogWarning($"CHILDHOOD II: {prop.name}: {problem.Message}", prop);
                return false;
            }
            finally
            {
                if (!installed && holder)
                {
                    holder.name = "Rejected furniture visual";
                    holder.SetActive(false);
                    if (Application.isPlaying) Object.Destroy(holder);
                    else Object.DestroyImmediate(holder);
                }
            }
        }

        private static bool OrientTelevision(Transform model, Transform holder)
        {
            MeshRenderer glass = null, cabinet = null;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == "ScreenGlass") glass = renderer;
                if (renderer.name == "Cabinet") cabinet = renderer;
            }
            if (!glass || !cabinet || !glass.TryGetComponent(out MeshFilter g) ||
                !cabinet.TryGetComponent(out MeshFilter c) || !g.sharedMesh || !c.sharedMesh) return false;
            float Front() => holder.InverseTransformPoint(g.transform.TransformPoint(g.sharedMesh.bounds.center)).z -
                holder.InverseTransformPoint(c.transform.TransformPoint(c.sharedMesh.bounds.center)).z;
            // The authored old TV faces -Z. The intro asset's physical curved
            // screen may face +Z in the imported Unity basis; match the old front.
            if (Front() > 0f) model.localRotation = Quaternion.Euler(0,180f,0) * model.localRotation;
            return Front() < -.025f;
        }

        private static bool TryTelevisionBody(Transform prop, Transform stand, Bounds envelope, out Bounds target)
        {
            target = default;
            if (!stand || !stand.Find(VisualName) || Vector3.Dot(prop.up, Vector3.up) < .999f ||
                Vector3.Dot(stand.up, Vector3.up) < .999f ||
                !ChildhoodIFurnitureArt.TryBounds(stand, out Bounds shelf))
                return false;
            // Old modeled upper plank is the topmost visible surface; both stands
            // are yaw-only. The old TV root positions penetrate that surface.
            // Raise only the inert visual to the actual fitted shelf, not its root.
            float support = stand.TransformPoint(new Vector3(0f,shelf.max.y,0f)).y;
            float bottom = prop.InverseTransformPoint(new Vector3(prop.position.x,support,prop.position.z)).y;
            // The original cabinet ends at y=1.044; aerials extend to y≈1.6.
            // A CRT without aerials must not be stretched to their silhouette.
            const float bodyTop = 1.044f;
            float height = bodyTop - envelope.min.y;
            float top = Mathf.Min(envelope.max.y, bottom + height);
            if (!Finite(bottom) || bottom < envelope.min.y - .005f || bottom > envelope.min.y + .40f ||
                top - bottom < .45f) return false;
            Vector3 min = new(envelope.min.x,bottom,envelope.min.z);
            Vector3 max = new(envelope.max.x,top,envelope.max.z);
            target = new((min+max)*.5f,max-min);
            return true;
        }

        private static bool TryFit(Bounds source, Bounds target, bool crt, out Vector3 scale, out Vector3 position)
        {
            scale = Vector3.one; position = Vector3.zero;
            if (!Finite(source.size) || !Finite(target.size) ||
                !Finite(source.center) || !Finite(target.center) ||
                Mathf.Min(source.size.x,Mathf.Min(source.size.y,source.size.z)) < .02f ||
                Mathf.Min(target.size.x,Mathf.Min(target.size.y,target.size.z)) < .02f) return false;
            Vector3 ratio = new(target.size.x/source.size.x,target.size.y/source.size.y,target.size.z/source.size.z);
            if (!Finite(ratio) || ratio.x < .35f || ratio.y < .35f || ratio.z < .35f ||
                ratio.x > 3.5f || ratio.y > 3.5f || ratio.z > 3.5f) return false;
            if (crt)
            {
                float uniform = Mathf.Min(ratio.x,Mathf.Min(ratio.y,ratio.z));
                scale = Vector3.one*uniform;
                position = new(target.center.x-source.center.x*uniform,
                    target.min.y-source.min.y*uniform,target.min.z-source.min.z*uniform);
            }
            else
            {
                scale = ratio;
                position = target.center-Vector3.Scale(source.center,scale);
            }
            return Finite(position);
        }

        private static bool ExpectedSize(Vector3 actual, Vector3 expected) =>
            Finite(actual) && Mathf.Abs(actual.x-expected.x) < expected.x*.18f &&
            Mathf.Abs(actual.y-expected.y) < expected.y*.18f &&
            Mathf.Abs(actual.z-expected.z) < expected.z*.18f;

        private static bool Inside(Bounds actual, Bounds old)
        {
            const float tolerance = .005f;
            return actual.min.x >= old.min.x-tolerance && actual.max.x <= old.max.x+tolerance &&
                actual.min.y >= old.min.y-tolerance && actual.max.y <= old.max.y+tolerance &&
                actual.min.z >= old.min.z-tolerance && actual.max.z <= old.max.z+tolerance;
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    }
}
