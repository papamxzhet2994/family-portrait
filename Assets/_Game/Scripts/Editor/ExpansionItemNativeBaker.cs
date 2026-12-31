using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // One static mesh per approved item. Source FBX import matrix is not
    // assumed to be identity: fit against the independent Blender roundtrip
    // per-slot envelopes. This catches axis, unit and X-reflection mistakes.
    public static class ExpansionItemNativeBaker
    {
        private const string Art = "Assets/_Game/Art/Items/ExpansionItemModels/";
        private const string Resource = "Assets/_Game/Floors/ChildhoodII/Resources/ExpansionItemModels/";
        private const float Fit = .0015f;
        private sealed class Slot
        {
            public readonly string Name;
            public readonly int Triangles;
            public readonly Vector3 Min, Max;
            public readonly float Roughness, Metallic;
            public Slot(string name, int triangles, Vector3 min, Vector3 max, float roughness, float metallic)
            { Name=name;Triangles=triangles;Min=min;Max=max;Roughness=roughness;Metallic=metallic; }
        }
        private sealed class Item
        {
            public readonly string Id;
            public readonly int Triangles;
            public readonly Vector3 Min, Max;
            public readonly Slot[] Slots;
            public Item(string id, int triangles, Vector3 min, Vector3 max, params Slot[] slots)
            { Id = id; Triangles = triangles; Min = min; Max = max; Slots = slots; }
        }

        private static readonly Item[] Approved =
        {
            new Item("uncontrolled_anger", 3076, new Vector3(-0.204017177f, 0.000499977f, -0.186286122f), new Vector3(0.213127196f, 0.569000006f, 0.226999998f),
                new Slot("Fist_KnuckleLeather", 872, new Vector3(-0.183790088f, 0.226685181f, -0.059641514f), new Vector3(0.213127196f, 0.569000006f, 0.197871715f), 0.649999976f, 0.000000000f),
                new Slot("Fist_TerracottaLeather", 1148, new Vector3(-0.183736458f, 0.069254830f, -0.091522887f), new Vector3(0.133290067f, 0.547124684f, 0.196286455f), 0.720000029f, 0.000000000f),
                new Slot("Fist_DarkSeams", 168, new Vector3(-0.167246491f, 0.344570756f, 0.147943869f), new Vector3(0.132261246f, 0.445894629f, 0.195557848f), 0.829999983f, 0.000000000f),
                new Slot("Base_WornEdges", 408, new Vector3(-0.204017177f, 0.017403390f, -0.183691427f), new Vector3(0.206725016f, 0.153392091f, 0.226999998f), 0.680000007f, 0.000000000f),
                new Slot("Base_TarredAsh", 256, new Vector3(-0.201832116f, 0.000499977f, -0.179671794f), new Vector3(0.204167888f, 0.127772823f, 0.224328205f), 0.720000029f, 0.000000000f),
                new Slot("Fist_TarnishedBrass", 224, new Vector3(-0.184468076f, 0.084066980f, -0.186286122f), new Vector3(0.184594989f, 0.173420772f, 0.182773173f), 0.479999989f, 0.500000000f)),
            new Item("inner_demons", 9806, new Vector3(-0.329956889f, 0.009499971f, -0.214588419f), new Vector3(0.314239979f, 0.532999218f, 0.243411571f),
                new Slot("MaskPedestal_OldBrass", 216, new Vector3(-0.228206933f, 0.100300580f, -0.214588419f), new Vector3(0.239850163f, 0.135223940f, 0.243411571f), 0.569999993f, 0.479999989f),
                new Slot("MaskPedestal_EbonizedWood", 432, new Vector3(-0.286595672f, 0.009499971f, -0.212392166f), new Vector3(0.298005760f, 0.133228332f, 0.237987250f), 0.750000000f, 0.000000000f),
                new Slot("Mask_DeepHollows", 1758, new Vector3(-0.293765485f, 0.127741843f, -0.088434242f), new Vector3(0.286512524f, 0.471477568f, 0.112383336f), 0.930000007f, 0.000000000f),
                new Slot("Mask_DriedWine", 2096, new Vector3(-0.302795321f, 0.077000000f, 0.019134531f), new Vector3(-0.156311318f, 0.299553335f, 0.099590525f), 0.860000014f, 0.000000000f),
                new Slot("Mask_WornIvoryEdges", 608, new Vector3(-0.329956889f, 0.172015294f, -0.024391359f), new Vector3(0.250550002f, 0.321604192f, 0.112958275f), 0.779999971f, 0.000000000f),
                new Slot("Mask_PlasterMauve", 2348, new Vector3(-0.116818510f, 0.181484565f, -0.146822378f), new Vector3(0.127500594f, 0.532999218f, 0.025516128f), 0.860000014f, 0.000000000f),
                new Slot("Mask_AshViolet", 2348, new Vector3(0.133516058f, 0.093238160f, -0.005783705f), new Vector3(0.314239979f, 0.337410659f, 0.113974907f), 0.860000014f, 0.000000000f)),
            new Item("screaming_mirror", 4228, new Vector3(-0.305999994f, -0.000000027f, -0.194000006f), new Vector3(0.305999994f, 0.734729350f, 0.149182990f),
                new Slot("Mirror_DarkenedBack", 728, new Vector3(-0.304477602f, 0.099818856f, -0.146759585f), new Vector3(0.305999994f, 0.734729350f, 0.145327628f), 0.779999971f, 0.000000000f),
                new Slot("Mirror_PewterRim", 416, new Vector3(-0.264104486f, 0.154105440f, -0.060648326f), new Vector3(0.262582093f, 0.709326446f, 0.148558885f), 0.419999987f, 0.649999976f),
                new Slot("Mirror_DarkFractures", 242, new Vector3(-0.238156497f, 0.225728959f, -0.034900151f), new Vector3(0.231655717f, 0.663774192f, 0.128241658f), 0.620000005f, 0.000000000f),
                new Slot("Mirror_PatinaBrass", 1716, new Vector3(-0.179491162f, 0.056987967f, -0.172449619f), new Vector3(0.177968770f, 0.725114405f, -0.009417201f), 0.449999988f, 0.579999983f),
                new Slot("Mirror_QuietGlass", 62, new Vector3(-0.245151743f, 0.176781818f, -0.047196385f), new Vector3(0.243629366f, 0.692010999f, 0.141793281f), 0.239999995f, 0.579999983f),
                new Slot("Mirror_WornWalnut", 944, new Vector3(-0.305999994f, -0.000000027f, -0.194000006f), new Vector3(0.304477602f, 0.730902553f, 0.149182990f), 0.689999998f, 0.000000000f),
                new Slot("Mirror_SilverChips", 120, new Vector3(-0.236203164f, 0.350194842f, -0.033007391f), new Vector3(0.232455477f, 0.663663805f, 0.082801566f), 0.360000014f, 0.449999988f))
        };

        // Unity's imported hierarchy carries its unit/axis conversion.
        // Perform handedness correction only if every independent authored
        // material check agrees, and reject any ambiguous orientation.
        public static void Bake()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit is required.");
            Directory.CreateDirectory(Resource);
            AssetDatabase.Refresh();
            foreach (var item in Approved)
            {
                string dir = Art + item.Id + "/";
                string path = dir + item.Id + "_Static.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!importer) throw new InvalidOperationException("Missing source " + path);
                bool wasReadable = importer.isReadable;
                if (!wasReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
                try
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var filter = model.GetComponentsInChildren<MeshFilter>(true).Single();
                    var original = filter.sharedMesh;
                    if (original.subMeshCount != item.Slots.Length || original.uv.Length != original.vertexCount ||
                        original.normals.Length != original.vertexCount)
                        throw new InvalidOperationException("Unexpected source submeshes or vertex channels " + path);

                    Matrix4x4 unity = filter.transform.localToWorldMatrix;
                    Matrix4x4 flipped = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * unity;
                    var fit = new[] { unity, flipped }.Select(m => (matrix:m, slots:MatchSlots(original,m,item))).Where(x=>x.slots!=null).ToArray();
                    if (fit.Length != 1)
                        throw new InvalidOperationException("Cannot uniquely fit source handedness " + path);
                    var matrix = fit[0].matrix;
                    var slots = fit[0].slots;
                    var mesh = Object.Instantiate(original);
                    mesh.name = item.Id + "_Native";
                    var v = mesh.vertices; var n = mesh.normals; var t = mesh.tangents;
                    var inverseTranspose = matrix.inverse.transpose;
                    for (int i=0;i<v.Length;i++) v[i] = matrix.MultiplyPoint3x4(v[i]);
                    for (int i=0;i<n.Length;i++) n[i] = inverseTranspose.MultiplyVector(n[i]).normalized;
                    for (int i=0;i<t.Length;i++)
                    {
                        Vector3 d = matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;
                        t[i] = new Vector4(d.x,d.y,d.z,t[i].w*Mathf.Sign(matrix.determinant));
                    }
                    if (matrix.determinant < 0)
                    {
                        for (int s=0;s<mesh.subMeshCount;s++)
                        {
                            var indices = mesh.GetTriangles(s,true);
                            for(int i=0;i<indices.Length;i+=3) (indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                            mesh.SetTriangles(indices,s,false);
                        }
                    }
                    mesh.vertices=v; mesh.normals=n;
                    if(t.Length==v.Length) mesh.tangents=t; else mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    if (!Fits(mesh.bounds.min, item.Min) || !Fits(mesh.bounds.max, item.Max) ||
                        mesh.triangles.Length != item.Triangles*3)
                        throw new InvalidOperationException("Native bounds/triangle mismatch " + path);
                    var materials = new Material[slots.Length];
                    for(int i=0;i<slots.Length;i++) materials[i]=BakeMaterial(dir,slots[i],shader);
                    string nativePath=dir+item.Id+"_Native.asset";
                    var saved=AssetDatabase.LoadAssetAtPath<Mesh>(nativePath);
                    if (saved==null) { AssetDatabase.CreateAsset(mesh,nativePath); saved=mesh; }
                    else { EditorUtility.CopySerialized(mesh,saved); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(saved); }

                    var go = new GameObject(item.Id);
                    try
                    {
                        go.AddComponent<MeshFilter>().sharedMesh=saved;
                        var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=materials;
                        // Preserve original pickup policy; in particular the mirror
                        // attack prop must not introduce dynamic shadows or bodies.
                        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                        if (!PrefabUtility.SaveAsPrefabAsset(go,Resource+item.Id+".prefab"))
                            throw new InvalidOperationException("Could not save " + item.Id);
                    }
                    finally { Object.DestroyImmediate(go); }
                    Debug.Log($"FP_EXPANSION_ITEM_NATIVE {item.Id} {saved.bounds} tris={item.Triangles} materials={string.Join(",",materials.Select(m=>m.name))} handedness={matrix.determinant}");
                }
                finally
                {
                    if(!wasReadable)
                    {
                        importer=(ModelImporter)AssetImporter.GetAtPath(path);
                        importer.isReadable=false;importer.SaveAndReimport();
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static bool Fits(Vector3 a,Vector3 b) => Vector3.Distance(a,b)<Fit;
        private static Slot[] MatchSlots(Mesh mesh, Matrix4x4 matrix, Item item)
        {
            var mapped=new Slot[mesh.subMeshCount]; var vertices=mesh.vertices;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                if(mesh.GetTopology(s)!=MeshTopology.Triangles)return null;
                int[] ix=mesh.GetTriangles(s,true);
                Vector3 lo=Vector3.one*float.PositiveInfinity, hi=Vector3.one*float.NegativeInfinity;
                foreach(int i in ix){var p=matrix.MultiplyPoint3x4(vertices[i]);lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
                var matches=item.Slots.Where(q=>q.Triangles*3==ix.Length&&Fits(lo,q.Min)&&Fits(hi,q.Max)).ToArray();
                if(matches.Length!=1 || mapped.Contains(matches[0]))return null;
                mapped[s]=matches[0];
            }
            return mapped;
        }

        private static Material BakeMaterial(string dir, Slot slot, Shader shader)
        {
            string texPath=dir+slot.Name+"_BaseColor.png";
            var imp=AssetImporter.GetAtPath(texPath) as TextureImporter;
            if(!imp)throw new InvalidOperationException("Missing texture "+texPath);
            if(!imp.sRGBTexture || imp.textureType!=TextureImporterType.Default || imp.maxTextureSize != 1024)
            {
                imp.sRGBTexture=true;imp.textureType=TextureImporterType.Default;imp.maxTextureSize=1024;imp.SaveAndReimport();
            }
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if(!tex)throw new InvalidOperationException("Invalid texture "+texPath);
            string matPath=dir+slot.Name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!mat){mat=new Material(shader){name=slot.Name};AssetDatabase.CreateAsset(mat,matPath);}
            else mat.shader=shader;
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",tex);
            mat.SetFloat("_Metallic",slot.Metallic);
            mat.SetFloat("_Smoothness",1f-slot.Roughness);
            mat.SetFloat("_Surface",0f);mat.SetFloat("_AlphaClip",0f);
            mat.DisableKeyword("_ALPHATEST_ON");mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_ReceiveShadows",0f);mat.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}