using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodSetBuilder
    {
        private static Color Dye(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#"+hex,out Color value)) throw new System.ArgumentException(hex);
            return value;
        }

        private static Material Surface(string name,Texture2D map,float smoothness)
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+name+".mat");
            if (!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,Root+name+".mat");
            }
            mat.SetTexture("_BaseMap",map);
            mat.SetFloat("_Smoothness",smoothness);
            mat.SetColor("_BaseColor",Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private const int Res=512;
        private static Material Timber()
        {
            string[] hex={"201919","543323","AE6535","DDAD63","8C3332","306469","788159","F1D8A7",
                "CBB083","85432A","45556A","231D18","FFDB95","91BDCA","8BA7AC","70392B"};
            var palette=System.Array.ConvertAll(hex,Dye);
            var pixels=new Color32[Res*Res];
            var emission=new Color32[pixels.Length];
            var rng=new System.Random(893);
            for(int i=0;i<pixels.Length;i++)
            {
                int x=i%Res,y=i/Res,cell=x/128+y/128*4;
                float u=(x%128)/128f,v=(y%128)/128f;
                float grain=(float)rng.NextDouble();
                float mottling=PerlinNoise(u*8,v*6);
                float streak=PerlinNoise(u*2.7f,v*48+3*mottling);
                float wear=.72f+.29f*streak+.16f*mottling+.11f*grain;
                float rim=Min(Min(u,1-u),Min(v,1-v));
                if(cell==Glass)wear=(.41f+.56f*v+.16f*grain)*(.82f+.23f*mottling);
                if(cell==Snow)wear=.45f+.55f*grain;
                if(cell==Parchment)wear*=.79f+.21f*Abs(Sin(v*196));
                if(cell==Gold)wear*=1.24f;
                Color dye=palette[cell]*wear;
                if(rim<.059f && grain>.36f) dye=Color.Lerp(dye,palette[Cream],.15f);
                dye.a=1;
                pixels[i]=dye;
                emission[i]=cell switch
                {
                    Amber=>new Color(1,.66f,.28f),
                    Glass=>dye*.86f,
                    Snow=>dye*.69f,
                    _=>dye*.051f
                };
            }
            const string label="Faded joinery";
            var mat=Surface(label,ParquetFinish.Map(label,pixels,false,Root),.28f);
            mat.SetTexture("_EmissionMap",ParquetFinish.Map("Glass and filaments",emission,false,Root));
            mat.SetColor("_EmissionColor",new Color(6.8f,6.6f,7.3f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            return mat;
        }

        // Yarn, worn field, double borders and individual selvage threads.
        private static GameObject Carpet(string name,int style)
        {
            var field=Dye(new[]{"6B3831","394E50","545258","593F35"}[style]);
            var shadow=Dye(new[]{"331B20","1E2A2B","28252E","312926"}[style]);
            var thread=Dye(new[]{"C9A071","B9A883","CDAA73","BB9462"}[style]);
            var red=Dye("9D4735");
            var pixels=new Color32[Res*Res];
            var rng=new System.Random(379);
            for(int i=0;i<pixels.Length;i++)
            {
                int col=i%Res,row=i/Res;
                float noise=(float)rng.NextDouble();
                float u=(col+.5f)/Res, v=(row+.5f)/Res;
                float x=Abs(2*u-1+.008f*Sin(v*14)+.006f*noise),y=Abs(2*v-1+.006f*Sin(u*24));
                float a=x*1.35f;
                float edge=Min((1-x)*1.35f,1-y);
                float r=Sqrt(a*a+y*y),phase=Atan2(y,a);
                float weave=.76f+.17f*(i%2)+.088f*(row%2)+.18f*noise;
                float wear=PerlinNoise(u*7,v*8)*.67f+.25f*PerlinNoise(u*73,v*86)+noise*.19f;
                float repeat=Abs(Repeat(a*5,1)-.5f)+Abs(Repeat(y*5,1)-.5f);
                Color c=Color.Lerp(field,shadow,repeat*.45f);
                if(style<2)
                {
                    // Offset rows of small knotted leaves, worn down the walking line.
                    float rowIndex=Floor(y*4+.5f);
                    float dx=Abs(Repeat(a*3.1f+.5f*rowIndex+.5f,1)-.5f);
                    float dy=Abs(y*4-rowIndex);
                    float leaf=Abs(dx+.68f*dy-.202f-.058f*Cos(dy*19));
                    if(leaf<.036f || dx+.75f*dy<.11f)c=Color.Lerp(thread,field,.28f);
                    if(dx+dy<.045f)c=shadow;
                    float diamond=a*.69f+y+.039f*Cos(32*a);
                    if(Abs(diamond-.46f)<.052f || diamond>1.3f)c=shadow;
                    if(Abs(diamond-.42f)<.012f || Abs(diamond-.513f)<.009f || Abs(diamond-1.26f)<.016f)c=thread;
                    if(r<.14f+.034f*Cos(phase*10))c=Color.Lerp(thread,shadow,.53f);
                }
                else if(style==2)
                {
                    float ring=Abs(r-.598f);
                    if(r<.52f)c=Color.Lerp(field,red,.48f+.24f*Cos(phase*16));
                    if(ring<.076f)c=shadow;
                    if(Abs(ring-.064f)<.013f || r<.236f+.086f*Cos(phase*8))c=thread;
                    float bead=Repeat(phase*10.186f+.5f,1)-.5f;
                    if(ring*ring+bead*bead*.004f<.0005f)c=thread;
                    if(Abs(a-.872f)+Abs(y-.47f)<.14f)c=red;
                }
                else
                {
                    float knot=Abs(Repeat(x*9+.5f,1)-.5f)+Abs(Repeat(y*2+.5f,1)-.5f);
                    if(Abs(knot-.38f)<.052f || knot<.12f)c=Color.Lerp(field,thread,.49f);
                    edge=Min((1-x)*4.5f,1-y);
                }
                if(edge<.206f)
                {
                    c=shadow;
                    float hem=Abs(Repeat((style==3?x*22+y*5:(a+y+edge)*6.5f)+.34f,1)-.5f);
                    if(Abs(edge-.111f)+hem*.145f<.044f)c=thread;
                    if(Abs(edge-.044f)<.013f||Abs(edge-.172f)<.014f)c=thread;
                    if(edge<.026f||Abs(edge-.198f)<.008f)c=field;
                }
                // Patchy dye loss follows the pile. Keep the centre quieter under moving actors.
                float rubbing=PerlinNoise(u*4.6f+9,v*5.7f)*.48f+.52f*wear;
                c=Color.Lerp(c,field,.27f+.61f*SmoothStep(0,1,(rubbing-.32f)*2.48f));
                c=Color.Lerp(c,shadow,.09f+.15f*Clamp01(1-r*1.6f));
                float nap=PerlinNoise(3*u+wear*.22f,78*v);
                float soil=PerlinNoise(11*u+1,8*v+19);
                c*=weave*(.42f+.48f*wear+.37f*nap+.22f*soil);
                c.a=1;
                pixels[i]=c;
            }
            var fabric=Surface(name,ParquetFinish.Map(name,pixels,false,Root),.06f);
            var g=new Geometry();
            g.Quad(new(-.5f,0,-.5f),new(.5f,0,-.5f),new(.5f,0,.5f),new(-.5f,0,.5f),-1);
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<124;j++)
            {
                float y=j/124f-.5f;
                float x=s*(.501f+.009f*(float)rng.NextDouble());
                float z=y+.005f*Sin(j*.68f);
                g.Quad(new(.5f*s,0,y),new(x,0,z),new(x,0,z+.0034f),new(.5f*s,0,y+.0052f),-1,true);
            }
            return Save(name,g,fabric);
        }
    }
}
