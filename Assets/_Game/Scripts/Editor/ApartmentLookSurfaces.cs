using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    internal static partial class ApartmentLookBuilder
    {
        private const int Size = 512;
        private static Color Dye(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                throw new System.ArgumentException(hex);
            return color;
        }

        // Half-drop block prints, with misregistered ink, seams and old paste showing through.
        private static Color Print(float u, float v, float grain, int pattern)
        {
            float y = v * 4;
            float x = u * 4 + .5f * Floor(y);
            float a = Abs(Repeat(x,1)-.5f), b = Repeat(y,1)-.5f;
            float drop = Abs(b);
            float vine = Abs(a-.17f+.088f*Cos(b*12.566f));
            float leaf = Pow((a-.13f+.09f*Sin(16*b))*9,2) + Pow((drop-.19f)*8,2);
            float bud = Length(a*1.35f, (drop-.36f)*.85f);
            float line = Abs(a+drop-.46f);
            float star = Pow(a,.6f)+Pow(drop,.6f);
            float motif = pattern switch
            {
                0 => Min(Min(vine-.012f,(leaf-1)*.07f), Min(bud-.074f, Abs(a-.484f)-.008f)),
                1 => Min(Min(line-.017f, star-.35f), Abs(a-.46f)-.008f),
                2 => Min(Abs(Length(a, b)-.22f)-.02f, Min(star-.26f,Abs(a+drop-.5f)-.01f)),
                _ => Min(Abs(a-.40f)-.012f, Min(Abs(a-.45f)-.015f, Min(Abs(a-.35f)-.009f, bud-.042f)))
            };
            float stamp = 1-SmoothStep(0,1,(motif+.009f)*54);
            float stain = PerlinNoise(8*u,6*v) * .19f + PerlinNoise(u*39,v*9)*.089f;
            float crease = SmoothStep(0,1, (Abs(Repeat(2*u,.5f)-.25f)-.241f)*120);
            float peel = PerlinNoise(14*u,9*v) + PerlinNoise(57*u,72*v)*.28f + grain*.14f;
            float baseTone = .95f - stain - .11f*crease + grain*.09f;
            var ink = Color.Lerp(Color.white, new Color(.49f,.45f,.40f), stamp*(.78f-.28f*grain));
            if (peel>1.026f) ink = peel>1.055f ? new Color(.48f,.44f,.42f) : new Color(1.12f,1.08f,1f);
            return ink * baseTone;
        }

        private static float Length(float x, float y) => Sqrt(x*x+y*y);

        private static Texture2D Texture(string name, System.Func<float,float,float,Color> paint, bool cookie=false,
            string folder=Root)
        {
            var random = new System.Random(1536);
            var pixels = new Color32[Size*Size];
            for (int i=0; i<pixels.Length; ++i)
            {
                float u = (i%Size+.5f)/Size, v = (i/Size+.5f)/Size;
                pixels[i] = paint(u,v,(float)random.NextDouble());
            }
            var image = ParquetFinish.Map(name,pixels,false,folder);
            if (cookie)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image));
                importer.sRGBTexture=false;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return image;
        }

        [MenuItem("Family Portrait/Школа/Собрать оконные маски класса и спортзала")]
        public static void BuildSchoolWindows()
        {
            const string parent = "Assets/_Game/Floors/SchoolI/Resources/SchoolI";
            if (!AssetDatabase.IsValidFolder(parent + "/LightCookies"))
                AssetDatabase.CreateFolder(parent, "LightCookies");
            Window("Lab shutters", 3, true);
            Window("Gym panes", 0, true);
            AssetDatabase.SaveAssets();
        }

        private static Texture2D Window(string name, int mask, bool school=false)
        {
            return Texture(name,(u,v,n) =>
            {
                float a = Abs(u-.5f), b = Abs(v-.5f);
                float edge = Min((mask == 3 ? .20f : .287f)-a,.26f-b);
                float bars = mask switch
                {
                    0 => Min(a-.011f,Abs(b-.114f)-.009f),
                    1 => Min(Abs(Repeat(u*9,1)-.5f)*.11f-.009f,b-.014f),
                    2 => Min(.048f-a, .32f-b),
                    _ => Abs(Repeat(v*9,1)-.5f)*.11f-.014f
                };
                if (mask==2) edge=.36f-b;
                // Feather the window reveal independently so the narrow bars stay legible.
                float light = school
                    ? SmoothStep(0,1,(edge+.032f)/.064f) * SmoothStep(0,1,(bars+.014f)/.028f)
                    : SmoothStep(0,1,(Min(edge,bars)+.012f)/.024f);
                float p = PerlinNoise(u*6,v*8);
                return Color.white * light * (.59f+.31f*p+.1f*n);
            },true,school ? "Assets/_Game/Floors/SchoolI/Resources/SchoolI/LightCookies/" : Root);
        }

        private static Color Flooring(float u,float v,float n,int style)
        {
            float wear = PerlinNoise(u*8,v*8);
            float m = .72f + wear*.23f + n*.085f + PerlinNoise(u*46,v*46)*.09f;
            float repeat = style==2 ? 8 : 4;
            float x = u*repeat, y = v*repeat;
            float a = Abs(Repeat(x,1)-.5f), b = Abs(Repeat(y,1)-.5f);
            float corner = a+b;
            bool offset = (FloorToInt(x)+FloorToInt(y))%2==0;
            Color tile = style switch
            {
                0 => offset ? new Color(.42f,.355f,.292f) : new Color(.305f,.31f,.278f),
                1 => offset ? new Color(.35f,.31f,.26f) : new Color(.325f,.295f,.25f),
                2 => new Color(.31f,.38f,.37f)*(.93f+.11f*PerlinNoise(Floor(x)*7.3f, Floor(y)*4.1f)),
                _ => new Color(.35f,.336f,.31f)
            };
            if (style==1 && corner>.74f)
                tile=corner>.802f ? new Color(.165f,.20f,.22f) : new Color(.51f,.43f,.28f);
            float seam = .5f-Max(a,b);
            if (style==3)
            {
                seam=Min(Min(u,1-u), Min(v,1-v))*3;
                m+=.21f*(PerlinNoise(u*130,v*130)-.5f);
            }
            if (style==0 && corner>.83f) tile*=.71f;
            m*=SmoothStep(.32f,1,seam*(style==2?22:47));
            Color c=tile*m;
            c.a=(style==3?.22f:.46f)+wear*.28f;
            return c;
        }

        private static Material Surface(string name, Texture2D map, Color tint, float gloss, Material basis=null)
        {
            string path=Root+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            if (basis)
            {
                mat.CopyPropertiesFromMaterial(basis);
                mat.SetTexture("_DetailAlbedoMap",map);
                mat.SetTextureScale("_DetailAlbedoMap",new Vector2(17,17));
                mat.EnableKeyword("_DETAIL_MULX2");
            }
            else mat.SetTexture("_BaseMap",map);
            mat.SetColor("_BaseColor",tint);
            mat.SetFloat("_Smoothness",gloss);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
