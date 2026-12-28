using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    // Baked once, shared across rooms. No procedural texture allocation in a run.
    internal static class InteriorFinishes
    {
        private const string Root = "Assets/_Game/";
        private const string Output = Root + "Art/Environment/Finishes/";
        private const int Size = 512;
        private enum Finish { Paper, Timber, Plaster, Cloth, Linoleum, Ceramic, Steel, Lacquer }

        [MenuItem("Family Portrait/Окружение/Обновить карты поверхностей")]
        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder(Output.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Art/Environment", "Finishes");
            foreach (Finish finish in System.Enum.GetValues(typeof(Finish)))
                BakeSet(finish);
        }

        // Wrap both coordinates of the noise field so large floors have no lighting seam.
        private static float Noise(float u, float v, int width, int height)
        {
            float x = u * width + 13.41f, y = v * height + 8.53f;
            float a = SmoothStep(0, 1, u), b = SmoothStep(0, 1, v);
            return Lerp(Lerp(PerlinNoise(x, y), PerlinNoise(x-width, y), a),
                        Lerp(PerlinNoise(x, y-height), PerlinNoise(x-width, y-height), a), b);
        }

        private static void BakeSet(Finish finish)
        {
            var random = new System.Random(9701 + (int)finish);
            var height = new float[Size*Size];
            var surface = new Color32[height.Length];
            var normal = new Color32[height.Length];
            var print = finish == Finish.Paper ? new Color32[height.Length] : null;
            for (int i = 0; i < height.Length; i++)
            {
                float u = (i%Size+.5f)/Size, v = (i/Size+.5f)/Size;
                float coarse = Noise(u,v,6,7), grain = (float)random.NextDouble()-.5f;
                float fine = Noise(u,v,83,91);
                float pores = Max(0,.35f-fine)*3;
                float relief = .08f*grain, cavity = pores*.35f, gloss = .25f, metal = 0;
                switch (finish)
                {
                    case Finish.Paper:
                        float fibres = Noise(u,v,145,27);
                        relief += .22f*fibres + .18f*fine;
                        gloss = .14f + .06f*fibres;
                        // Ruled notebook leaves, faded ink, rusty margin and finger stains.
                        float line = SmoothStep(1,0,Abs(Repeat(v*19,1)-.5f)*18);
                        float margin = SmoothStep(1,0,Abs(u-.13f)*210);
                        float edge = Min(Min(u,1-u), Min(v,1-v));
                        Color pulp = Color.Lerp(new Color(.48f,.33f,.21f),new Color(.83f,.77f,.60f),
                            SmoothStep(0,1,edge*14 + coarse*.65f));
                        pulp = Color.Lerp(pulp,new Color(.24f,.32f,.37f),line*.54f);
                        pulp = Color.Lerp(pulp,new Color(.52f,.18f,.12f),margin*.76f);
                        Color tint = pulp*(.83f+.17f*coarse+.09f*grain+.07f*fibres);
                        tint.a = 1;
                        print[i] = tint;
                        break;
                    case Finish.Timber:
                        float rings = Noise(u,v,9,142);
                        cavity += .72f*Max(0,.48f-rings);
                        relief += .62f*rings + .14f*fine;
                        gloss = .24f+.22f*rings;
                        break;
                    case Finish.Plaster:
                        relief += .58f*fine-.32f*pores;
                        gloss = .16f;
                        break;
                    case Finish.Cloth:
                        float x = Sin(u*2*PI*96), y = Sin(v*2*PI*96);
                        relief += .13f*(x+y+x*y);
                        gloss = .12f;
                        break;
                    case Finish.Linoleum:
                    case Finish.Ceramic:
                        bool tile = finish == Finish.Ceramic;
                        float count = tile ? 8 : 4;
                        float seam = .5f-Max(Abs(Repeat(u*count,1)-.5f),Abs(Repeat(v*count,1)-.5f));
                        float grout = SmoothStep(1,0,seam*Size/count*.33f);
                        cavity = .72f*grout+.14f*pores;
                        relief = .05f*grain+.12f*fine-grout*(tile ? 1.5f : .76f);
                        gloss = tile ? .52f : .34f;
                        break;
                    case Finish.Steel:
                        metal = .83f-.42f*pores;
                        relief += .26f*Noise(u,v,14,192);
                        gloss = .46f;
                        break;
                    case Finish.Lacquer:
                        relief += .13f*fine;
                        gloss = .39f;
                        break;
                }
                height[i] = relief;
                surface[i] = new Color(metal,1-cavity,0,gloss*(.65f+.62f*coarse+.1f*grain)*(1-.91f*cavity));
            }
            float H(int x, int y) => height[(y+Size)%Size*Size+(x+Size)%Size];
            for (int i = 0; i < height.Length; i++)
            {
                int x = i%Size, y = i/Size;
                Vector3 n = new Vector3(H(x-1,y)-H(x+1,y),H(x,y-1)-H(x,y+1),1).normalized;
                normal[i] = new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
            }

            var bump = Write(finish+" Relief",normal,true);
            var mask = Write(finish+" Surface",surface,false);
            if (print != null)
            {
                var page = AssetDatabase.LoadAssetAtPath<Material>(Output+"Notebook.mat");
                if (!page)
                {
                    page = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(page,Output+"Notebook.mat");
                }
                page.SetTexture("_BaseMap",Write("Notebook",print,false,true));
                Apply(page,bump,mask);
            }
            void Group(string folder, params string[] names)
            {
                foreach (string name in names)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(Root+folder+"/"+name+".mat");
                    if (!mat) throw new FileNotFoundException(folder+"/"+name);
                    // School I native baked meshes deliberately omit tangents. The authored
                    // SchoolIPBR masks already use the correct channels and UVs.
                    Apply(mat,bump,mask,folder != "Floors/SchoolI/Materials");
                }
            }
            const string apartment = "Art/Environment/Apartment", school = "Floors/SchoolI/Materials";
            const string rooms = "Art/Environment/ChildhoodRooms", early = "Art/Environment/Childhood/Materials";
            const string upstairs = "Floors/ChildhoodII/RoomSurfaces", props = "Art/Materials";
            const string film = "Art/Materials/Intro/ModernSet";
            switch (finish)
            {
                case Finish.Paper:
                    Group(apartment,"Briar rose","Thistle","Iris","Stripped silk","Honeycomb","Silver stars","Reservoir");
                    Group(rooms,"Carousel","Peacock","Pomegranate");
                    Group(early,"Wallpaper");
                    Group(upstairs,"School paper and chalk");
                    Group(props,"Worn Wallpaper","Aged Paper");
                    Group(film,"Film Printed Wall","Printed wallpaper","Folded shopping note");
                    Group(school,"paper");
                    break;
                case Finish.Timber:
                    Group(apartment,"Flaking veneer","Polished walnut");
                    Group(rooms,"Faded joinery");
                    Group(early,"Household","Floorboards");
                    Group(upstairs,"Washed ash veneer");
                    Group(props,"Varnished Walnut");
                    Group(film,"Hand-oiled walnut","Film Finish Walnut","Darkened joinery");
                    Group(school,"wood","stageWood","gym","varnish");
                    break;
                case Finish.Plaster:
                    Group(apartment,"Scored cement");
                    Group(props,"Aged Plaster","Cold Concrete","Damp Green Paint");
                    Group(film,"Cream plaster","Ecru corridor paint");
                    Group(school,"brick","ceiling","chalkboard","wash","blue","mint");
                    break;
                case Finish.Cloth:
                    Group(rooms,"Threadbare");
                    Group("Art/Environment/AfterDinner","Medallion");
                    Group(upstairs,"Threadbare green fabric");
                    Group(props,"Old Table Cloth");
                    Group(film,"Burgundy wool","Butter muslin shade","Smoke blue curtain","Woven table linen");
                    Group(school,"fabric","felt","stageRunner");
                    break;
                case Finish.Linoleum:
                    Group(apartment,"Dulled linoleum","Octagonal inlay");
                    break;
                case Finish.Ceramic:
                    Group(apartment,"Sea glass");
                    break;
                case Finish.Steel:
                    Group(props,"Oxidized Steel");
                    Group(school,"chrome","metal");
                    break;
                case Finish.Lacquer:
                    Group(apartment,"Old brass");
                    Group(props,"Chipped Ivory Enamel","Dark Bakelite","Scuffed Linoleum");
                    Group(upstairs,"Chipped enamel");
                    Group(film,"Resilient linoleum with worn seams","Hand-painted olive panels");
                    Group(school,"ceramic","enamel","rustRed","floorTile","labTile","lino","mealTile","serviceTile");
                    break;
            }
        }

        private static void Apply(Material mat, Texture2D normal, Texture2D mask, bool normalSupported = true)
        {
            bool Own(string slot) => !mat.GetTexture(slot) ||
                AssetDatabase.GetAssetPath(mat.GetTexture(slot)).StartsWith(Output,System.StringComparison.Ordinal);
            if (!normalSupported)
            {
                mat.SetTexture("_BumpMap",null);
                // The school's surface shader uses this scalar for height in millimetres.
                if (mat.shader.name != "FamilyPortrait/School Surface") mat.SetFloat("_BumpScale",1f);
                mat.DisableKeyword("_NORMALMAP");
            }
            else if (Own("_BumpMap"))
            {
                mat.SetTexture("_BumpMap",normal);
                mat.SetFloat("_BumpScale",.8f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (Own("_MetallicGlossMap") && !mat.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"))
            {
                mat.SetTexture("_MetallicGlossMap",mask);
                mat.SetFloat("_Smoothness",1);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (Own("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap",mask);
                mat.SetFloat("_OcclusionStrength",.68f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }

        private static Texture2D Write(string label, Color32[] pixels, bool normal, bool color = false)
        {
            string path = Output+label+".png";
            var map = new Texture2D(Size,Size,TextureFormat.RGBA32,false,true);
            map.SetPixels32(pixels);
            File.WriteAllBytes(path,map.EncodeToPNG());
            Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = color;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
