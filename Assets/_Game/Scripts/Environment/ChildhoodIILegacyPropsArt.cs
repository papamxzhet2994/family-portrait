using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // One exact authored placement at a time. Never modify the shared Props FBX,
    // a gameplay marker, an original Transform, or a collision component.
    internal static class ChildhoodIILegacyPropsArt
    {
        internal const string VisualName = "Childhood II approved small prop visual";
        private const string GroupName = "Authoring · Distorted furnishings";
        private const string Root = "ChildhoodIFurniture/";
        private enum Kind { None, Desk, Truck, Trunk, Radiator, Boxes, Rabbit }

        internal static int Install(Transform environment, string roomId)
        {
            if (!environment) return 0;
            Transform group = environment.Find(GroupName);
            if (!group) return 0;
            int installed = 0;
            // Prepare both visible writing surfaces before fitting their tabletop toys.
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < group.childCount; i++)
            {
                Transform prop = group.GetChild(i);
                Kind kind = Select(roomId, prop.name);
                if (kind == Kind.None || !prop.gameObject.activeSelf || (kind == Kind.Desk) != (pass == 0))
                    continue;
                Transform stand = (roomId, prop.name) switch
                {
                    ("ch2-nursery-after", "Truck whose wheels don't touch") => group.Find("Narrow and too long"),
                    ("ch2-sideways-kitchen", "Toy on the high table") => group.Find("Table like a high shelf"),
                    ("ch2-unclaimed-gifts", "Birthday toy under the frame") => group.Find("Desk with crooked legs"),
                    _ => null
                };
                bool needsStand = (roomId, prop.name) is ("ch2-nursery-after", "Truck whose wheels don't touch")
                    or ("ch2-sideways-kitchen", "Toy on the high table")
                    or ("ch2-unclaimed-gifts", "Birthday toy under the frame");
                if ((!needsStand || stand) && TryInstall(prop, kind, stand)) installed++;
                else Debug.LogWarning($"CHILDHOOD II: original prop retained at {roomId}/{prop.name}.", prop);
            }
            return installed;
        }

        private static Kind Select(string roomId, string name) => (roomId, name) switch
        {
            ("ch2-crooked-gallery", "Hooped hall table") or
            ("ch2-sideways-kitchen", "Table like a high shelf") or
            ("ch2-unclaimed-gifts", "Desk with crooked legs") => Kind.Desk,
            ("ch2-nursery-after", "Truck whose wheels don't touch") or
            ("ch2-nursery-after", "Left behind at the rug") or
            ("ch2-sideways-kitchen", "Toy on the high table") => Kind.Truck,
            ("ch2-nursery-after", "Upright toy trunk") or
            ("ch2-unclaimed-gifts", "Closed swollen chest") => Kind.Trunk,
            ("ch2-landing", "Dry radiator") => Kind.Radiator,
            ("ch2-linen-canyon", "Crushed storage boxes") => Kind.Boxes,
            ("ch2-landing", "One toy left on the landing") or
            ("ch2-nursery-after", "Rag rabbit fallen over") or
            ("ch2-nursery-after", "Face to the wall") or
            ("ch2-unclaimed-gifts", "Birthday toy under the frame") => Kind.Rabbit,
            _ => Kind.None
        };

        // Blender-measured original FBX envelopes in the actual old Unity root-local
        // basis (X mirrored and Z = -Blender Y). These are not collider bounds.
        private static (string source, string model, Vector3 center, Vector3 size, Vector3 modelSize, float yaw) Describe(Kind kind)
        {
            return kind switch
            {
                Kind.Desk => ("Desk Mesh", "WritingDesk", new Vector3(0f,.549005f,-.00421f),
                    new Vector3(1.99f,1.06499f,1.08842f), new Vector3(1.42f,.795f,.66428f), 0f),
                Kind.Truck => ("ToyTruck Mesh", "ToyDumpTruck", new Vector3(.01925f,.185f,.0055f),
                    new Vector3(.5885f,.374f,.443f), new Vector3(.44f,.2615f,.3005f), 90f),
                Kind.Trunk => ("StorageTrunk Mesh", "ToyTrunk", new Vector3(0f,.3175f,-.0155f),
                    new Vector3(1.17f,.601f,.81f), new Vector3(.89f,.4875f,.56228f), 0f),
                Kind.Radiator => ("Radiator Mesh", "WallRadiator", new Vector3(-.1205f,.4205f,-.01375f),
                    new Vector3(1.913f,.841f,.2525f), new Vector3(1.16861f,.49f,.197f), 0f),
                Kind.Boxes => ("CardboardBoxes Mesh", "KenneyClosedBox", new Vector3(-.0375f,.30975f,-.034f),
                    new Vector3(1.225f,.6155f,.938f), new Vector3(.28736f,.38f,.28736f), 0f),
                Kind.Rabbit => ("ToyRabbit Mesh", "SockRabbit", new Vector3(-.000435f,.444935f,-.003445f),
                    new Vector3(.44153f,.84683f,.34129f), new Vector3(.288f,.49058f,.20631f), 0f),
                _ => (null,null,Vector3.zero,Vector3.zero,Vector3.zero,0f)
            };
        }

        private static bool TryInstall(Transform prop, Kind kind, Transform stand)
        {
            if (prop.Find(VisualName)) return true;
            var spec = Describe(kind);
            Transform source = prop.Find(spec.source);
            if (!source || !Inert(source)) return false;
            var old = source.GetComponentsInChildren<MeshRenderer>(true);
            if (old.Length == 0) return false;
            foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.enabled && renderer.transform != source && !renderer.transform.IsChildOf(source))
                    return false;
            if (!ChildhoodIFurnitureArt.TryBounds(prop, out Bounds original) ||
                !Close(original.size, spec.size, .025f) || !Close(original.center, spec.center, .025f))
                return false;
            GameObject holder = null;
            bool installed = false;
            try
            {
                holder = new GameObject(VisualName);
                holder.layer = prop.gameObject.layer;
                holder.transform.SetParent(prop, false);
                if (kind == Kind.Boxes)
                {
                    // The original atlas mesh contains a large taped carton on the left
                    // and a shallower taped carton on the right, with intersecting shells.
                    // Two approved CLOSED cartons (not an open one) keep the combined
                    // original footprint; the 30mm gap removes visible interpenetration.
                    Vector3 size = original.size, min = original.min, max = original.max;
                    float leftWidth = size.x * (.70f / 1.225f), gap = size.x * (.03f / 1.225f);
                    Bounds big = Box(new Vector3(min.x, min.y, max.z-size.z*(.653f/.938f)),
                        new Vector3(min.x+leftWidth,max.y,max.z));
                    Bounds small = Box(new Vector3(min.x+leftWidth+gap,min.y+size.y*(.006f/.6155f),min.z),
                        new Vector3(max.x,min.y+size.y*(.395f/.6155f),min.z+size.z*(.56f/.938f)));
                    if (!AddModel(holder.transform, "Large taped carton", spec.model, spec.modelSize, big, 0f) ||
                        !AddModel(holder.transform, "Small taped carton", spec.model, spec.modelSize, small, 0f))
                        return false;
                }
                else if (!AddModel(holder.transform, "Fitted prop geometry", spec.model, spec.modelSize, original, spec.yaw))
                    return false;
                if (!ChildhoodIFurnitureArt.TryBounds(holder.transform, out Bounds visual) ||
                    !Close(visual.center, original.center, .003f) || !Close(visual.size, original.size, .003f))
                    return false;

                // Real furniture contacts, not merely the old enclosing silhouette.
                // Preserve the deliberately tilted story roots, but seat all supported toys.
                if (stand && (prop.name == "Truck whose wheels don't touch"
                    ? !SeatOnQuilt(prop,holder.transform,stand,visual)
                    : !SeatOnDesk(prop,holder.transform,stand,visual,kind))) return false;
                if (kind == Kind.Rabbit && (prop.name is "Rag rabbit fallen over" or "Face to the wall"))
                    if (!GroundTiltedRabbit(prop,holder.transform,visual,prop.name=="Rag rabbit fallen over")) return false;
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
                    holder.name = "Rejected small prop visual";
                    holder.SetActive(false);
                    if (Application.isPlaying) Object.Destroy(holder);
                    else Object.DestroyImmediate(holder);
                }
            }
        }

        private static bool AddModel(Transform holder, string label, string path, Vector3 expectedSize, Bounds target, float yaw)
        {
            GameObject asset = Resources.Load<GameObject>(Root + path + "/Model");
            if (!asset) return false;
            var fit = new GameObject(label).transform;
            fit.SetParent(holder, false);
            fit.gameObject.layer = holder.gameObject.layer;
            var model = Object.Instantiate(asset, fit, false);
            model.name = "Imported approved geometry";
            model.transform.localPosition = asset.transform.localPosition;
            model.transform.localRotation = Quaternion.Euler(0,yaw,0) * asset.transform.localRotation;
            model.transform.localScale = asset.transform.localScale;
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = holder.gameObject.layer;
            if (!Inert(model.transform) || !ChildhoodIFurnitureArt.TryBounds(fit, out Bounds raw) ||
                !Close(raw.size, expectedSize, .025f)) return false;
            Vector3 scale = new(target.size.x/raw.size.x,target.size.y/raw.size.y,target.size.z/raw.size.z);
            if (!Finite(scale) || Mathf.Min(scale.x,Mathf.Min(scale.y,scale.z)) < .35f ||
                Mathf.Max(scale.x,Mathf.Max(scale.y,scale.z)) > 3.5f) return false;
            fit.localScale = scale;
            fit.localPosition = target.center - Vector3.Scale(raw.center,scale);
            return Finite(fit.localPosition);
        }

        // Real bottom support vertices sampled offline from the approved mesh,
        // normalized to its Unity-oriented AABB. A yaw+90 truck faces the old -X
        // cabin position; the rabbit's original front remains -Z. The samples
        // cover the bottom convex hull at tilts well beyond these two authored angles.
        // Never request unreadable meshes' vertices at runtime.
        private static readonly Vector3[] TruckSupports =
        {
            new Vector3(0.10212f, 0.01899f, 0.05882f),
            new Vector3(0.10251f, 0.01871f, 0.94118f),
            new Vector3(0.10274f, 0.02207f, 0.05401f),
            new Vector3(0.10332f, 0.02165f, 0.94599f),
            new Vector3(0.11736f, 0.00973f, 0.05882f),
            new Vector3(0.11799f, 0.0128f, 0.05401f),
            new Vector3(0.12656f, 0.01628f, 0.04575f),
            new Vector3(0.14116f, 0.00154f, 0.11111f),
            new Vector3(0.14116f, 0.00154f, 0.94118f),
            new Vector3(0.14127f, 0.00479f, 0.94599f),
            new Vector3(0.15677f, 0.00325f, 0.05401f),
            new Vector3(0.15688f, 0f, 0.05882f),
            new Vector3(0.1573f, 0f, 0.94118f),
            new Vector3(0.1574f, 0.00325f, 0.94599f),
            new Vector3(0.85873f, 0.00479f, 0.05401f),
            new Vector3(0.85884f, 0.00154f, 0.05882f),
            new Vector3(0.87344f, 0.01628f, 0.95425f),
            new Vector3(0.88201f, 0.0128f, 0.94599f),
            new Vector3(0.88264f, 0.00973f, 0.11111f),
            new Vector3(0.88264f, 0.00973f, 0.94118f),
            new Vector3(0.89668f, 0.02165f, 0.05401f),
            new Vector3(0.89726f, 0.02207f, 0.94599f),
            new Vector3(0.89749f, 0.01871f, 0.05882f),
            new Vector3(0.89788f, 0.01899f, 0.11111f),
            new Vector3(0.89788f, 0.01899f, 0.94118f),
        };
        private static readonly Vector3[] RabbitSupports =
        {
            new Vector3(0.11158f, 0.01013f, 0.36655f),
            new Vector3(0.1231f, 0.01013f, 0.49019f),
            new Vector3(0.14846f, 0.03243f, 0.62336f),
            new Vector3(0.14894f, 0.03243f, 0.09182f),
            new Vector3(0.16198f, 0.01013f, 0.14767f),
            new Vector3(0.16199f, 0.01013f, 0.58541f),
            new Vector3(0.1761f, 0.03243f, 0.04262f),
            new Vector3(0.18554f, 0.01013f, 0.10753f),
            new Vector3(0.18692f, 0.01013f, 0.61953f),
            new Vector3(0.20939f, 0.03243f, 0.01635f),
            new Vector3(0.24455f, 0.01013f, 0.08381f),
            new Vector3(0.31382f, 0.06891f, 0.86396f),
            new Vector3(0.35758f, 0.06891f, 0.90771f),
            new Vector3(0.38116f, 0.0304f, 0.86733f),
            new Vector3(0.42272f, 0.0304f, 0.89519f),
            new Vector3(0.46834f, 0.0304f, 0.91065f),
            new Vector3(0.51531f, 0.0304f, 0.91556f),
            new Vector3(0.61005f, 0.0304f, 0.90152f),
            new Vector3(0.63185f, 0.06891f, 0.94636f),
            new Vector3(0.68661f, 0.06891f, 0.91997f),
            new Vector3(0.69395f, 0.0304f, 0.84022f),
            new Vector3(0.73282f, 0.06891f, 0.87511f),
            new Vector3(0.73953f, 0f, 0.15673f),
            new Vector3(0.759f, 0.03243f, 0.01284f),
            new Vector3(0.79361f, 0.03243f, 0.02171f),
            new Vector3(0.81663f, 0.01013f, 0.1136f),
            new Vector3(0.82573f, 0.03243f, 0.05055f),
            new Vector3(0.84439f, 0.01013f, 0.5929f),
            new Vector3(0.85443f, 0.03243f, 0.09233f),
            new Vector3(0.85796f, 0.03243f, 0.63132f),
            new Vector3(0.86434f, 0.01013f, 0.18897f),
            new Vector3(0.86436f, 0.01013f, 0.54418f),
            new Vector3(0.88662f, 0.01013f, 0.30498f),
        };

        private static bool SeatOnDesk(Transform prop, Transform holder, Transform desk, Bounds visual, Kind kind)
        {
            if (!desk.Find(VisualName) || Vector3.Dot(desk.up,Vector3.up)<.95f ||
                Vector3.Dot(prop.up,Vector3.up)<.90f ||
                !ChildhoodIFurnitureArt.TryBounds(desk,out Bounds top)) return false;
            Vector3[] samples = kind == Kind.Truck ? TruckSupports : kind == Kind.Rabbit ? RabbitSupports : null;
            if (samples == null) return false;
            Vector3 travel = desk.InverseTransformVector(prop.TransformVector(Vector3.up));
            if (!Finite(travel) || travel.y < .50f) return false;
            float shift = float.NegativeInfinity;
            foreach (Vector3 point in samples)
            {
                Vector3 local = desk.InverseTransformPoint(prop.TransformPoint(visual.min + Vector3.Scale(visual.size,point)));
                // The rabbit has a knitted paw extending ~6mm below the sampled support hull
                // in Unity; leave 8mm local clearance, while maintaining the true mesh contact test.
                float contact = kind == Kind.Rabbit ? .008f : .001f;
                shift = Mathf.Max(shift,(top.max.y + contact-local.y)/travel.y);
            }
            // The authored high-table toy and birthday rabbit had sunk into the desk.
            // Move solely the inert visual, never the prop root/interaction markers.
            if (!Finite(shift) || shift < -.10f || shift > .85f) return false;
            foreach (Vector3 point in samples)
            {
                Vector3 local = desk.InverseTransformPoint(prop.TransformPoint(visual.min +
                    Vector3.Scale(visual.size,point)+Vector3.up*shift));
                if (local.x < top.min.x-.01f || local.x > top.max.x+.01f ||
                    local.z < top.min.z-.01f || local.z > top.max.z+.01f ||
                    local.y < top.max.y-.001f) return false;
            }
            holder.localPosition = Vector3.up*shift;
            return true;
        }

        // Measured actual quilt surface (not the much higher headboard) beneath
        // this exact old bed/truck placement. Blender vertical rays across all truck
        // triangles and all four room formats reached 0.6181 of the fitted height;
        // the conservative enclosed-vertex ceiling was .61976. Keep the labelled
        // truck resting on the blanket with millimetres of clearance, not buried in it.
        private static bool SeatOnQuilt(Transform prop, Transform holder, Transform bed, Bounds visual)
        {
            if (!bed.Find(ChildhoodIILegacyFurnitureArt.VisualName) ||
                Vector3.Dot(bed.up,Vector3.up)<.999f ||
                !ChildhoodIFurnitureArt.TryBounds(bed,out Bounds surface)) return false;
            float quiltY = Mathf.Lerp(surface.min.y,surface.max.y,.621f);
            float top = bed.TransformPoint(new Vector3(surface.center.x,quiltY,surface.center.z)).y;
            float lowest = float.PositiveInfinity;
            foreach (Vector3 sample in TruckSupports)
            {
                Vector3 world=prop.TransformPoint(visual.min+Vector3.Scale(visual.size,sample));
                Vector3 local=bed.InverseTransformPoint(world);
                // Reject leaving the proven central blanket region, where the headboard,
                // pillow and metal frame would no longer be valid support.
                float x=(local.x-surface.min.x)/surface.size.x,z=(local.z-surface.min.z)/surface.size.z;
                if(x<.18f||x>.86f||z<.25f||z>.60f)return false;
                lowest=Mathf.Min(lowest,world.y);
            }
            float lift=top+.004f-lowest;
            if(!Finite(lift)||lift<.20f||lift>.75f)return false;
            // Pure world vertical offset expressed in holder-local coordinates. The
            // authored root is tilted: local-Y-only would slide the wheels sideways.
            holder.localPosition=prop.InverseTransformVector(Vector3.up*lift);
            return Finite(holder.localPosition);
        }

        // Real bottom support vertices of this exact approved rabbit in the two
        // deliberately tilted, grounded story poses. The landing rabbit already
        // touches the floor (2.5mm in measured geometry) and is left unchanged.
        private static readonly Vector3[] FallenRabbitGround =
        {
            new Vector3(0.099416f, 0.03243f, 0.283682f),
            new Vector3(0.118935f, 0.010135f, 0.305943f),
            new Vector3(0.112625f, 0.03243f, 0.216448f),
            new Vector3(0.11158f, 0.010135f, 0.366554f),
            new Vector3(0.091892f, 0.03243f, 0.356931f),
            new Vector3(0.130657f, 0.010135f, 0.250604f),
            new Vector3(0.128683f, 0.03243f, 0.152612f),
            new Vector3(0.144464f, 0.010135f, 0.19782f),
        };
        private static readonly Vector3[] WallRabbitGround =
        {
            new Vector3(0.84428f, 0f, 0.322414f),
            new Vector3(0.843823f, 0f, 0.371365f),
            new Vector3(0.841294f, 0f, 0.418602f),
            new Vector3(0.84017f, 0f, 0.273061f),
            new Vector3(0.836995f, 0f, 0.465824f),
            new Vector3(0.88662f, 0.010135f, 0.304976f),
            new Vector3(0.886375f, 0.010135f, 0.366554f),
            new Vector3(0.829928f, 0f, 0.229116f),
        };

        private static bool GroundTiltedRabbit(Transform prop, Transform holder, Bounds visual, bool fallen)
        {
            Vector3[] points=fallen?FallenRabbitGround:WallRabbitGround;
            float lowest=float.PositiveInfinity;
            foreach(Vector3 sample in points)
                lowest=Mathf.Min(lowest,prop.TransformPoint(visual.min+Vector3.Scale(visual.size,sample)).y);
            // The authored group is a direct child of the room environment. Its Y origin
            // is the unchanged floor plane. Retain the fallen pose, but no buried cloth
            // or disconnected shadow; only the inert visual is moved vertically.
            if(!prop.parent.parent)return false;
            float lift=prop.parent.parent.position.y+.012f-lowest;
            if(!Finite(lift)||lift<-.06f||lift>.25f)return false;
            holder.localPosition=prop.InverseTransformVector(Vector3.up*lift);
            return Finite(holder.localPosition);
        }

        private static bool Inert(Transform node) => node.GetComponentsInChildren<Collider>(true).Length == 0 &&
            node.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 &&
            node.GetComponentsInChildren<Light>(true).Length == 0;
        private static Bounds Box(Vector3 min, Vector3 max) => new((min+max)*.5f,max-min);
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
        private static bool Close(Vector3 a, Vector3 b, float tolerance) =>
            Finite(a) && Finite(b) && Vector3.Distance(a,b)<tolerance;
    }
}
