using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static FamilyPortrait.Editor.ApartmentSet;

namespace FamilyPortrait.Editor
{
    /// <summary>Scene-only dressing and native URP assets. Never modifies source prefabs or the shared bedroom.</summary>
    internal static class IntroModernSet
    {
        private const string Root = InitialPrototypeBuilder.Root;
        private const string Textures = Root + "/Art/Textures/Intro/ModernSet/";
        private const string Materials = Root + "/Art/Materials/Intro/ModernSet";
        private const string Meshes = Root + "/Art/Models/IntroModernSet";
        internal const string Dressing = "Cinematic set · commissioned finish";

        internal static void Apply(Scene scene)
        {
            Transform apartment = scene.GetRootGameObjects().Single(root => root.name == "Apartment · connected sets").transform;
            Transform dining = apartment.Cast<Transform>().Single(room => room.Find("Birthday table") != null);
            Transform hall = apartment.Cast<Transform>().Single(room => room.Find("Hall floor") != null);
            var art = new Surfaces();
            if (dining.Find(Dressing) == null)
                DressDining(dining, art);
            if (hall.Find(Dressing) == null)
                DressHall(hall, art);
            if (apartment.Find(Dressing) == null)
                DressBedroomSide(apartment, art);
        }

        private static void DressDining(Transform room, Surfaces art)
        {
            Transform build = Group(room, Dressing);
            foreach (Transform item in room)
            {
                if (item.name == "Worn linoleum") Assign(item, art.Floor);
                else if (item.name == "Plaster ceiling") Assign(item, art.Ceiling);
                else if (item.name.EndsWith("wallpaper", StringComparison.OrdinalIgnoreCase) ||
                         item.name.StartsWith("Right wallpaper", StringComparison.Ordinal) ||
                         item.name == "Street wall" || item.name == "Lintel plaster")
                    Assign(item, art.Wall);
                else if (item.name.EndsWith("skirting", StringComparison.OrdinalIgnoreCase) || item.name == "Ceiling rail")
                    Assign(item, art.DarkWood);
            }

            Transform originalDressing = room.Find("Apartment · interior dressing");
            foreach (Transform item in originalDressing != null ? originalDressing.Cast<Transform>() : Enumerable.Empty<Transform>())
            {
                if (item.name.StartsWith("Dining panel", StringComparison.Ordinal))
                    Assign(item, item.name.EndsWith("rail", StringComparison.Ordinal) ? art.DarkWood : art.OlivePaint);
                if (item.name.StartsWith("Runner · woven border", StringComparison.Ordinal))
                    Assign(item, art.Linen);
            }

            Transform table = room.Find("Birthday table");
            Assign(table.Find("Table cloth"), art.Linen);
            Transform oldHem = table.Find("Cloth over front edge");
            if (oldHem != null)
            {
                oldHem.gameObject.SetActive(false);
                Record(oldHem.gameObject);
            }
            Model(build, "Loose folds over the front edge", Mesh("Folds of the birthday tablecloth", ClothLip),
                art.Linen, room.InverseTransformPoint(table.TransformPoint(new Vector3(0,.808f,-.656f))), Vector3.one);
            Assign(table.Find("Printed table runner"), art.Runner);
            Assign(table.Find("Solid walnut tabletop"), art.Walnut);
            Mesh plate = Mesh("Glazed shallow plate", () => Turned(
                new[] {(.00f,.28f),(.45f,.251f),(.52f,.20f),(.87f,.353f),(.96f,.491f),(1f,.618f),
                    (.995f,.833f),(.95f,.96f),(.88f,.871f),(.63f,.517f),(.53f,.479f),(.00f,.479f)}, 56));
            Mesh glass = Mesh("Ground rim glass", () => Turned(
                new[] {(.00f,.0f),(.66f,.0f),(.74f,.015f),(.78f,.094f),(.84f,.34f),(.985f,.94f),
                    (1f,.98f),(.98f,1f),(.92f,1f),(.90f,.968f),(.745f,.28f),(.683f,.114f),(.00f,.111f)},48));
            foreach (Transform item in table.GetComponentsInChildren<Transform>(true))
            {
                if (item == table) continue;
                if (item.name == "Chipped plate") ReplaceMesh(item, plate, art.Ceramic);
                if (item.name == "Faceted glass") ReplaceMesh(item, glass, art.Tumbler);
                if (item.name.StartsWith("Cutlery ", StringComparison.Ordinal)) Assign(item, art.BrushedMetal);
                if (item.name == "Amber fabric shade") Assign(item, art.Shade);
            }

            // Existing positions (especially chair handles and the phone) stay registered to Timeline.
            foreach (Transform item in room.GetComponentsInChildren<Transform>(true))
            {
                if (item == room || item.IsChildOf(build)) continue;
                if (item.name is "Sideboard carcass" or "Overhanging top" or "Walnut frame" ||
                    item.name.StartsWith("Square tapered leg", StringComparison.Ordinal)) Assign(item, art.Walnut);
                else if (item.name is "Padded seat" or "Seat rail")
                    Assign(item, item.name == "Padded seat" ? art.Runner : art.DarkWood);
            }

            // Cooler textiles in the window and thick foreground glass create depth without moving the cast.
            Transform window = room.Find("Window and curtains");
            if (window != null)
            {
                Assign(window.Find("Window trim"), art.DarkWood);
                Assign(window.Find("Night glass"), art.Window);
                Assign(window.Find("Sill"), art.Ceiling);
                Assign(window.Find("Upright"), art.OlivePaint);
                Assign(window.Find("Meeting rail"), art.OlivePaint);

                Vector3 p = window.localPosition;
                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    Mesh drape = Mesh(i == 0 ? "Folded curtain left" : "Folded curtain right",
                        () => Curtain(sign));
                    Model(build, i == 0 ? "Gathered drape left" : "Gathered drape right", drape,
                        art.Curtain, p + new Vector3(sign * .99f, .66f, -.21f), Vector3.one);
                }

                // Keep the radiator/rod and hide only the two coarser authored curtain meshes.
                foreach (Transform item in originalDressing != null ? originalDressing.Cast<Transform>() : Enumerable.Empty<Transform>())
                    if (item.name == "Curtain" && item.position.z > 3.03f)
                    {
                        item.gameObject.SetActive(false);
                        Record(item.gameObject);
                    }
            }
            PlaceNote(build, "Grocery list clipped by the sideboard", new(3.54f, 1.61f, 3.296f), 5f, art);

