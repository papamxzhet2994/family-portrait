using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Native skin, not the FBX subasset. Fit imported root axes/units against every
    // exact live procedural rest joint, then remap all imported weights by bone name.
    public static class OtherMeEmptyShadowBaker
    {
        private const string Source = "Assets/_Game/Art/Models/OtherMeEmptyShadow/OtherMe_ShadowTextile_V7c.fbx";
        private const string Output = "Assets/_Game/Floors/ChildhoodII/Resources/OtherMeEmptyShadow/";
        private static readonly string[] Names = { "Pelvis", "Chest", "Throat", "Head", "Jaw", "LeftPad", "RightPad", "LeftBrow", "RightBrow", "LeftCollar", "LeftShoulder", "LeftElbow", "LeftHand", "LeftThumb", "LeftClaw", "RightCollar", "RightShoulder", "RightElbow", "RightHand", "RightThumb", "RightClaw", "LeftHip", "LeftKnee", "LeftAnkle", "LeftToe", "RightHip", "RightKnee", "RightAnkle", "RightToe", "Cable", "CrownSplinter", "LeftSplinter", "RightSplinter", "BackSplinter", "Headband", "RibFan", "SplitSeam" };
        private static readonly Vector3[] Rest = {
            new Vector3(0.000000000f, 1.055000000f, 0.000000000f),
            new Vector3(0.000000000f, 1.275000000f, 0.000000000f),
            new Vector3(-0.018000000f, 1.755000000f, 0.035000000f),
            new Vector3(-0.042999998f, 1.890000000f, 0.070999995f),
            new Vector3(-0.060999997f, 2.033000000f, 0.190999980f),
            new Vector3(-0.385000000f, 2.144000000f, 0.058999993f),
            new Vector3(0.290000020f, 2.200000000f, 0.038999993f),
            new Vector3(-0.177000000f, 2.192000000f, 0.332000020f),
            new Vector3(0.090000000f, 2.237000000f, 0.311999980f),
            new Vector3(-0.320000000f, 1.668000000f, -0.005000000f),
            new Vector3(-0.392000000f, 1.625999900f, -0.005000000f),
            new Vector3(-0.392000000f, 1.260999900f, -0.005000000f),
            new Vector3(-0.392000000f, 0.940999900f, -0.017000000f),
            new Vector3(-0.336999980f, 0.867999900f, 0.009000000f),
            new Vector3(-0.420000000f, 0.836999900f, 0.004999999f),
            new Vector3(0.320000000f, 1.668000000f, -0.005000000f),
            new Vector3(0.392000000f, 1.625999900f, -0.005000000f),
            new Vector3(0.392000000f, 1.155999900f, -0.005000000f),
            new Vector3(0.392000000f, 0.735999940f, -0.017000000f),
            new Vector3(0.336999980f, 0.662999900f, 0.009000000f),
            new Vector3(0.420000000f, 0.631999970f, 0.004999999f),
            new Vector3(-0.173000000f, 0.979999960f, 0.000000000f),
            new Vector3(-0.198000000f, 0.538999900f, 0.039000000f),
            new Vector3(-0.180000000f, 0.140999910f, 0.018000001f),
            new Vector3(-0.180000000f, 0.128999920f, 0.188000010f),
            new Vector3(0.173000000f, 0.979999960f, 0.000000000f),
            new Vector3(0.198000000f, 0.538999900f, 0.039000000f),
            new Vector3(0.180000000f, 0.140999910f, 0.018000001f),
            new Vector3(0.180000000f, 0.128999920f, 0.188000010f),
            new Vector3(-0.435000000f, 2.004000000f, -0.021000005f),
            new Vector3(0.267000020f, 2.380000000f, 0.083000000f),
            new Vector3(-0.482999980f, 2.020000000f, 0.151000000f),
            new Vector3(0.450000000f, 1.555000000f, 0.120000000f),
            new Vector3(-0.210000000f, 1.875000000f, -0.250000000f),
            new Vector3(-0.042999998f, 1.890000000f, 0.070999995f),
            new Vector3(-0.220000000f, 1.385000000f, -0.140000000f),
            new Vector3(0.066000000f, 1.285000000f, -0.028000000f)
        };
        private static readonly string[] Slots = { "00Cloth", "01Void", "02Collar", "03Patch", "04Thread", "05Sleeve", "06Fracture", "07Headphones", "08Metal" };
        private static readonly string[] ImportedNames = { "othermewornadambody", "emptyshadowsolidvoid", "fadedtornribknitcollar", "weathereddarkbrowngreycanvasrepair", "fadedrepairthread", "saggingsleeveactualadamwornfabric", "splitmirrordarkfloatingfracture", "othermedamagedactualheadphones", "headbanddamagedexposedmetal" };

        [MenuItem("Family Portrait/Art/Bake Other Me Empty Shadow")]
        public static void Bake()
        {
            Directory.CreateDirectory(Output);
            var importer = AssetImporter.GetAtPath(Source) as ModelImporter;
            if (!importer) throw new InvalidOperationException("Missing approved Other Me FBX: " + Source);
            bool readable = importer.isReadable;
            if (!readable) { importer.isReadable = true; importer.SaveAndReimport(); }
            GameObject instance = null;
            try
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
                if (!model) throw new InvalidOperationException("Approved Other Me FBX did not import.");
                instance = Object.Instantiate(model);
                instance.transform.position = Vector3.zero; // Keep authored FBX root axis/unit matrices.
                var parts = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (parts.Length != 4) throw new InvalidOperationException($"Expected 4 weighted FBX parts, got {parts.Length}.");
                var transforms = instance.GetComponentsInChildren<Transform>(true);
                var imported = Names.Select(n => transforms.Single(t => t.name == n).position).ToArray();
                Matrix4x4 toScaffold = FitRest(imported, out float error, out float scale);
                if (error > .0002f) throw new InvalidOperationException($"Other Me FBX axis/unit fit failed: {error:F7}m.");
                var positions = new List<Vector3>(); var normals = new List<Vector3>(); var tangents = new List<Vector4>();
                var uvs = new List<Vector2>(); var colors = new List<Color>(); var weights = new List<BoneWeight>();
                var indices = Slots.Select(_ => new List<int>()).ToArray();
                foreach (var part in parts.OrderBy(p => p.name, StringComparer.Ordinal))
                {
                    Mesh source = part.sharedMesh;
                    if (!source || !source.isReadable || source.boneWeights.Length != source.vertexCount)
                        throw new InvalidOperationException("Missing readable weighted mesh: " + part.name);
                    if (part.sharedMaterials.Length != source.subMeshCount)
                        throw new InvalidOperationException("Material/submesh mismatch: " + part.name);
                    var remap = part.bones.Select(t => Array.IndexOf(Names, t.name)).ToArray();
                    if (remap.Any(i => i < 0)) throw new InvalidOperationException("Unexpected source bone: " + part.name);
                    Matrix4x4 mat = toScaffold * part.transform.localToWorldMatrix;
                    Matrix4x4 normalMat = mat.inverse.transpose;
                    float sign = Mathf.Sign(mat.determinant);
                    int offset = positions.Count;
                    var vv = source.vertices; var nn = source.normals; var tt = source.tangents; var uv = source.uv; var col = source.colors; var bw = source.boneWeights;
                    if (nn.Length != vv.Length || uv.Length != vv.Length) throw new InvalidOperationException("Missing normals/UV: " + part.name);
                    for (int i = 0; i < vv.Length; i++)
                    {
                        positions.Add(mat.MultiplyPoint3x4(vv[i]));
                        normals.Add(normalMat.MultiplyVector(nn[i]).normalized);
                        if (tt.Length == vv.Length)
                        {
                            Vector3 v = mat.MultiplyVector(new Vector3(tt[i].x, tt[i].y, tt[i].z)).normalized;
                            tangents.Add(new Vector4(v.x, v.y, v.z, tt[i].w * sign));
                        }
                        else tangents.Add(Vector4.zero);
                        uvs.Add(uv[i]); colors.Add(col.Length == vv.Length ? col[i] : Color.white);
                        var w = bw[i]; float sum = w.weight0 + w.weight1 + w.weight2 + w.weight3;
                        if (sum < .999f || sum > 1.001f) throw new InvalidOperationException("Non-normalized imported weight: " + part.name + "/" + i);
                        w.boneIndex0 = Map(w.boneIndex0, w.weight0); w.boneIndex1 = Map(w.boneIndex1, w.weight1);
                        w.boneIndex2 = Map(w.boneIndex2, w.weight2); w.boneIndex3 = Map(w.boneIndex3, w.weight3);
                        w.weight0 /= sum; w.weight1 /= sum; w.weight2 /= sum; w.weight3 /= sum; weights.Add(w);
                        int Map(int index, float weight)
                        {
                            if (weight <= 0f) return 0;
                            if (index < 0 || index >= remap.Length) throw new InvalidOperationException("Invalid source joint index");
                            return remap[index];
                        }
                    }
                    for (int s = 0; s < source.subMeshCount; s++)
                    {
                        if (source.GetTopology(s) != MeshTopology.Triangles) throw new InvalidOperationException("Non-triangle submesh");
                        int[] tri = source.GetTriangles(s, true);
                        if (tri.Length == 0) continue;
                        var material = part.sharedMaterials[s];
                        if (!material) throw new InvalidOperationException("Imported material name missing: " + part.name + "/" + s);
                        int slot = Slot(material.name);
                        for (int j = 0; j < tri.Length; j += 3)
                        {
                            indices[slot].Add(offset + tri[j]);
                            indices[slot].Add(offset + tri[j + (sign < 0 ? 2 : 1)]);
                            indices[slot].Add(offset + tri[j + (sign < 0 ? 1 : 2)]);
                        }
                    }
                }
                for (int s = 0; s < Slots.Length - 1; s++) if (indices[s].Count == 0)
                    throw new InvalidOperationException("Missing approved surface slot: " + Slots[s]);
                var mesh = new Mesh { name = "OtherMe_EmptyShadow_V7c_Native", indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetColors(colors);
                mesh.boneWeights = weights.ToArray();
                // The live Skeleton() creates translation-only rest matrices before Pose().
                mesh.bindposes = Rest.Select(v => Matrix4x4.Translate(-v)).ToArray();
                mesh.subMeshCount = Slots.Length;
                for (int s = 0; s < Slots.Length; s++) mesh.SetTriangles(indices[s], s, false);
                if (tangents.All(t => t.sqrMagnitude > .001f)) mesh.SetTangents(tangents); else mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                if (mesh.bounds.size.y < 2.45f || mesh.bounds.size.y > 2.70f || mesh.bounds.size.x > 1.55f || mesh.bounds.min.y < -.02f)
                    throw new InvalidOperationException("Native rest geometry incorrect: " + mesh.bounds);
                mesh = Save(mesh, Output + "NativeSkin.asset");
                BakeMaterials();
                AssetDatabase.SaveAssets();
                string[] used = indices.Select((t, i) => Slots[i] + ":" + t.Count / 3).ToArray();
                Debug.Log($"FP_OTHER_ME_NATIVE_BAKE joints={Names.Length}, maxFit={error:F8}m, scale={scale:G6}, det={toScaffold.determinant:G6}, vertices={positions.Count}, triangles={indices.Sum(t => t.Count / 3)}, bounds={mesh.bounds}, slots={string.Join(",", used)}");
            }
            finally
            {
                if (instance) Object.DestroyImmediate(instance);
                if (!readable) { importer.isReadable = false; importer.SaveAndReimport(); }
            }
        }

        private static int Slot(string name)
        {
            string normalized = new string(name.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            for (int i = 0; i < ImportedNames.Length; i++) if (normalized.Contains(ImportedNames[i])) return i;
            throw new InvalidOperationException("Unmapped approved FBX material: " + name);
        }
        private static Matrix4x4 FitRest(Vector3[] source, out float error, out float scale)
        {
            Vector3 a = source.Aggregate(Vector3.zero, (s, v) => s + v) / source.Length;
            Vector3 b = Rest.Aggregate(Vector3.zero, (s, v) => s + v) / Rest.Length;
            float denominator = source.Sum(v => (v-a).sqrMagnitude);
            if (denominator < 1e-8f) throw new InvalidOperationException("Imported skeleton collapsed.");
            error = float.PositiveInfinity; scale = 0f; Matrix4x4 best = Matrix4x4.identity;
            int[][] perms = { new[]{0,1,2}, new[]{0,2,1}, new[]{1,0,2}, new[]{1,2,0}, new[]{2,0,1}, new[]{2,1,0} };
            foreach (var perm in perms)
            for (int flip = 0; flip < 8; flip++)
            {
                Matrix4x4 m = Matrix4x4.zero; m[3,3] = 1;
                for (int r = 0; r < 3; r++) m[r, perm[r]] = (flip & (1 << r)) == 0 ? 1f : -1f;
                float k = 0f;
                for (int i = 0; i < Rest.Length; i++) k += Vector3.Dot(m.MultiplyVector(source[i]-a), Rest[i]-b);
                k /= denominator;
                if (k <= 0f || float.IsNaN(k) || float.IsInfinity(k)) continue;
                for (int r = 0; r < 3; r++) m[r, perm[r]] *= k;
                Vector3 t = b - m.MultiplyVector(a); m.SetColumn(3, new Vector4(t.x, t.y, t.z, 1f));
                float max = 0f; for (int i = 0; i < Rest.Length; i++) max = Mathf.Max(max, Vector3.Distance(m.MultiplyPoint3x4(source[i]),Rest[i]));
                if (max < error) { error = max; scale = k; best = m; }
            }
            return best;
        }
        private static T Save<T>(T obj, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing) { AssetDatabase.CreateAsset(obj, path); return obj; }
            EditorUtility.CopySerialized(obj, existing); Object.DestroyImmediate(obj); EditorUtility.SetDirty(existing); return existing;
        }
        private static void BakeMaterials()
        {
            var cloth = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Models/AdamPlayable/Adam_Color.jpg");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Models/AdamPlayable/Adam_Normal.png");
            var headphones = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Models/AdamPlayable/Adam_Rebuild_Atlas.png");
            var lit = Shader.Find("Universal Render Pipeline/Lit"); var voidShader = Shader.Find("FamilyPortrait/OtherMeVoid");
            if (!cloth || !normal || !headphones || !lit || !voidShader) throw new InvalidOperationException("Missing native Other Me material input.");
            // Small original procedural woven tile for only the new collar/repair/thread; reuse Adam maps otherwise.
            var weave = new Texture2D(128,128,TextureFormat.RGBA32,true,false) { name = "Other Me woven repair microtexture", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var pixels = new Color32[128*128]; uint rng = 0x7AC59A1u;
            for (int y=0;y<128;y++) for (int x=0;x<128;x++)
            { rng = unchecked(rng*1664525u+1013904223u); float f = .76f+.10f*Mathf.Sin(x*Mathf.PI*.5f)+.07f*Mathf.Sin(y*Mathf.PI*.5f)+.07f*(rng>>24)/255f; byte v=(byte)Mathf.RoundToInt(Mathf.Clamp01(f)*255); pixels[y*128+x]=new Color32(v,v,v,255); }
            weave.SetPixels32(pixels);weave.Apply(true,false); weave = Save(weave,Output+"WovenRepair.asset");
            // Echo pads must actually lose their red pigment, not merely darken it
            // with a blue multiply. Resample the user-owned atlas once to a small
            // grayscale derivative; the warm boss still uses the original map.
            var sample=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
            if(!ImageConversion.LoadImage(sample,File.ReadAllBytes("Assets/_Game/Art/Models/AdamPlayable/Adam_Rebuild_Atlas.png")))
                throw new InvalidOperationException("Unable to read approved headphone atlas for cold copy.");
            var coldHeadphones=new Texture2D(512,512,TextureFormat.RGBA32,true,false){name="Other Me cold headphone atlas",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            var coldPixels=new Color32[512*512];
            for(int y=0;y<512;y++)for(int x=0;x<512;x++)
            {
                Color c=sample.GetPixelBilinear((x+.5f)/512f,(y+.5f)/512f);float lum=.3f*c.r+.59f*c.g+.11f*c.b;
                coldPixels[y*512+x]=new Color(lum,lum,lum,c.a);
            }
            coldHeadphones.SetPixels32(coldPixels);coldHeadphones.Apply(true,false);Object.DestroyImmediate(sample);
            coldHeadphones=Save(coldHeadphones,Output+"EchoHeadphonesDesaturated.asset");
            foreach (bool echo in new[]{false,true})
            {
                string p=echo?"Echo_":"Real_";
                for(int s=0;s<Slots.Length;s++)
                {
                    bool shadow = s==1 || s==6;
                    var m=new Material(shadow?voidShader:lit){name=p+Slots[s]};
                    if(shadow)
                    {
                        m.SetColor("_BaseColor", echo?new Color(.010f,.023f,.038f,1):new Color(.0014f,.002f,.0033f,1));
                        m.SetColor("_RimColor", echo?new Color(.055f,.125f,.19f,1):new Color(.014f,.026f,.042f,1));
                        m.SetFloat("_RimPower",s==6?2f:echo?2.2f:2.7f);m.SetFloat("_Opacity",echo?.55f:1f);
                    }
                    else
                    {
                        Texture2D map=s==0||s==5?cloth:s==7?(echo?coldHeadphones:headphones):s==2||s==3||s==4?weave:Texture2D.whiteTexture;
                        m.SetTexture("_BaseMap",map); m.SetTexture("_MainTex",map);
                        Color tint=s switch {0 or 5=>new Color(.86f,.86f,.86f),2=>new Color(.085f,.081f,.077f),3=>new Color(.071f,.070f,.060f),4=>new Color(.24f,.21f,.16f),7=>new Color(.89f,.89f,.89f),_=>new Color(.18f,.16f,.13f)};
                        if(echo) { tint.r*=.48f;tint.g*=.76f;tint.b*=1f;tint.a=.55f; }else tint.a=1;
                        m.SetColor("_BaseColor",tint);m.SetColor("_Color",tint);
                        if(echo&&(s==0||s==5)){m.SetColor("_EmissionColor",new Color(.020f,.045f,.075f,1f));m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;}
                        m.SetFloat("_Smoothness",s==7?.32f:s==8?.35f:.18f);m.SetFloat("_Metallic",s==8?.25f:0f);
                        m.SetFloat("_Cull",(int)CullMode.Off);m.SetFloat("_AlphaClip",0f);m.DisableKeyword("_ALPHATEST_ON");
                        if(s==0||s==5){m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.7f);m.EnableKeyword("_NORMALMAP");}
                    }
                    m.SetFloat("_SrcBlend",echo?(int)BlendMode.SrcAlpha:(int)BlendMode.One);m.SetFloat("_DstBlend",echo?(int)BlendMode.OneMinusSrcAlpha:(int)BlendMode.Zero);m.SetFloat("_ZWrite",echo?0f:1f);
                    if(echo){m.SetOverrideTag("RenderType","Transparent");m.SetFloat("_Surface",1f);m.SetFloat("_Blend",0f);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=(int)RenderQueue.Transparent;}
                    else {m.SetFloat("_Surface",0f);m.renderQueue=(int)RenderQueue.Geometry;}
                    Save(m,Output+p+Slots[s]+".mat");
                }
            }
        }
    }
}