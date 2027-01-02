using System;
using System.Linq;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Material overrides and room cues remain serialized on each ordinary prefab.
    internal static class ChildhoodIISurfaceAndCues
    {
        const string Root="Assets/_Game/Floors/ChildhoodII/";
        static readonly string[] Rooms={
            "ch2-missing-water","ch2-double-bedroom","ch2-overgrown-frames","ch2-stretched-hall",
            "ch2-turning-table","ch2-drawing-wall","ch2-crooked-clockwall","ch2-unwound-toyroom",
            "ch2-supply-counter","ch2-unclaimed-gifts","ch2-landing","ch2-television-tide",
            "ch2-static-archive","ch2-nursery-stage","ch2-negative-darkroom","ch2-mirror-seam",
            "ch2-faded-projection","ch2-disconnected-room","ch2-folded-luggage"
        };
        public static void Build()
        {
            FinishBathModel();
            foreach(var id in Rooms) Finish(id);
            ChildhoodIIProjectionRemnantsAuthor.ApplyAll();
            ChildhoodIIMirrorSlideOilclothAuthor.ApplyAll();
            ChildhoodIIWornDetailsAuthor.ApplyAll();
            AssetDatabase.SaveAssets();
        }
        static void FinishBathModel()
        {
            const string modelPath = Root+"InteriorKit/EnamelBath.obj";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (asset == null) throw new InvalidOperationException("Missing the authored bath mesh");
            const string prefabPath = Root+"InteriorKitRooms/Hollow enamel bath.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var old=prefab.transform.Find("Authored mesh arrangement");
                if(old!=null)Object.DestroyImmediate(old.gameObject);
                var existing=prefab.transform.Find("Hollow enamel sculpt");
                if(existing!=null)Object.DestroyImmediate(existing.gameObject);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,prefab.transform);
                model.name="Hollow enamel sculpt";model.transform.localScale=new(1.23f,1f,1.05f);
                string[] defaultSlots = { "iron", "enamel", "lip", "well", "brass", "drain", "chip" };
                foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var existingSlots=renderer.sharedMaterials;
                    for(int i=0;i<existingSlots.Length && i<defaultSlots.Length;i++)
                    {
                        string recognized=existingSlots[i]?.name.ToLowerInvariant();
                        string slot=defaultSlots.FirstOrDefault(x=>recognized?.Contains(x)==true) ?? defaultSlots[i];
                        string material=slot switch {
                            "enamel" or "lip" => "Faded enamel", "well" => "Cracked porcelain",
                            "chip" or "brass" => "Rust under paint", "drain" => "Window silver", _ => "Cold cast iron"};
                        existingSlots[i]=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/"+material+".mat");
                    }
                    renderer.sharedMaterials=existingSlots;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }

        static void Finish(string id)
        {
            string path=Root+"Rooms/"+id+".prefab";
            var room=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old=room.transform.Find("Atmosphere authoring");
                if(old!=null)Object.DestroyImmediate(old.gameObject);
                var group=new GameObject("Atmosphere authoring").transform;
                group.SetParent(room.transform,false);
                void Add(string name,Vector3 position,float yaw,float scale)
                {
                  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"InteriorKitRooms/"+name+".prefab");
                  var prop=(GameObject)PrefabUtility.InstantiatePrefab(source,group);
                  prop.transform.localPosition=position;prop.transform.localRotation=Quaternion.Euler(0,yaw,0);
                  prop.transform.localScale=Vector3.one*scale;
                  ChildhoodIIRoomSetAuthor.ConfigureFurnitureFootprint(prop,name);
                }
                if(id=="ch2-missing-water")
                {
                    var collision=room.GetComponentsInChildren<BoxCollider>(true)
                        .First(x=>x.name=="Hollow enamel bath");
                    collision.center=new(0f,.35f,0f);
                    collision.size=new(1.96f,.66f,.80f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(collision);
                }
                if(id=="ch2-landing")
                {
                    Add("Accordion radiator",new(-5.45f,0,4.82f),0,1.22f);
                    Add("Hall sequence meter",new(2.7f,0.95f,5.1f),0,1.3f);
                    Add("Splintered triple frame",new(-5.45f,1.55f,5.1f),0,1.3f);
                    Add("Door frame that stretches",new(4.32f,0f,4.72f),-3,.93f);
                    Add("Heavy rug with turned edge",new(-2.87f,.027f,-1.92f),23,1.41f);
                }
                if(id=="ch2-unclaimed-gifts")
                {
                    Add("Small toy chest lid",new(3.08f,0,4.6f),0,1.39f);
                    Add("Swollen photograph frame",new(4.8f,0.65f,5.22f),0,1.05f);
                    Add("Railway ramp segments",new(-4.75f,0,-3.5f),15f,1.27f);
                    Add("Pinboard of erasures",new(-4.05f,1.6f,5.1f),0,1.08f);
                }
                if(id=="ch2-television-tide")
                {
                    Add("Long tuning receiver",new(-2.95f,0,4.85f),0,1.49f);
                    Add("Rounded CRT with mute dial",new(4.4f,1.34f,4.47f),-11f,1.48f);
                    Add("Collapsed sideboard",new(4.4f,0,4.47f),-11,1.21f);
                }
                if(id=="ch2-faded-projection")
                {
                    Add("Splintered triple frame",new(-4.15f,1.45f,5.08f),0,1.3f);
                    Add("Scuffed marble shelf",new(6.62f,0,4.52f),0,1.25f);
                    var board=room.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Blank projection patch");
                    board.localPosition=new(3.90f,1.25f,5.04f);
                }
                if(id=="ch2-disconnected-room")
                {
                    Add("Accordion radiator",new(-4.29f,0f,4.55f),12,1.22f);
                    Add("Pinboard of erasures",new(4.45f,0.95f,5.1f),0,1.12f);
                    Add("Splintered triple frame",new(-2.01f,.70f,4.65f),-6,1.15f);
                }
                if(id=="ch2-folded-luggage")
                {
                    Add("Wonky armoire",new(-4.84f,0f,3.98f),-16,.93f);
                    Add("Glass medicine shelf",new(4.61f,0f,4.21f),8,.9f);
                    Add("Splintered triple frame",new(3.5f,0.9f,5.05f),0,.83f);
                }
                if(id=="ch2-overgrown-frames")
                {
                    var prints=room.GetComponentsInChildren<MeshRenderer>(true)
                        .Where(r=>r.name=="Print missing its centre").ToArray();
                    for(int i=0;i<prints.Length;i++)
                    {
                        var name=i%2==0?"Family Photograph A":"Family Photograph B";
                        prints[i].sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(
                            "Assets/_Game/Art/Materials/"+name+".mat");
                        PrefabUtility.RecordPrefabInstancePropertyModifications(prints[i]);
                    }
                }
                string BaseName(Material mat) => mat==null?"":mat.name;
                Material Get(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Root+"RoomSurfaces/"+name+".mat");
                var basis=room.transform.Find("Cold apartment shell");
                if(basis!=null)
                {
                    // Each memory room uses a specific warm/cool material pair rather than
                    // washing all interiors in the same blue-grey. Existing PBR maps are shared.
                    string wall=id switch {
                        "ch2-missing-water" => "Ivory bath enamel tile",
                        "ch2-double-bedroom" => "Faded blue nursery paper",
                        "ch2-television-tide" => "Petrol radio paper",
                        "ch2-overgrown-frames" => "Tobacco gallery plaster",
                        "ch2-unwound-toyroom" => "Dusty rose toy paper",
                        "ch2-turning-table" or "ch2-drawing-wall" => "Olive living paper",
                        "ch2-stretched-hall" or "ch2-crooked-clockwall" or "ch2-negative-darkroom" => "Wet hallway plaster",
                        _ => null
                    };
                    string floor=id switch {
                        "ch2-missing-water" => "Deep petrol mosaic",
                        "ch2-double-bedroom" or "ch2-unwound-toyroom" => "Amber memory parquet",
                        "ch2-television-tide" => "Nicotine radio linoleum",
                        "ch2-overgrown-frames" => "Walnut gallery parquet",
                        "ch2-turning-table" => "Warm living parquet",
                        "ch2-drawing-wall" => "Drawing desk linoleum",
                        "ch2-landing" => "Cracked linoleum",
                        _ => null
                    };
                    foreach(var r in basis.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats=r.sharedMaterials;
                        bool changed=false;
                        for(var i=0;i<mats.Length;i++)
                        {
                            var oldName=BaseName(mats[i]);
                            string replacement=oldName switch {
                                "Torn silver wallpaper" or "Wet hallway plaster" or "Discoloured bath tile"
                                    or "Ivory bath enamel tile" or "Faded blue nursery paper" or "Petrol radio paper"
                                    or "Tobacco gallery plaster" or "Dusty rose toy paper" or "Olive living paper" => wall,
                                "Watermarked parquet" or "Cracked linoleum" or "Soap stained mosaic"
                                    or "Deep petrol mosaic" or "Amber memory parquet" or "Nicotine radio linoleum"
                                    or "Walnut gallery parquet" or "Warm living parquet" or "Drawing desk linoleum" => floor,
                                _ => null
                            };
                            if(replacement!=null && Get(replacement)!=null)
                            { mats[i]=Get(replacement);changed=true; }
                        }
                        if(changed)
                        {
                            r.sharedMaterials=mats;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                        }
                    }
                }
                foreach(var r in room.GetComponentsInChildren<Renderer>(true))
                {
                    if(basis!=null && r.transform.IsChildOf(basis))continue;
                    var mats=r.sharedMaterials;bool changed=false;
                    for(var i=0;i<mats.Length;i++)
                    {
                        string replacement= BaseName(mats[i]) switch {
                           "Faded enamel" => "Chipped enamel",
                           "Swollen mahogany" => "Washed ash veneer",
                           "Moth-eaten rug" => "Threadbare green fabric",
                           "Dead photograph paper" when r.name is "Folded drawing" or "Ruffled book" => "School paper and chalk",
                           _ => null
                        };
                        if(replacement!=null && Get(replacement)!=null){mats[i]=Get(replacement);changed=true;}
                    }
                    if(changed)
                    {
                        r.sharedMaterials=mats;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    }
                }
                switch(id)
                {
                    case "ch2-missing-water": Local("Tiled room drop","Bent iron segment",new(-4.5f,.56f,4.8f),7f,Vector3.forward*3f);break;
                    case "ch2-crooked-clockwall": Local("Dry clock tooth","Pendulum",new(-4.7f,1.36f,4.28f),3.7f,Vector3.forward*6f);break;
                    case "ch2-television-tide": Local("CRT low crackle","Mute dial",new(4.4f,1.29f,4.19f),10.5f,Vector3.forward*8f);break;
                    case "ch2-static-archive": Local("CRT low crackle","Hanging repair ticket",new(-3.57f,1.3f,4.3f),11.8f,Vector3.forward*2.7f);break;
                    case "ch2-negative-darkroom": Local("Paper against rail","Wet contact sheets (west)",new(4.28f,1.28f,4.97f),12f,Vector3.forward*1.6f);break;
                    case "ch2-nursery-stage": Local("Paper against rail","Puppet's blank face",new(-4.3f,.93f,4.45f),13f,Vector3.forward*3.4f);break;
                }
                ChildhoodIIStaticFootprintAuthor.Configure(room,id);
                PrefabUtility.SaveAsPrefabAsset(room,path);

                void Local(string clip,string detail,Vector3 anchor,float period,Vector3 axis)
                {
                    var g=new GameObject("Local room cue "+clip);
                    g.transform.SetParent(group,false);g.transform.localPosition=anchor;
                    var source=g.AddComponent<AudioSource>();source.playOnAwake=false;
                    source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"LocalSound/"+clip+".wav");
                    if (source.clip == null) throw new InvalidOperationException("Missing local cue: " + clip);
                    source.volume=.20f;source.spatialBlend=.71f;source.dopplerLevel=0;
                    source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=15f;source.maxDistance=43f;
                    var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Game/Audio/Mixers/Apartment.mixer");
                    source.outputAudioMixerGroup=mixer.FindMatchingGroups("SFX").First();
                    var behavior=g.AddComponent<ChildhoodIIRoomMotion>();
                    var so=new SerializedObject(behavior);
                    var target=room.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==detail);
                    if(target==null)throw new InvalidOperationException("No moving detail "+detail+" in "+id);
                    so.FindProperty("movingDetail").objectReferenceValue=target;
                    so.FindProperty("swingEuler").vector3Value=axis;
                    so.FindProperty("cuePeriod").floatValue=period;
                    so.FindProperty("localSource").objectReferenceValue=source;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            finally{PrefabUtility.UnloadPrefabContents(room);}
        }
    }
}