            // Opposite the old TV, add only peripheral silhouettes. Neither piece touches a walk or camera path.
            Mesh bowl = Mesh("Heavy fruit bowl", () => Turned(
                new[] {(.0f,.02f),(.38f,.01f),(.45f,.15f),(.72f,.42f),(.96f,.84f),(1f, 1f),
                    (.93f,.98f),(.89f,.83f),(.60f,.41f),(.39f,.21f),(.0f,.17f)}, 48));
            Model(build, "Porcelain bowl on the sideboard", bowl, art.Ceramic, new(2.23f,.900f,2.52f),
                new(.164f,.086f,.164f));
        }

        private static void DressHall(Transform hall, Surfaces art)
        {
            Transform build = Group(hall, Dressing);
            foreach (Transform item in hall.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == "Hall floor") Assign(item, art.Floor);
                if (item.name == "Hall wall") Assign(item, art.HallPaint);
                if (item.name == "Hall ceiling") Assign(item, art.Ceiling);
                if (item.name.StartsWith("Hall · painted waist height", StringComparison.Ordinal)) Assign(item, art.OlivePaint);
                if (item.name is "Hall skirting" or "Old coat rail" or "Hall · worn border strip")
                    Assign(item, art.DarkWood);
            }

            // The narrow runner is below the shoe soles; no collider or shadow extrusion crosses the passage.
            Transform runner = Box(build, "Threadbare runner below the coat hooks",
                6.42f, .008f, -.028f, 2.64f, .012f, .57f, art.Runner);
            runner.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (float side = -1; side <= 1; side += 2)
            {
                var hem = Box(build, "Darned selvedge", 6.42f, .016f, -.028f + side * .255f,
                    2.57f, .004f, .013f, art.Linen);
                hem.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            Transform rack = Group(build, "Keys and faded mail pocket", new(7.46f,1.30f,.784f));
            Model(rack, "Oiled wood rail", Mesh("Mail rack beveled back", () => BorderedCard(.34f,.15f,.037f)),
                art.Walnut, Vector3.zero, Vector3.one);
            Box(rack, "Folded receipt", -.061f, .062f,-.039f,.095f,.109f,.006f,art.Paper)
                .localRotation = Quaternion.Euler(0,0,-13);
            Box(rack, "Edge of mail pocket", -.057f, -.019f,-.055f,.17f,.061f,.026f,art.DarkWood);
            for (int i = 0; i < 2; i++)
            {
                var key = Model(rack, "Old brass key", Mesh("Offset ward key", Key), art.Brass,
                    new(.055f+i*.054f,-.069f,-.048f),Vector3.one);
                key.localRotation = Quaternion.Euler(0, 0, i == 0 ? 9f : -16f);
            }
        }

