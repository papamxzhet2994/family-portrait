using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;

public static class ChildhoodIIGrudgeDollArt
{
    const string Dir = "Assets/_Game/Floors/ChildhoodII/EnemyArt/GrudgeReflectionDoll";
    static string id;
    static List<Material> mats;
    static int sequence;

    [MenuItem("Family Portrait/CHILDHOOD II/Author Grudge Reflection and Doll")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        foreach (var name in new[] {"Grudge", "Reflection", "BrokenDoll"})
        {
            id = name;
            sequence = 0;
            mats = new List<Material>();
            string[] palette = name == "Grudge"
                ? new[] {"534A49","99948B","262222","99534B","B4A397","493337"}
                : name == "Reflection"
                ? new[] {"47495B","B7A598","26272F","A62936","CEBDAA","334046"}
                : new[] {"566058","CCC2A1","4A3F39","984743","D2B889","41455E"};
            for (int i=0;i<palette.Length;i++)
                mats.Add(MakeSurface(shader, palette[i], i));
            var root = new GameObject(name);
            if (name == "Grudge") Grudge(root.transform);
            else if (name == "Reflection") Reflection(root.transform);
            else Doll(root.transform);
            FamilyPortrait.Editor.ChildhoodIISilhouettePass.Author(name, root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, Dir+"/"+name+".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
    }

    static Material MakeSurface(Shader shader,string hex,int i)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out Color tone);
        string stem=Dir+"/"+id+"Surface"+i;
        var tex = new Texture2D(32,32,TextureFormat.RGBA32,false) { name=id+" Surface "+i, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat };
        var rng = new System.Random(id.Length*157+i*2039);
        var px = new Color[1024];
        for (int y=0;y<32;y++)
        for (int x=0;x<32;x++)
        {
            float grain=(float)rng.NextDouble()*.16f-.08f;
            float blot=Mathf.PerlinNoise(x*.12f+i*8,y*.12f)*.24f-.13f;
            float pattern=i==0 && (x%5==0 || y%5==0) ? -.1f : 0f;
            if (i==1 && Mathf.Abs(y-((x*3+13)%32))<1 && x%11<5) pattern=-.19f;
            px[y*32+x]=new Color(tone.r+grain+blot+pattern,tone.g+grain+blot+pattern,tone.b+grain+blot+pattern,1);
        }
        tex.SetPixels(px); tex.Apply();
        var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(stem+".asset");
        if (texAsset) { EditorUtility.CopySerialized(tex,texAsset); Object.DestroyImmediate(tex); }
        else { AssetDatabase.CreateAsset(tex,stem+".asset"); texAsset=tex; }
        var mat=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
        if (!mat) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,stem+".mat"); }
        mat.mainTexture=texAsset;
        mat.SetColor(mat.HasProperty("_BaseColor")?"_BaseColor":"_Color", Color.white);
        if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",i==1?.36f:.2f);
        if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",i==1?.36f:.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Transform Part(Transform p,string name,float x,float y,float z)
    {
        var t=new GameObject(name).transform;
        t.SetParent(p,false); t.localPosition=V(x,y,z);
        return t;
    }

    // Topology follows Y rings. Rows hold y, half-width, depth, then optional X/Z center shifts.
    static void Shell(Transform p,string label,int material,int n,params float[][] ring)
    {
        var obj=Part(p,label,0,0,0);
        var verts=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
        Vector3 Pos(int r,int i)
        {
            var a=2*Mathf.PI*i/n;
            var row=ring[r];
            return V(Mathf.Cos(a)*row[1]+(row.Length>3?row[3]:0),row[0],Mathf.Sin(a)*row[2]+(row.Length>4?row[4]:0));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector2 u,Vector2 v,Vector2 w)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-12f) return;
            int k=verts.Count; verts.Add(a);verts.Add(b);verts.Add(c); uv.Add(u);uv.Add(v);uv.Add(w);
            tris.Add(k);tris.Add(k+1);tris.Add(k+2);
        }
        for(int j=0;j<ring.Length-1;j++)
        for(int i=0;i<n;i++)
        {
            float s=(float)i/n,t=(float)(i+1)/n,k=(float)j/(ring.Length-1),l=(float)(j+1)/(ring.Length-1);
            Face(Pos(j,i),Pos(j+1,i),Pos(j+1,i+1),new Vector2(s,k),new Vector2(s,l),new Vector2(t,l));
            Face(Pos(j,i),Pos(j+1,i+1),Pos(j,i+1),new Vector2(s,k),new Vector2(t,l),new Vector2(t,k));
        }
        foreach(int r in new[]{0,ring.Length-1})
        for(int i=0;i<n;i++)
        {
            var row=ring[r]; var center=V(row.Length>3?row[3]:0,row[0],row.Length>4?row[4]:0);
            Vector2 Tex(int k){float a=2*Mathf.PI*k/n;return new Vector2(.5f+.5f*Mathf.Cos(a),.5f+.5f*Mathf.Sin(a));}
            int p1=r==0?i:i+1,p2=r==0?i+1:i;
            Face(center,Pos(r,p1),Pos(r,p2),new Vector2(.5f,.5f),Tex(p1),Tex(p2));
        }
        var mesh=new Mesh {name=id+" "+label};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        var path=Dir+"/"+id+"_"+(sequence++)+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
        else AssetDatabase.CreateAsset(mesh,path);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mats[material];
    }
    static float[] R(float y,float x,float z,float dx=0,float dz=0)=>new[]{y,x,z,dx,dz};
    static void Oval(Transform p,string name,int mat,float x,float y,float z,float w,float h,float d,int n=7)
    {
        var t=Part(p,name,x,y,z);
        Shell(t,"Skin",mat,n,R(-h,.18f*w,.2f*d),R(-.68f*h,.78f*w,.7f*d),R(0,w,d),R(.68f*h,.78f*w,.76f*d),R(h,.18f*w,.2f*d));
    }
    static void Tube(Transform p,string name,int mat,Vector3 a,Vector3 b,float ra,float rb,int n=6)
    {
        var t=Part(p,name,a.x,a.y,a.z);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        float l=Vector3.Distance(a,b);
        Shell(t,"Section",mat,n,R(0,ra*.8f,ra*.8f),R(l*.12f,ra,ra),R(l*.88f,rb,rb),R(l,rb*.8f,rb*.8f));
    }

    static void Grudge(Transform p)
    {
        var torso=Part(p,"Torso",0,.66f,-.04f);
        Shell(torso,"Collapsed overcoat",0,10,R(-.33f,.2f,.15f),R(-.16f,.29f,.19f),R(.14f,.22f,.17f,.036f),R(.37f,.37f,.24f,.048f,.025f),R(.51f,.28f,.22f,.11f,.07f),R(.55f,.13f,.13f,.12f,.09f));
        Shell(torso,"Folded spine",5,7,R(.04f,.04f,.045f,-.08f,-.17f),R(.28f,.1f,.07f,.035f,-.17f),R(.48f,.12f,.076f,.08f,-.1f));
        for(int i=0;i<4;i++) Tube(torso,"Coat staple",4,V(-.04f+i*.026f,.03f+i*.073f,.173f),V(.034f+i*.023f,.019f+i*.073f,.185f),.012f,.008f,5);
        var head=Part(p,"Head",.14f,1.12f,.22f);head.localRotation=Quaternion.Euler(16,0,12);
        Shell(head,"Convex ruined head",1,10,R(-.26f,.13f,.13f,0,.056f),R(-.2f,.2f,.18f,-.015f,.047f),R(-.04f,.26f,.24f,-.028f,.012f),R(.18f,.24f,.2f,.017f),R(.29f,.15f,.14f,.05f,-.04f),R(.34f,.09f,.07f,.083f,-.05f));
        Oval(head,"Deep reverse mouth",2,0,-.116f,.236f,.139f,.084f,.032f,10);
        for(int i=0;i<5;i++) Oval(head,"Broken tooth",4,-.085f+i*.038f,-.085f-(i%2)*.018f,.258f,.012f,.028f,.011f,5);
        Oval(head,"Sunken left eye",2,-.11f,.112f,.185f,.061f,.037f,.037f);
        Oval(head,"Sunken right eye",2,.08f,.106f,.19f,.065f,.037f,.037f);
        Oval(head,"Burnt pinpoint",3,.068f,.105f,.223f,.018f,.015f,.009f);
        for(int s=-1;s<=1;s+=2)
        {
            var arm=Part(p,s<0?"ArmL":"ArmR",s*.31f+.04f,1.011f,.02f);
            float drop=s<0?.69f:.58f;
            Shell(arm,"Hanging sleeve",0,8,R(-drop,.064f,.067f,s*.21f,.11f),R(-drop+.18f,.103f,.085f,s*.15f,.055f),R(-.32f,.11f,.096f,s*.19f,-.035f),R(-.12f,.145f,.12f,s*.11f),R(.075f,.114f,.11f));
            Oval(arm,"Pale knuckle",1,s*.21f,-drop-.059f,.12f,.08f,.09f,.066f);
            for (int i=0;i<3;i++) Tube(arm,"Finger",1,V(s*.21f+(i-1)*.043f,-drop-.102f,.147f),V(s*.25f+(i-1)*.042f,-drop-.21f+(i%2)*.027f,.18f),.021f,.013f);
            var leg=Part(p,s<0?"LegL":"LegR",s*.16f,.49f,-.025f);
            Shell(leg,"Crushed trouser",5,7,R(-.37f,.073f,.071f,s*.04f,-.038f),R(-.24f,.107f,.1f,s*.036f,.026f),R(-.09f,.104f,.12f,s*.012f,0),R(.1f,.137f,.15f));
            Oval(leg,"Heavy shoe",2,s*.045f,-.42f,.025f,.105f,.07f,.19f);
        }
    }

    static void Reflection(Transform p)
    {
        var torso=Part(p,"Torso",0,.69f,0);
        Shell(torso,"Stretched school sweatshirt",0,10,R(-.17f,.16f,.13f),R(-.092f,.19f,.15f),R(.19f,.227f,.14f,-.045f),R(.35f,.31f,.15f,-.057f,-.02f),R(.445f,.104f,.096f,-.025f));
        Shell(torso,"Diagonal torn neck",2,9,R(.385f,.16f,.12f,-.036f,.003f),R(.42f,.135f,.105f,-.03f),R(.455f,.103f,.087f,-.021f));
        Oval(torso,"Front torn pocket",5,-.001f,.035f,.138f,.105f,.084f,.022f,8);
        Tube(torso,"Red cable I",3,V(-.219f,.56f,.071f),V(-.142f,.28f,.168f),.012f,.01f);
        Tube(torso,"Red cable II",3,V(-.142f,.28f,.168f),V(.019f,.05f,.155f),.01f,.009f);
        var head=Part(p,"Head",-.027f,1.216f,.032f);head.localRotation=Quaternion.Euler(4,-9,-10);
        Shell(head,"Asymmetric hollow-eyed face",1,12,R(-.158f,.085f,.091f,.035f,.034f),R(-.093f,.154f,.137f,.012f,.015f),R(.051f,.192f,.157f,-.009f),R(.195f,.172f,.143f,-.015f,-.011f),R(.239f,.11f,.1f,-.018f,-.015f));
        Shell(head,"Dark irregular fringe",2,11,R(.101f,.176f,.125f,-.024f,-.034f),R(.181f,.203f,.177f,-.021f,-.015f),R(.246f,.169f,.135f,-.018f,-.022f),R(.274f,.07f,.079f,-.051f,-.03f));
        Tube(head,"Fringe lock",2,V(.063f,.191f,.131f),V(.11f,.077f,.137f),.052f,.015f);
        Oval(head,"Left empty eye",2,-.076f,.059f,.151f,.051f,.039f,.018f);
        Oval(head,"Right empty eye",2,.062f,.018f,.157f,.048f,.044f,.017f);
        Oval(head,"Dull left iris",4,-.077f,.056f,.172f,.011f,.013f,.009f,5);
        Oval(head,"Dull right iris",4,.062f,.01f,.176f,.009f,.014f,.009f,5);
        Oval(head,"Split mouth",2,.028f,-.078f,.143f,.053f,.02f,.017f);
        for (int i=0;i<9;i++)
        {
            Vector3 Arc(int a){float theta=Mathf.PI*a/9;return V(.211f*Mathf.Cos(theta)-.014f,.105f+.188f*Mathf.Sin(theta),-.02f);}
            Tube(head,"Headphone band",i%3==2?2:3,Arc(i),Arc(i+1),.019f,.02f);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Oval(head,"Red closed-back cup",3,-.014f+s*.19f,.085f,-.02f,.067f,.097f,.086f,8);
            Oval(head,"Cup cushion",2,-.014f+s*.154f,.087f,-.016f,.041f,.082f,.076f,8);
            var arm=Part(p,s<0?"ArmL":"ArmR",s*.25f-.048f,1.025f,-.014f);
            float length=s<0?.59f:.51f;
            Shell(arm,"Long sleeve",0,8,R(-length,.052f,.058f,s*.08f,.042f),R(-length*.77f,.081f,.073f,s*.106f,.018f),R(-length*.42f,.092f,.076f,s*.14f),R(.036f,.116f,.097f));
            Oval(arm,"Hanging hand",1,s*.08f,-length-.063f,.042f,.057f,.072f,.056f);
            var leg=Part(p,s<0?"LegL":"LegR",s*.094f,.64f,0);
            Shell(leg,"School trouser",5,7,R(-.506f,.055f,.062f,s*.055f),R(-.31f,.086f,.091f,s*.05f,-.012f),R(-.13f,.1f,.11f,s*.014f,.013f),R(.055f,.112f,.117f));
            Oval(leg,"Sneaker",2,s*.057f,-.553f,.061f,.072f,.084f,.15f,8);
            Oval(leg,"Rubber toe",4,s*.057f,-.576f,.15f,.064f,.046f,.064f,7);
        }
    }

    static void Doll(Transform p)
    {
        var torso=Part(p,"Torso",0,.635f,-.022f);
        Shell(torso,"Canvas dress body",0,10,R(-.262f,.345f,.197f,-.06f),R(-.171f,.286f,.176f,-.032f),R(.02f,.185f,.126f),R(.21f,.243f,.14f,.028f),R(.318f,.098f,.094f,.025f));
        Shell(torso,"Hanging hem",5,10,R(-.279f,.326f,.177f,-.073f),R(-.235f,.356f,.201f,-.06f),R(-.193f,.315f,.19f,-.05f));
        Oval(torso,"Faded heart patch",3,.045f,.106f,.133f,.077f,.066f,.024f);
        for(int i=0;i<5;i++) Tube(torso,"Stitch",4,V(-.10f+i*.036f,-.038f-i*.013f,.121f+i*.006f),V(-.086f+i*.036f,-.012f-i*.019f,.133f+i*.006f),.008f,.009f,5);
        var head=Part(p,"Head",.019f,1.015f,.018f);head.localRotation=Quaternion.Euler(6,4,-21);
        Tube(head,"Exposed neck screw",2,V(0,-.15f,-.005f),V(.02f,.026f,0),.063f,.055f);
        Shell(head,"Chipped biscuit porcelain",1,11,R(-.077f,.12f,.11f),R(-.026f,.199f,.174f,.015f,.012f),R(.137f,.225f,.192f,.017f),R(.286f,.196f,.164f),R(.341f,.07f,.097f,-.023f));
        Shell(head,"Painted worn cap",2,9,R(.19f,.21f,.159f,-.016f,-.03f),R(.29f,.208f,.171f,-.016f,-.025f),R(.354f,.116f,.115f,-.051f,-.033f));
        Oval(head,"Painted cheek left",3,-.133f,.067f,.143f,.049f,.024f,.024f);
        Oval(head,"Painted cheek right",3,.151f,.066f,.14f,.042f,.021f,.023f);
        Oval(head,"Empty broken glass socket",2,-.07f,.14f,.175f,.066f,.064f,.026f);
        Oval(head,"Loose glass bead",4,.077f,.147f,.174f,.057f,.053f,.032f);
        Oval(head,"Offset pupil",2,.093f,.139f,.207f,.017f,.022f,.009f);
        Tube(head,"Crack under eye",2,V(-.103f,.102f,.183f),V(-.114f,.063f,.179f),.007f,.004f,5);
        Tube(head,"Smile seam I",2,V(-.05f,.014f,.166f),V(.031f,.005f,.180f),.012f,.012f,5);
        Tube(head,"Smile seam II",3,V(.031f,.005f,.180f),V(.094f,.03f,.167f),.012f,.01f,5);
        Oval(head,"Sawed left ribbon",3,-.21f,.282f,-.022f,.103f,.061f,.058f,5);
        Oval(head,"Sawed right ribbon",3,-.112f,.304f,-.008f,.096f,.056f,.057f,5);
        for(int s=-1;s<=1;s+=2)
        {
            var arm=Part(p,s<0?"ArmL":"ArmR",s*.218f,.834f,.002f);
            var elbow=V(s*(s<0?.22f:.15f),s<0?-.29f:-.13f,.018f);
            var wrist=V(s*(s<0?.29f:.30f),s<0?-.44f:-.12f,s<0?.067f:.175f);
            Tube(arm,"Sleeve stump",5,V(0,.034f,0),elbow*.63f,.124f,.076f);
            Tube(arm,"Porcelain forearm",1,elbow,wrist,.067f,.049f);
            Oval(arm,"Ball hinge",2,elbow.x,elbow.y,elbow.z,.063f,.064f,.066f);
            Oval(arm,"Finger mitten",1,wrist.x,wrist.y-.01f,wrist.z,.065f,.076f,.058f);
            var leg=Part(p,s<0?"LegL":"LegR",s*.131f,.523f,-.052f);
            var knee=V(s*.072f,-.228f,s<0?.036f:-.022f);
            var ankle=V(s*(s<0?.039f:.112f),-.413f,s<0?.032f:.069f);
            Tube(leg,"Painted stocking",4,V(0,0,0),knee,.071f,.056f);
            Oval(leg,"Exposed knee hinge",2,knee.x,knee.y,knee.z,.059f,.055f,.053f);
            Tube(leg,"Stocking shin",1,knee,ankle,.048f,.043f);
            Oval(leg,"Scuffed Mary Jane",3,ankle.x,-.457f,ankle.z+.062f,.104f,.066f,.131f,8);
            Tube(leg,"Loose shoe strap",2,V(ankle.x-.064f,-.421f,ankle.z),V(ankle.x+.063f,-.417f,ankle.z+.004f),.016f,.014f,5);
        }
    }
}
