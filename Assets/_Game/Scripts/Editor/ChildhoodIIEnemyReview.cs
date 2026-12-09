using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Enemies;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodIIEnemyReview
    {
        public static void BuildAndCapture()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run the review in Unity batch mode.");
            var args=System.Environment.GetCommandLineArgs();
            int outputFlag=Array.IndexOf(args,"-fp-enemy-art-output");
            if(outputFlag<0 || outputFlag+1>=args.Length)throw new ArgumentException("Supply -fp-enemy-art-output.");
            string output=Path.GetFullPath(args[outputFlag+1]);
            if(output.StartsWith(Application.dataPath+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Store preview images outside Assets.");
            Directory.CreateDirectory(output);
            bool motionStrip=Array.IndexOf(args,"-fp-motion-strip")>=0;
            if (Array.IndexOf(args,"-fp-capture-only")<0)
            {
                ChildhoodIIPuppetTrioAuthor.Build();
                ChildhoodIIGrudgeDollArt.Build();
                ChildhoodIIEnemyActorsAuthor.Build();
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.39f,.44f,.53f);
            var camera=new GameObject("Enemy study camera").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.095f,.128f,.169f);
            camera.orthographic=true;
            var main=new GameObject("Soft key").AddComponent<Light>();
            main.type=LightType.Directional;main.intensity=1.55f;main.color=new Color(.86f,.91f,1f);
            main.transform.rotation=Quaternion.Euler(55f,-36f,10f);
            var rim=new GameObject("Warm rim").AddComponent<Light>();
            rim.type=LightType.Directional;rim.intensity=.55f;rim.color=new Color(1f,.72f,.55f);
            rim.transform.rotation=Quaternion.Euler(16f,136f,0f);
            var tex=new RenderTexture(620,620,24);var pixels=new Texture2D(620,620,TextureFormat.RGB24,false);
            var before=RenderTexture.active;
            try
            {
                if(!tex.Create())throw new InvalidOperationException("Preview needs an enabled graphics device.");
                camera.targetTexture=tex;
                var roster=Resources.Load<ChildhoodIIEnemyRoster>(ChildhoodIIEnemyRoster.ResourcePath);
                foreach(var template in roster.Prefabs)
                {
                    var first=Object.Instantiate(template.gameObject);
                    GameObject other=null;
                    try
                    {
                        if(template.EnemyType==Stage02Enemy.Archetype.Twins)
                        {
                            other=Object.Instantiate(template.gameObject);
                            first.transform.position=Vector3.left*.49f;
                            other.transform.position=Vector3.right*.49f;
                            first.GetComponent<Stage02Enemy>().LinkTwin(other.GetComponent<Stage02Enemy>(),false);
                            other.GetComponent<Stage02Enemy>().LinkTwin(first.GetComponent<Stage02Enemy>(),true);
                        }
                        var all=(other==null?new[]{first}:new[]{first,other}).SelectMany(g=>g.GetComponentsInChildren<Renderer>(false)).ToArray();
                        var bounds=all[0].bounds;
                        foreach(var rend in all)bounds.Encapsulate(rend.bounds);
                        Vector3 focus=bounds.center;
                        camera.transform.position=focus+new Vector3(2.2f,3.8f,6.4f);
                        camera.transform.LookAt(focus);
                        camera.orthographicSize=Mathf.Max(.72f,bounds.size.y*.61f,bounds.size.x*.61f);
                        Save("");
                        // Same elevation as the combat camera, at a constant world scale for the whole roster.
                        Vector3 target = (other == null ? first.transform.position :
                            (first.transform.position + other.transform.position)*.5f) + Vector3.up*.71f;
                        camera.transform.position = target+new Vector3(.42f,5.75f,3.32f);
                        camera.transform.LookAt(target);
                        camera.orthographicSize=2.40f;
                        Save("-Gameplay");
                        SampleTell(first);
                        if (other != null) SampleTell(other);
                        Save("-Tell");
                        if (motionStrip)
                        {
                            var poses=new[] {"Chase","Telegraph","Attack","Recovery"};
                            for(int phase=0;phase<poses.Length;phase++)
                                for(int frame=0;frame<8;frame++)
                                {
                                    float time=frame/7f;
                                    Sample(first,poses[phase],time);
                                    if(other!=null)Sample(other,poses[phase],time);
                                    Save("-Motion-"+(phase*8+frame).ToString("00"));
                                }
                        }

                        void Save(string suffix)
                        {
                            Refresh(first);
                            if(other!=null)Refresh(other);
                            camera.Render();
                            camera.Render();
                            RenderTexture.active=tex;
                            pixels.ReadPixels(new Rect(0,0,620,620),0,0);pixels.Apply();
                            File.WriteAllBytes(Path.Combine(output,template.EnemyType+suffix+".png"),pixels.EncodeToPNG());
                        }

                        static void Refresh(GameObject unit) => unit.GetComponentInChildren<PuppetStrings>()?.Refresh();

                        static void SampleTell(GameObject unit) => Sample(unit,"Telegraph",.88f);

                        static void Sample(GameObject unit,string state,float time)
                        {
                            var animation = unit.GetComponentInChildren<Animation>();
                            var clip=animation.GetClip(state);
                            clip.SampleAnimation(animation.gameObject,clip.length*time);
                        }
                    }
                    finally{Object.DestroyImmediate(first);if(other!=null) Object.DestroyImmediate(other);}
                }
                Debug.Log("CHILDHOOD II actor review captured the six authored enemy identities.");
            }
            finally
            {
                camera.targetTexture=null;RenderTexture.active=before;tex.Release();Object.DestroyImmediate(tex);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}