        private static void DressBedroomSide(Transform apartment, Surfaces art)
        {
            Transform build = Group(apartment, Dressing);
            // Intro-only cameo on the far-side plaster. The additive bedroom prefab and gameplay geometry are untouched.
            Transform place = PlaceNote(build, "Old photo tucked beside the desk", new(12.12f,1.61f,2.231f), -7f, art,
                AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/Family Photograph B.png"));
            place.localScale = Vector3.one * .71f;
        }

        private static Transform PlaceNote(Transform build, string name, Vector3 pos, float roll, Surfaces art,
            Texture2D photo = null)
        {
            Transform mount = Group(build,name,pos);
            mount.localRotation = Quaternion.Euler(0,0,roll);
            AddCard(mount, "Aged backing", art.DarkWood, .262f,.325f,.020f, .0f);
            var paper = photo == null ? art.List : Material("Bedside photo print", "#DECDB3", .30f, photo);
            AddCard(mount, "Printed paper", paper, .231f,.291f,.005f,-.014f);
            Box(mount, "Old drawing pin", .014f,.143f,-.023f,.012f,.012f,.008f,art.Brass);
            return mount;
        }

        private static void AddCard(Transform parent, string name, Material material, float w, float h, float d, float z)
        {
            string key = w > .25f ? "Rounded note backing" : "Rounded note face";
            Model(parent, name, Mesh(key, () => BorderedCard(w,h,d)), material, new(0,0,z),Vector3.one);
        }

        private static void Assign(Transform item, Material material)
        {
            if (item == null || !item.TryGetComponent(out Renderer renderer)) return;
            renderer.sharedMaterial = material;
            Record(renderer);
        }

        private static void ReplaceMesh(Transform item, Mesh mesh, Material material)
        {
            if (!item.TryGetComponent(out MeshFilter filter)) return;
            filter.sharedMesh = mesh;
            Record(filter);
            Assign(item, material);
        }

        private static void Record(UnityEngine.Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static Mesh Mesh(string name, Func<Mesh> create)
        {
            EnsureFolder(Meshes);
            string path = Meshes + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = create();
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int last = path.LastIndexOf('/');
            string parent = path[..last];
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path[(last+1)..]);
        }

        private static Material Material(string name, string tint, float smoothness, Texture2D texture = null,
            Texture2D normal = null, float metallic = 0, Vector2? tiling = null, bool twoSided = false)
        {
            EnsureFolder(Materials);
            string path = Materials + "/" + name + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result != null) return result;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("The intro set requires the existing URP/Lit shader.");
            result = new Material(shader) { name = name };
            result.SetColor("_BaseColor", PrototypeArt.Hex(tint));
            result.SetFloat("_Smoothness", smoothness);
            result.SetFloat("_Metallic", metallic);
            result.SetFloat("_Cull", twoSided ? 0f : 2f);
            result.doubleSidedGI = twoSided;
            if (texture != null) result.SetTexture("_BaseMap", texture);
            if (tiling.HasValue) result.SetTextureScale("_BaseMap", tiling.Value);
            if (normal != null)
            {
                result.SetTexture("_BumpMap", normal);
                result.SetFloat("_BumpScale", .49f);
                result.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(result, path);
            return result;
        }

        private sealed class Surfaces
        {
            public readonly Material Wall = Finish("Printed wallpaper", "wallpaper", "#F2EBDF", .14f, new(2.1f,1f));
            public readonly Material HallPaint = Finish("Ecru corridor paint", "paint", "#D8C6AA", .23f, new(2f,1f));
            public readonly Material OlivePaint = Finish("Hand-painted olive panels", "paint", "#8B9274", .31f, new(2.7f,1f));
            public readonly Material Ceiling = Tinted("Cream plaster", "paint", "#EEE8DB", .12f);
            public readonly Material Floor = Finish("Resilient linoleum with worn seams", "linoleum", "#D6C8BE", .26f, new(4.5f,3.8f));
            public readonly Material Walnut = Finish("Hand-oiled walnut", "walnut", "#ECDFCF", .33f, new(1f,1f));
            public readonly Material DarkWood = Finish("Darkened joinery", "walnut", "#9F8E83", .37f, new(1.7f,1f));
            public readonly Material Linen = Finish("Woven table linen", "linen", "#E1D9CE", .11f, new(2f,1f));
            public readonly Material Runner = Finish("Burgundy wool", "wool", "#A37872", .13f, new(2f,1f));
            public readonly Material Curtain = Finish("Smoke blue curtain", "wool", "#81959D", .19f, new(1.3f,1.8f), true);
            public readonly Material Shade = Finish("Butter muslin shade", "linen", "#E7BC92", .10f, new(2f,1f), true);
            public readonly Material Window = Material("Blue night glass", "#5A6870", .63f, metallic:.19f);
            public readonly Material Tumbler = TranslucentGlass();
            public readonly Material Ceramic = Material("Warm porcelain glaze", "#DCCFB9", .55f);
            public readonly Material BrushedMetal = Material("Cutlery stainless", "#ADA4A1", .38f, metallic:.78f);
            public readonly Material Brass = Material("Oxidized brass", "#AB9169", .34f, metallic:.60f);
            public readonly Material Paper = Material("Warm uncoated stock", "#DECFAB", .17f);
            public readonly Material List = Material("Folded shopping note", "#F4E9D1", .18f,
                AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "shopping-note.png"));

            private static Material Tinted(string name, string key, string tint, float smoothness) =>
                Finish(name,key,tint,smoothness,Vector2.one);
            private static Material Finish(string name, string key, string tint, float smoothness, Vector2 tile, bool both = false)
            {
                Texture2D Base(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + key + suffix + ".png")
                    ?? throw new InvalidOperationException("Missing intro texture: " + key + suffix);
                return Material(name,tint,smoothness,Base("-base"),Base("-normal"),tiling:tile,twoSided:both);
            }
        }

