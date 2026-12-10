using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    internal static class IntroScreenFinish
    {
        private const string Art = "Assets/_Game/Art/Textures/Intro/ModernSet/Dusk outside.png";
        private const string MaterialPath = "Assets/_Game/Art/Materials/Intro/ModernSet/Blue night glass.mat";

        internal static void Apply(Scene scene, TimelineAsset timeline, PlayableDirector director)
        {
            var backing = (IntroDialogueView)director.GetGenericBinding(timeline.GetOutputTracks().OfType<IntroDialogueTrack>().Single());
            var serialized = new SerializedObject(backing);
            var panel = (CanvasGroup)serialized.FindProperty("panel").objectReferenceValue;
            var caption = (Text)serialized.FindProperty("caption").objectReferenceValue;
            var region = (RectTransform)panel.transform;
            // Keep the existing readable layout and accessibility scaling; change only the art.
            var background = panel.GetComponent<Image>();
            background.sprite = null;
            background.type = Image.Type.Simple;
            background.color = new Color(.035f,.043f,.052f,.87f);
            background.raycastTarget = false;
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontStyle = FontStyle.Normal;
            caption.color = new Color(.96f,.94f,.90f);
            region.sizeDelta = new Vector2(970f,78f);
            region.anchoredPosition = new Vector2(0f,74f);
            EditorUtility.SetDirty(region);
            EditorUtility.SetDirty(caption);
            EditorUtility.SetDirty(background);

            Texture2D window = AssetDatabase.LoadAssetAtPath<Texture2D>(Art);
            if (window == null)
            {
                const int width = 512, height = 336;
                var surface = new Texture2D(width,height,TextureFormat.RGB24,false);
                var pixels = new Color32[width*height];
                Color above = new(.17f,.29f,.42f);
                Color baseSky = new(.53f,.59f,.61f);
                for (int y=0;y<height;y++)
                for (int x=0;x<width;x++)
                {
                    float u=x/(float)(width-1), v=y/(float)(height-1);
                    float mist = Mathf.PerlinNoise(u*4.8f+.17f,v*3.1f+.4f);
                    Color c = Color.Lerp(baseSky,above,Mathf.Pow(v,.67f));
                    c *= .90f+.14f*mist;
                    Buildings(7f,.12f,.26f,.58f,new(.22f,.31f,.40f),false);
                    Buildings(4.5f,.07f,.20f,.30f,new(.11f,.17f,.24f),true);
                    // Soft grime around the edges of the pane, not a global film effect.
                    float edge=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(14f*Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v))));
                    pixels[y*width+x] = c * Mathf.Lerp(.67f,1f,edge);

                    void Buildings(float columns,float min,float extra,float stride,Color face,bool lit)
                    {
                        float grid=u*columns+stride;
                        int block=Mathf.FloorToInt(grid);
                        float px=grid-block;
                        uint seed=(uint)((block+1)*137+columns*31);
                        float roof=min+extra*Noise(seed);
                        if(v>=roof || px<.055f || px>.94f) return;
                        c=Color.Lerp(face,c,v/roof*.30f);
                        if (!lit || v>roof-.022f) return;
                        float dx=px*5f, dy=v*25f;
                        float fx=dx-Mathf.Floor(dx),fy=dy-Mathf.Floor(dy);
                        float pane=Mathf.SmoothStep(0f,1f,Mathf.Min((.26f-Mathf.Abs(fx-.5f))*22f,(.28f-Mathf.Abs(fy-.5f))*24f));
                        float litness=Noise(seed+(uint)Mathf.FloorToInt(dx)*65u+(uint)Mathf.FloorToInt(dy)*29u);
                        if(litness>.57f) c=Color.Lerp(c,new Color(.90f,.65f,.38f),pane*litness*.83f);
                    }
                }
                surface.SetPixels32(pixels);surface.Apply();
                File.WriteAllBytes(Art,surface.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(surface);
                AssetDatabase.ImportAsset(Art,ImportAssetOptions.ForceSynchronousImport);
                if (AssetImporter.GetAtPath(Art) is TextureImporter importer)
                {
                    importer.wrapMode=TextureWrapMode.Clamp;
                    importer.filterMode=FilterMode.Bilinear;
                    importer.mipmapEnabled=true;
                    importer.SaveAndReimport();
                }
                window=AssetDatabase.LoadAssetAtPath<Texture2D>(Art);
            }
            var glass=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (window != null && glass != null)
            {
                glass.SetTexture("_BaseMap",window);
                glass.SetColor("_BaseColor",Color.white);
                glass.SetTexture("_EmissionMap",window);
                glass.SetColor("_EmissionColor",new Color(.81f,.81f,.81f));
                glass.SetFloat("_Metallic",0f);
                glass.SetFloat("_Smoothness",.27f);
                glass.SetFloat("_SpecularHighlights",0f);
                glass.EnableKeyword("_EMISSION");
                glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                EditorUtility.SetDirty(glass);
            }
        }

        private static float Noise(uint x)
        {
            unchecked { x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16; }
            return (x & 65535) / 65535f;
        }
    }
}
