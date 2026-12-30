using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
internal static class ChildhoodIIRoomSetAuthor
{
    const string R="Assets/_Game/Floors/ChildhoodII/";
    const string K=R+"InteriorKitRooms/";
    static readonly Vector3 O=Vector3.zero;
    static readonly Dictionary<string,GameObject> Props=new();
    static readonly Dictionary<string,Mesh> Meshes=new();
    static readonly string[] Mats={"Swollen mahogany","Faded enamel","Cold cast iron","Cracked porcelain","Window silver","Dead photograph paper","Rust under paint","Moth-eaten rug"};
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder(K.TrimEnd('/'))) AssetDatabase.CreateFolder(R.TrimEnd('/'),"InteriorKitRooms");
        Make("Hollow enamel bath",p=>{ Part(p,"Feet",2,O,new(1.69f,.25f,.76f)); Part(p,"Bath outer bottom",3,new(0,.29f,0),new(2.2f,.34f,.93f)); Rim(p,3,new(0,.58f,0),2.27f,.99f,.13f,.11f); Rim(p,1,new(0,.47f,0),2.17f,.92f,.12f,.10f); Part(p,"Dry water shadow",4,new(0,.48f,0),new(2f,.016f,.8f)); });
        Make("Crooked basin",p=>{ Part(p,"Tapered ceramic stand",3,new(0,.04f,0),new(.43f,.65f,.43f),9); Part(p,"Uneven sink",1,new(.12f,.7f,0),new(1.12f,.26f,.71f),-16); Part(p,"Tap and missing cap",2,new(.2f,.96f,.15f),new(.12f,.20f,.25f)); Rim(p,3,new(.12f,.93f,-.02f),1.08f,.64f,.08f,.07f); });
        Make("Looped water pipe",p=>{ for(int i=0;i<5;i++) Part(p,"Bent iron segment",2,new(i*.28f,.42f+(i%2)*.08f,0),new(.33f,.081f,.09f),i*14); Part(p,"Stopcock",6,new(.53f,.52f,-.07f),new(.21f,.19f,.15f),22); });
        Make("Drain plate",p=>{ Part(p,"Drain perimeter",2,O,new(.63f,.043f,.62f),7); for(int i=-2;i<=2;i++) Part(p,"Clear slot "+i,4,new(i*.09f,.043f,0),new(.025f,.012f,.41f)); });
        Make("Buckled curtain",p=>{ for(int i=0;i<8;i++) Part(p,"Fold "+i,7,new(i*.15f,.02f,(i%2)*.10f),new(.18f,1.42f+i%3*.13f,.07f),i%2==0?25:-19); Part(p,"Pipe rod",2,new(.52f,1.69f,.03f),new(1.34f,.065f,.08f)); });
        Make("Glass medicine shelf",p=>{ Case(p,3,1.2f,1.33f,.48f); for(int i=0;i<3;i++) Part(p,"Tinted bottle",i%2==0?4:6,new(-.34f+i*.29f,.48f+i%2*.38f,.04f),new(.19f,.28f,.13f),i*19); });
        Make("Wonky armoire",p=>{ Case(p,0,1.68f,2.1f,.75f); for(int i=0;i<2;i++) Part(p,"Off-axis door",0,new(-.36f+i*.72f,.098f,-.34f+i*.10f),new(.67f,1.82f,.12f),i==0?-17:23); });
        Make("Narrow sprung cot",p=>{ Frame(p,0,1.16f,1.94f,.35f); Part(p,"Bent mattress",7,new(-.04f,.47f,0),new(1.04f,.26f,1.84f),-2); Part(p,"Flat pillow edge",3,new(.02f,.71f,.55f),new(.72f,.11f,.43f),-10); });
        Make("Misshapen headboard",p=>{ Part(p,"Bent left upright",0,new(-.45f,0,0),new(.14f,1.57f,.14f)); Part(p,"Bent right upright",0,new(.44f,0,-.06f),new(.14f,1.37f,.14f)); for(int i=0;i<4;i++) Part(p,"Arch rib",0,new(-.29f+i*.18f,.3f,0),new(.12f,.93f+i%3*.11f,.10f)); });
        Make("Hollow nightstand",p=>{ Case(p,0,.70f,.70f,.53f); Part(p,"Fallen lower drawer",1,new(.10f,.15f,-.30f),new(.51f,.15f,.40f),-10); });
        Make("Soft toy loop",p=>{ Part(p,"Toy body",7,O,new(.41f,.42f,.29f),12); Part(p,"Abraded ear",6,new(-.16f,.34f,0),new(.11f,.34f,.12f),17); Part(p,"Split seam",0,new(-.04f,.13f,-.13f),new(.024f,.18f,.034f),-28); });
        Make("Inverted table",p=>{ Frame(p,0,1.85f,1.16f,1.05f); p.Rotate(0,0,180); p.localPosition += Vector3.up*1.04f; });
        Make("Inverted armchair",p=>{ Arm(p,7); p.Rotate(0,0,180); p.localPosition+=Vector3.up*1.0f; });
        Make("Chair without back",p=>{ Frame(p,0,.58f,.64f,.61f); Part(p,"Missing back spindle",6,new(.20f,.58f,.27f),new(.08f,.31f,.08f)); });
        Make("Collapsed sideboard",p=>{ Case(p,0,1.92f,1.00f,.71f); Part(p,"Torn veneered back",6,new(.22f,.13f,-.35f),new(1.10f,.61f,.07f),24); });
        Make("Swollen photograph frame",p=>{ Part(p,"Old portrait backing",0,O,new(1.60f,1.86f,.13f),-2); Part(p,"Portrait mount",5,new(.02f,.12f,-.07f),new(1.37f,1.53f,.04f),-2); Part(p,"Print missing its centre",4,new(-.09f,.30f,-.11f),new(1.18f,1.21f,.06f),-9); Part(p,"Uneven lower frame",6,new(-.10f,.113f,-.11f),new(1.48f,.05f,.08f),5); });
        Make("Splintered triple frame",p=>{ for(int i=0;i<3;i++){Part(p,"Dark frame",0,new(i*.37f-.38f,0.03f*i,0),new(.38f,.62f+i%2*.15f,.1f),i*6-7);Part(p,"Frame paper",5,new(i*.37f-.38f,.11f+.03f*i,-.058f),new(.28f,.42f+i%2*.15f,.02f),i*6-7);} });
        Make("Pinboard of erasures",p=>{ Part(p,"Bowed cork",0,O,new(1.66f,1.03f,.1f)); for(int i=0;i<7;i++)Part(p,"Folded drawing",i%3==0?6:5,new(-.65f+i*.21f,.15f+i%3*.17f,-.067f),new(.24f,.32f,.026f),i*7-20); });
        Make("Stack of school notebooks",p=>{ for(int i=0;i<6;i++)Part(p,"Ruffled book",i%3==0?6:5,new(0,i*.05f,0),new(.48f-i*.013f,.04f,.35f),i*15); });
        Make("Door frame that stretches",p=>{ Part(p,"Left pillar",0,new(-.49f,0,0),new(.11f,3.55f,.13f),2);Part(p,"Right pillar",0,new(.47f,0,0),new(.12f,3.21f,.15f),-3);Part(p,"Crooked lintel",0,new(0,3.23f,0),new(1.03f,.15f,.13f),-2);Part(p,"Door in the wall",6,new(0,.23f,.025f),new(.74f,2.86f,.054f),-2); });
        Make("Hall sequence meter",p=>{ Case(p,2,.56f,1.22f,.23f);for(int i=0;i<3;i++)Part(p,"Oxidized indicator",i==2?6:4,new(0,.31f+i*.24f,-.15f),new(.17f,.135f,.025f)); });
        Make("Clock with no numbers",p=>{ Part(p,"Clock housing",0,O,new(.64f,.71f,.12f),8);Part(p,"Clock face",3,new(.02f,.15f,-.08f),new(.52f,.45f,.04f),8);Part(p,"Offset hand",2,new(.01f,.22f,-.11f),new(.045f,.22f,.018f),23); });
        Make("Tall pendulum cabinet",p=>{ Case(p,0,.59f,1.98f,.38f); Part(p,"Broken pendulum window",4,new(0,.35f,-.22f),new(.31f,.74f,.03f));Part(p,"Pendulum",2,new(.06f,.48f,-.248f),new(.095f,.46f,.022f),8); });
        Make("Wall mirror splinter",p=>{ Part(p,"Mirror sliver",4,O,new(.51f,1.30f,.11f),12);Part(p,"Delaminated back",6,new(-.02f,.02f,.072f),new(.52f,1.24f,.045f),11); });
        Make("Rounded CRT with mute dial",p=>{ Part(p,"Monitor body",2,O,new(.95f,.71f,.64f),-7);Part(p,"Convex cold glass",4,new(-.04f,.15f,-.31f),new(.69f,.48f,.09f),-7);for(int i=0;i<3;i++)Part(p,"Static trace",3,new(-.03f,.23f+i*.11f,-.356f),new(.53f,.018f,.012f),-7);Part(p,"Mute dial",6,new(.34f,.15f,-.32f),new(.10f,.11f,.05f)); });
        Make("Long tuning receiver",p=>{ Case(p,2,1.30f,.38f,.47f);for(int i=0;i<7;i++)Part(p,"Vent slat",6,new(-.49f+i*.105f,.18f,-.26f),new(.044f,.15f,.033f));Part(p,"Luminous frequency mark",4,new(.34f,.14f,-.275f),new(.25f,.089f,.025f)); });
        Make("Toy wind-up snail",p=>{ Part(p,"Bent foot",6,O,new(.58f,.19f,.22f),5);Part(p,"Spiral",1,new(-.05f,.10f,0),new(.31f,.41f,.28f),-12);Part(p,"Offset eye",3,new(.24f,.17f,-.091f),new(.11f,.16f,.089f)); });
        Make("Railway ramp segments",p=>{ for(int i=0;i<5;i++){Part(p,"Warped sleeper",0,new(i*.25f-.55f,i*.044f,0),new(.19f,.067f,.49f),i*9);Part(p,"Oxidized track",2,new(i*.24f-.55f,i*.044f+.07f,.13f),new(.26f,.038f,.041f),i*7);} });
        Make("Small toy chest lid",p=>{ Case(p,0,1.31f,.52f,.72f);Part(p,"Open top",6,new(.11f,.64f,.15f),new(1.20f,.076f,.64f),24); });
        Make("Accordion radiator",p=>{ for(int i=0;i<7;i++)Part(p,"Bent radiator fin "+i,1,new(i*.13f-.40f,.03f,0),new(.11f,.79f+i%2*.12f,.19f),i%3*3);Part(p,"Tube joins",2,new(0,.05f,.02f),new(1.09f,.08f,.12f)); });
        Make("Heavy rug with turned edge",p=>{ Part(p,"Rug centre",7,O,new(1.90f,.045f,1.13f),3);for(int i=0;i<5;i++)Part(p,"Turned seam",7,new(-.81f+i*.41f,.060f,-.54f),new(.34f,.03f,.10f),i*9); });
        Make("Scuffed marble shelf",p=>{ Case(p,3,1.24f,.94f,.57f);Part(p,"Uneven counter",4,new(.072f,.97f,0),new(1.44f,.083f,.71f),4); });
        Room("ch2-missing-water","Ванная без воды",new(.63f,.85f,.95f),1,new[]{
          P("Hollow enamel bath",-4.65f,3.55f,0,1.28f,true),P("Crooked basin",4.91f,3.74f,20,1.19f,true),
          P("Looped water pipe",-5.65f,4.92f,0,1.4f),P("Drain plate",-4.45f,0.85f,17f,1.23f,false,0.015f),P("Buckled curtain",-4.7f,5.13f,0,1.21f),P("Glass medicine shelf",3.2f,4.95f,0,1.13f),P("Scuffed marble shelf",-5.62f,-2.61f,66,1.08f,true)});
        Room("ch2-double-bedroom","Детская с чужой кроватью",new(.72f,.78f,.93f),1,new[]{
          P("Wonky armoire",4.8f,4.4f,0,1.13f,true),P("Narrow sprung cot",-4.8f,2.95f,0,1.43f,true),P("Misshapen headboard",-4.8f,4.47f,0,1.29f),P("Hollow nightstand",-6.02f,3.95f,0,1.02f),P("Soft toy loop",-4.8f,2.25f,-15f,1.05f,false,1.028f),P("Heavy rug with turned edge",-4.5f,1.38f,4f,1.85f),P("Clock with no numbers",2.65f,5.1f,0,1.18f,false,1.35f)});
        Room("ch2-overgrown-frames","Семья в полный рост",new(.67f,.77f,.99f),2,new[]{
          P("Swollen photograph frame",-4.65f,4.85f,0,1.54f),P("Swollen photograph frame",4.85f,5.05f,0,1.08f),
          P("Splintered triple frame",-2.7f,4.68f,-6f,1.1f),P("Wall mirror splinter",2.6f,4.75f,0,1.16f),P("Collapsed sideboard",-4.61f,3.4f,11,1.24f,true),P("Scuffed marble shelf",4.8f,-2.56f,-29,.98f,true),P("Glass medicine shelf",5.91f,2.13f,-82,.9f)});
        Room("ch2-stretched-hall","Три высокие двери",new(.66f,.78f,.87f),1,new[]{
          P("Door frame that stretches",-4.92f,4.54f,-9,1.16f),P("Door frame that stretches",-2.88f,4.87f,7,.96f),P("Door frame that stretches",4.65f,4.88f,14,1.18f),
          P("Hall sequence meter",-5.62f,2.94f,68,1.03f),P("Accordion radiator",4.92f,2.13f,-84,1.23f),P("Soft toy loop",4.55f,2.75f,20f,1.02f),P("Heavy rug with turned edge",-3.23f,-2.21f,19,1.40f)});
        Room("ch2-turning-table","Обратная сторона гостиной",new(.64f,.82f,.83f),3,new[]{
          P("Inverted table",-4.55f,2.5f,12f,1.36f,true),P("Inverted armchair",4.65f,3.1f,-10f,1.51f,true),
          P("Collapsed sideboard",-4.94f,-2.48f,13,1.16f,true),P("Chair without back",3.4f,-1.85f,15f,1.21f),P("Swollen photograph frame",4.14f,4.94f,13,1.05f),P("Heavy rug with turned edge",4.15f,2.6f,-12f,1.7f)});
        Room("ch2-drawing-wall","Комната зачёркнутых рисунков",new(.71f,.85f,.92f),2,new[]{
          P("Pinboard of erasures",-5.3f,5.05f,0,1.48f,false,0.95f),P("Pinboard of erasures",-2.78f,5.05f,0,1.3f,false,1.1f),P("Hollow nightstand",-4.72f,2.69f,26,1.27f,true),
          P("Stack of school notebooks",-4.72f,2.69f,26f,1.36f,false,0.99f),P("Stack of school notebooks",4.45f,-1.95f,15f,1.43f,false,0.015f),P("Splintered triple frame",-5.73f,3.50f,46,1.15f),P("Chair without back",5.32f,-2.50f,-34,1.11f,true)});
        Room("ch2-crooked-clockwall","Несовпадающие часы",new(.69f,.76f,.93f),2,new[]{
          P("Tall pendulum cabinet",-4.81f,4.29f,-13,1.29f,true),P("Tall pendulum cabinet",4.25f,4.63f,12,1.12f,true),P("Clock with no numbers",-3.25f,5.05f,0,1.46f,false,1.5f),
          P("Clock with no numbers",5.45f,5.1f,0,1.15f,false,1.35f),P("Wall mirror splinter",-6.6f,2.14f,52,1.40f,false,.39f),P("Wall mirror splinter",3.5f,-3.7f,0,1.27f),P("Splintered triple frame",4.6f,-3.85f,0,1.04f),P("Accordion radiator",-3.48f,-3.03f,23,1.33f)});
        Room("ch2-unwound-toyroom","Игрушки без завода",new(.65f,.77f,.95f),3,new[]{
          P("Toy wind-up snail",-4.6f,1.85f,25f,1.67f),P("Railway ramp segments",-2.95f,3.75f,18f,1.72f),P("Small toy chest lid",4.45f,2.25f,0,1.64f,true),
          P("Rounded CRT with mute dial",-4.83f,4.53f,11,1.42f),P("Long tuning receiver",-2.95f,4.85f,0,1.15f),P("Soft toy loop",3.05f,1.2f,-25f,1.15f),P("Chair without back",-5.03f,-2.48f,-20,1.35f,true)});
        AssetDatabase.SaveAssets();
    }
    static void Make(string name, Action<Transform> sculpt)
    {
        var g=new GameObject(name);var form=new GameObject("Authored mesh arrangement").transform;form.SetParent(g.transform,false);
        try {sculpt(form);ApplyDetailed(form,name);Props[name]=PrefabUtility.SaveAsPrefabAsset(g,K+name+".prefab");} finally {Object.DestroyImmediate(g);}
    }
    // Keep the historical child structure/IDs (used by room instance overrides),
    // but author the refined Blender surface as one shared-atlas renderer.
    static void ApplyDetailed(Transform form,string name)
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(K+"Detailed/"+name+".asset");
        bool bath=name is "Accordion radiator" or "Crooked basin" or "Glass medicine shelf"
            or "Scuffed marble shelf" or "Rounded CRT with mute dial" or "Long tuning receiver";
        bool story=name is "Splintered triple frame" or "Swollen photograph frame" or "Pinboard of erasures"
            or "Heavy rug with turned edge" or "Door frame that stretches" or "Chair without back";
        bool fragments=name is "Clock with no numbers" or "Wall mirror splinter" or "Soft toy loop"
            or "Small toy chest lid" or "Hollow nightstand" or "Buckled curtain";
        var material=AssetDatabase.LoadAssetAtPath<Material>(K+"Detailed/"+(bath?"BathMedia":story?"Story":fragments?"Fragments":"Furniture")+".mat");
        if(mesh==null || material==null) return;
        // Original material and renderer identities survive all room overrides.
        // The replacement surface is a thin paper with one front image UV.
        foreach(var group in form.GetComponentsInChildren<MeshRenderer>(true).GroupBy(r=>r.name))
        {
            string[] paper=group.Key switch {
                "Frame paper" when name=="Splintered triple frame"=>new[]{"Blank_A","Blank_B","Blank_C"},
                "Portrait mount" when name=="Swollen photograph frame"=>new[]{"Mount"},
                "Print missing its centre" when name=="Swollen photograph frame"=>new[]{"Photo"},
                "Folded drawing" when name=="Pinboard of erasures"=>new[]{"Note_A","Note_B","Note_C"},
                _=>null
            };
            int index=0;
            foreach(var old in group.OrderBy(r=>r.transform.localPosition.x))
            {
                if(paper==null){old.enabled=false;continue;}
                var paperMesh=AssetDatabase.LoadAssetAtPath<Mesh>(K+"Detailed/StoryPaper/StoryPaper_"+paper[index++%paper.Length]+".asset");
                if(paperMesh!=null)old.GetComponent<MeshFilter>().sharedMesh=paperMesh;
            }
        }
        form.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        form.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        // The room cue's serialized target remains the original named child,
        // never the visual mesh arrangement as a whole.
        string moving=name=="Tall pendulum cabinet"?"Pendulum":
            name=="Rounded CRT with mute dial"?"Mute dial":null;
        if(moving!=null)
            Detail(form.Find(moving),"Refined "+moving,name+" - moving "+moving,material,false);
        if(name=="Glass medicine shelf")
            Detail(form,"Clear cabinet panes",name+" - glass",
                AssetDatabase.LoadAssetAtPath<Material>(K+"Detailed/CabinetGlass.mat"),true);
    }
    static void Detail(Transform parent,string label,string meshName,Material material,bool glass)
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(K+"Detailed/"+meshName+".asset");
        if(parent==null || mesh==null || material==null)return;
        var g=new GameObject(label);g.transform.SetParent(parent,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;
        if(glass){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
    }
    static (string name,Vector3 position,float yaw,float scale,bool solid) P(string name,float x,float z,float yaw,float scale,bool solid=false,float y=0) => (name,new(x,y,z),yaw,scale,solid);
    static void Room(string id,string title,Color fill,int rank,(string name,Vector3 position,float yaw,float scale,bool solid)[] list)
    {
      var root=new GameObject(id);
      try
      {
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(R+"Rooms/Cold apartment shell.prefab"),root.transform);
        var set=new GameObject("Furnishings").transform;set.SetParent(root.transform,false);
        foreach(var f in list)
        {
          var g=(GameObject)PrefabUtility.InstantiatePrefab(Props[f.name],set);
          g.transform.localPosition=f.position;g.transform.localRotation=Quaternion.Euler(0,f.yaw,0);g.transform.localScale=Vector3.one*f.scale;
          if(!ConfigureFurnitureFootprint(g,f.name) && f.solid)
            throw new InvalidOperationException("Missing Childhood II furniture footprint: "+f.name);
        }
        var lamp=new GameObject("Local bluish reflection").AddComponent<Light>();lamp.transform.SetParent(set,false);
        lamp.transform.localPosition=new(-4.3f,2.2f,3.57f);lamp.type=LightType.Point;lamp.range=6.5f;
        lamp.color=fill;lamp.intensity=2.3f;lamp.shadows=LightShadows.None;
        ChildhoodIIStaticFootprintAuthor.Configure(root,id);
        var env=PrefabUtility.SaveAsPrefabAsset(root,R+"Rooms/"+id+".prefab");
        string path=R+"Layout/"+id+".asset";
        var tpl=AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
        if(tpl==null) {tpl=ScriptableObject.CreateInstance<RoomTemplate>();AssetDatabase.CreateAsset(tpl,path);}
        EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<RoomTemplate>(R+"Layout/ch2-sideways-kitchen.asset"),tpl);
        tpl.name=id;var so=new SerializedObject(tpl);so.FindProperty("identifier").stringValue=id;so.FindProperty("environment").objectReferenceValue=env;
        so.FindProperty("title").stringValue=title;so.FindProperty("difficulty").intValue=rank;so.FindProperty("weight").intValue=12;
        so.FindProperty("fillColor").colorValue=fill;so.ApplyModifiedPropertiesWithoutUndo();
      }
      finally{Object.DestroyImmediate(root);}
    }
    // Root-local conservative body footprints; keep visual meshes, trigger volumes and small clutter separate.
    // Large furniture can block movement; an elevated CRT relies on the cabinet underneath.
    internal static bool ConfigureFurnitureFootprint(GameObject prop,string name)
    {
        if(prop.transform.localPosition.y>.12f)return false;
        (Vector3 center,Vector3 size) footprint=name switch
        {
            "Hollow enamel bath" => (new Vector3(0f,0.35f,0f),new Vector3(1.96f,0.66f,0.8f)),
            "Crooked basin" => (new Vector3(0.13f,0.53f,0f),new Vector3(1.1f,1.02f,0.82f)),
            "Glass medicine shelf" => (new Vector3(-0.01f,0.67f,0.015f),new Vector3(1.14f,1.3f,0.46f)),
            "Wonky armoire" => (new Vector3(-0.02f,0.93f,-0.035f),new Vector3(1.64f,1.82f,0.81f)),
            "Narrow sprung cot" => (new Vector3(-0.007f,0.4f,0f),new Vector3(1.16f,0.8f,1.92f)),
            "Hollow nightstand" => (new Vector3(0f,0.39f,-0.1f),new Vector3(0.7f,0.76f,0.72f)),
            "Inverted table" => (new Vector3(0.014f,0.51f,0f),new Vector3(1.8f,1.02f,1.16f)),
            "Inverted armchair" => (new Vector3(-0.002f,0.4f,0.007f),new Vector3(1.12f,0.8f,0.8f)),
            "Chair without back" => (new Vector3(0f,0.45f,0f),new Vector3(0.56f,0.9f,0.61f)),
            "Collapsed sideboard" => (new Vector3(-0.02f,0.54f,-0.09f),new Vector3(1.88f,1.04f,0.89f)),
            "Tall pendulum cabinet" => (new Vector3(-0.006f,0.92f,-0.024f),new Vector3(0.57f,1.8f,0.44f)),
            "Rounded CRT with mute dial" => (new Vector3(0.018f,0.38f,-0.016f),new Vector3(0.93f,0.74f,0.7f)),
            "Small toy chest lid" => (new Vector3(0.015f,0.34f,0.1f),new Vector3(1.32f,0.66f,0.88f)),
            "Scuffed marble shelf" => (new Vector3(0.058f,0.51f,-0.006f),new Vector3(1.36f,1f,0.69f)),
            _ => (Vector3.zero,Vector3.zero)
        };
        if(footprint.size==Vector3.zero)return false;
        prop.layer=LayerMask.NameToLayer("EnvironmentSolid");
        var box=prop.GetComponent<BoxCollider>() ?? prop.AddComponent<BoxCollider>();
        box.center=footprint.center;box.size=footprint.size;box.isTrigger=false;
        return true;
    }
    static void Case(Transform p,int mat,float w,float h,float z)
    {
        for(int i=-1;i<=1;i+=2)Part(p,"Warped upright",mat,new(i*w*.43f,.04f,0),new(w*.13f,h,z),i*4);
        for(int j=0;j<3;j++)Part(p,"Recessed warped shelf",mat,new(0,.02f+h*j*.46f,.026f),new(w,h*.095f,z*.94f),j==1?4:-3);
        Part(p,"Aged back panel",mat,new(0,.09f,z*.425f),new(w*.94f,h*.89f,z*.13f),1);
    }
    static void Frame(Transform p,int mat,float w,float z,float h)
    {
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)Part(p,"Misaligned leg",mat,new(x*w*.38f,O.y,y*z*.38f),new(w*.1f,h,z*.1f),x*y*12);
        Part(p,"Notched surface",mat,new(0,h*.91f,0),new(w,h*.11f,z),-3);
    }
    static void Arm(Transform p,int mat)
    {
      Part(p,"Sagging cushion",mat,new(0,.20f,0),new(.82f,.42f,.81f),-3);
      Part(p,"Warped fabric back",mat,new(.13f,.59f,.30f),new(.82f,.54f,.25f),3);
      for(int i=-1;i<=1;i+=2)Part(p,"Bent arm",mat,new(i*.47f,.48f,0),new(.18f,.23f,.80f),i*7);
    }
    static void Rim(Transform p,int mat,Vector3 y,float w,float z,float t,float h)
    {
        for(int i=-1;i<=1;i+=2){
            Part(p,"Outer longitudinal rim",mat,y+Vector3.forward*i*z*.48f,new(w,h,t),i*2);
            Part(p,"Cast curved end",mat,y+Vector3.right*i*w*.45f,new(t,h,z),i*2);}
    }
    static void Part(Transform p,string name,int material,Vector3 pos,Vector3 scale,float yaw=0)
    {
       var g=new GameObject(name);
       g.transform.SetParent(p,false);g.transform.localPosition=pos;
       g.transform.localRotation=Quaternion.Euler(0,yaw,0);
       g.transform.localScale=scale;
       // The three profiles deliberately have differing corner radii, bent upper planes and baked UVs.
       int style = material%3;
       g.AddComponent<MeshFilter>().sharedMesh=Form(style);
       g.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/"+Mats[material]+".mat");
    }
    static Mesh Form(int style)
    {
      string path=K+"Inexact profile "+style+".asset";
      if(Meshes.TryGetValue(path,out var m))return m;
      m=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(m!=null)return Meshes[path]=m;
      var v=new List<Vector3>();var u=new List<Vector2>();var ix=new List<int>();
      var loop=new Vector2[]{new(-.50f,-.33f),new(-.36f,-.50f),new(.35f,-.49f),new(.50f,-.35f),
        new(.48f,.36f),new(.36f,.50f),new(-.38f,.47f),new(-.49f,.31f)};
      Vector3 Pt(int i,int h)
      {
        Vector2 a=loop[i];float s=h==0?.93f:h==1?1f:h==2?.98f:.90f;
        float y=h==0?0:h==1?.09f:h==2?.83f:1f;
        return new(a.x*s + h*.012f*(style-1),y*(1f+.07f*Mathf.Sin(i*2.7f+style)),a.y*s);
      }
      for(int h=0;h<3;h++)for(int i=0;i<8;i++)
      {
        int n=(i+1)%8, b=v.Count;
        v.AddRange(new[]{Pt(i,h),Pt(i,h+1),Pt(n,h+1),Pt(n,h)});
        u.AddRange(new Vector2[]{new(0,0),new(0,1),new(1,1),new(1,0)});
        ix.AddRange(new[]{b,b+1,b+3,b+3,b+1,b+2});
      }
      for(int h=0;h<=3;h+=3)
      {
        var x=v.Count;v.Add(new(0,h==0?0:.99f,0));u.Add(new(.5f,.5f));
        for(int i=0;i<8;i++){var pt=Pt(i,h);v.Add(pt);u.Add(new(pt.x+.5f,pt.z+.5f));}
        for(int i=0;i<8;i++){int b=x+1+i,n=x+1+(i+1)%8;if(h==0)ix.AddRange(new[]{x,b,n});else ix.AddRange(new[]{x,n,b});}
      }
      m=new Mesh{name="Distorted beveled silhouette "+style};m.SetVertices(v);m.SetUVs(0,u);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateBounds();
      AssetDatabase.CreateAsset(m,path);return Meshes[path]=m;
    }
}
}