        private static Material TranslucentGlass()
        {
            var material = Material("Worn clear table glass", "#C9C8BB", .71f, twoSided:true);
            Color tint = material.GetColor("_BaseColor");
            tint.a = .27f;
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh ClothLip()
        {
            const int columns = 48;
            const int rows = 8;
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var ids = new List<int>();
            for (int j=0;j<=rows;j++)
            for (int i=0;i<=columns;i++)
            {
                float u=i/(float)columns, v=j/(float)rows;
                float ripple=Mathf.Sin(u*69f)+.41f*Mathf.Sin(u*109f+.4f);
                p.Add(new Vector3((u-.5f)*2.5f,-v*(.136f+.012f*ripple),
                    -.003f-Mathf.Sqrt(v)*(.009f+.012f*ripple)));
                uv.Add(new Vector2(u,1-v));
                if (i==columns || j==rows) continue;
                int a=p.Count-1, b=a+columns+1;
                ids.AddRange(new[]{a,a+1,b,a+1,b+1,b});
            }
            return Assemble(p,uv,ids);
        }

        private static Mesh Turned((float radius,float y)[] profile, int radial)
        {
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var ids = new List<int>();
            for (int ring = 0; ring < profile.Length; ring++)
            for (int i = 0; i <= radial; i++)
            {
                float f = i / (float)radial;
                float angle = f * Mathf.PI * 2;
                float r = Mathf.Max(.0003f,profile[ring].radius);
                p.Add(new Vector3(r*Mathf.Cos(angle),profile[ring].y,r*Mathf.Sin(angle)));
                uv.Add(new Vector2(f,ring / (float)(profile.Length-1)));
                if (i == radial || ring == profile.Length - 1) continue;
                int a = p.Count - 1;
                int b = a + radial + 1;
                ids.AddRange(new[] {a,b,a+1,a+1,b,b+1});
            }
            Mesh result = Assemble(p,uv,ids);
            // Merge only the normal vectors at the U seam, retaining the two texture coordinates.
            Vector3[] normals = result.normals;
            for (int i = 0; i < profile.Length; ++i)
            {
                int begin = i*(radial+1);
                Vector3 n = (normals[begin]+normals[begin+radial]).normalized;
                normals[begin] = normals[begin+radial] = n;
            }
            result.normals = normals;
            result.RecalculateTangents();
            return result;
        }

        private static Mesh Curtain(float side)
        {
            const int columns = 42;
            const int rows = 21;
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var ids = new List<int>();
            for (int j = 0; j <= rows; ++j)
            for (int i = 0; i <= columns; ++i)
            {
                float u = i/(float)columns;
                float v = j/(float)rows;
                float pleat = Mathf.Sin(2*Mathf.PI*(u*5.2f + v*.23f));
                float hang = 1.59f + .041f*pleat*(v*v) + .043f*Mathf.Cos(u*8.6f)*v;
                float width = Mathf.Lerp(.49f,.65f,v);
                p.Add(new Vector3((u-.5f)*width+side*.065f*Mathf.Sin(v*2.7f),-v*hang,
                    (.031f+v*.035f)*pleat+ .014f*Mathf.Sin(u*21f-v*7.1f)));
                uv.Add(new Vector2(u,1-v));
                if (i == columns || j == rows) continue;
                int a = p.Count - 1;
                int b = a + columns + 1;
                ids.AddRange(new[]{a,a+1,b,a+1,b+1,b});
            }
            return Assemble(p,uv,ids);
        }

        private static Mesh BorderedCard(float width,float height,float depth)
        {
            var shape = new List<Vector2>();
            float r = Mathf.Min(width,height)*.062f;
            for (int i=0;i<4;i++)
            {
                Vector2 c = new(i is 0 or 3 ? width*.5f-r : -width*.5f+r,
                    i<2 ? height*.5f-r : -height*.5f+r);
                for (int step=0;step<4;step++)
                {
                    float a = (i+step/3f)*Mathf.PI*.5f;
                    shape.Add(c+r*new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
                }
            }
            return ExtrudeOutline(shape,depth);
        }

        private static Mesh Key() => ExtrudeOutline(new List<Vector2> {
            new(-.015f,.005f),new(-.013f,.023f),new(0,.032f),new(.013f,.023f),new(.015f,.005f),
            new(.005f,-.009f),new(.004f,-.039f),new(.012f,-.040f),new(.012f,-.047f),new(.007f,-.047f),
            new(.007f,-.051f),new(.012f,-.052f),new(.012f,-.059f),new(-.004f,-.060f),new(-.006f,-.009f)
        }, .005f);

        private static Mesh ExtrudeOutline(List<Vector2> shape, float depth)
        {
            float area = 0;
            for (int i=0;i<shape.Count;i++)
            {
                Vector2 a = shape[i], b = shape[(i+1)%shape.Count];
                area += Cross(a,b);
            }
            if (area < 0) shape.Reverse();
            Vector2 min = new(shape.Min(x=>x.x),shape.Min(x=>x.y));
            Vector2 max = new(shape.Max(x=>x.x),shape.Max(x=>x.y));
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var ids = new List<int>();
            List<int> remaining = Enumerable.Range(0,shape.Count).ToList();
            var cap = new List<int>();
            while (remaining.Count > 3)
            {
                bool removed = false;
                for (int i=0;i<remaining.Count;i++)
                {
                    int a = remaining[(i+remaining.Count-1)%remaining.Count], b = remaining[i],
                        c = remaining[(i+1)%remaining.Count];
                    Vector2 va = shape[a], vb = shape[b], vc = shape[c];
                    if (Cross(vb-va,vc-va) <= 1e-10f) continue;
                    if (remaining.Any(k => k!=a && k!=b && k!=c &&
                        Cross(vb-va,shape[k]-va) >= -1e-10f &&
                        Cross(vc-vb,shape[k]-vb) >= -1e-10f &&
                        Cross(va-vc,shape[k]-vc) >= -1e-10f)) continue;
                    cap.AddRange(new[]{a,b,c});
                    remaining.RemoveAt(i);
                    removed = true;
                    break;
                }
                if (!removed) throw new InvalidOperationException("Bad silhouette in intro set.");
            }
            cap.AddRange(remaining);
            for (int k=0;k<2;k++)
            {
                float z = depth*(k-.5f);
                int origin = p.Count;
                foreach(Vector2 pt in shape) Add(pt,z);
                for (int i=0;i<cap.Count;i+=3)
                {
                    int a = origin+cap[i], b = origin+cap[i+1], c=origin+cap[i+2];
                    ids.AddRange(k == 0 ? new[]{c,b,a} : new[]{a,b,c});
                }
            }
            for (int i=0;i<shape.Count;i++)
            {
                int a = p.Count;
                Vector2 u = shape[i], v = shape[(i+1)%shape.Count];
                Add(u,-depth*.5f); Add(v,-depth*.5f); Add(v,depth*.5f); Add(u,depth*.5f);
                ids.AddRange(new[]{a,a+1,a+2,a,a+2,a+3});
            }
            return Assemble(p,uv,ids);

            static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;

            void Add(Vector2 q,float z)
            {
                p.Add(new Vector3(q.x,q.y,z));
                uv.Add(new Vector2((q.x-min.x)/(max.x-min.x),(q.y-min.y)/(max.y-min.y)));
            }
        }

        private static Mesh Assemble(List<Vector3> p,List<Vector2> uv,List<int> ids)
        {
            var result = new Mesh();
            result.SetVertices(p);
            result.SetUVs(0,uv);
            result.SetTriangles(ids,0);
            result.RecalculateNormals();
            result.RecalculateTangents();
            result.RecalculateBounds();
            return result;
        }
    }
}
