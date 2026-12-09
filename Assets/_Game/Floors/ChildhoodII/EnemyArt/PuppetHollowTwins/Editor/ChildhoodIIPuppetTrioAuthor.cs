using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;

public static class ChildhoodIIPuppetTrioAuthor
{
    const string Dir = "Assets/_Game/Floors/ChildhoodII/EnemyArt/PuppetHollowTwins";
    static string id;
    static List<Material> mats;
    static int sequence;

    [MenuItem("Family Portrait/CHILDHOOD II/Author Puppet Hollow and Twins")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        foreach (var name in new[] {"Puppet", "Hollow", "TwinLeft", "TwinRight"})
        {
            id = name;
            sequence = 0;
            mats = new List<Material>();
            string[] palette = name switch
            {
                "Puppet" => new[] {"87553D","C4A874","342822","B94337","DCB97F","51423F"},
                "Hollow" => new[] {"626458","B3BDA9","17282A","73A4A4","DAD7BD","455251"},
                "TwinLeft" => new[] {"754853","CEC3AB","35242E","A33048","E9CFB4","54616B"},
                _ => new[] {"654754","BAC6BF","26313D","A33048","DEDBC6","53616E"}
            };
            for (int i=0;i<palette.Length;i++)
                mats.Add(MakeSurface(shader, palette[i], i));
            var root = new GameObject(name);
            if (name == "Puppet") Stringling(root.transform);
            else if (name == "Hollow") Empty(root.transform);
            else Twin(root.transform,name == "TwinRight");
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


    static void Stringling(Transform p)
    {
        var t=Part(p,"Torso",0,.85f,-.015f);
        t.localRotation=Quaternion.Euler(-14,9,-15);
        Shell(t,"Carved rib cage",0,10,R(-.22f,.13f,.10f),R(-.12f,.117f,.13f,-.03f),
            R(.06f,.19f,.126f,.07f),R(.25f,.243f,.12f,.067f,.013f),R(.365f,.078f,.062f));
        Shell(t,"Sleeveless waist wrap",5,8,R(-.23f,.16f,.12f),R(-.15f,.12f,.142f,-.02f));
        for(int i=0;i<5;i++)
            Tube(t,"Painted stay",i%2==0?3:1,V(-.072f+i*.049f,-.113f,.116f),V(.028f+i*.031f,.197f,.138f),.010f,.008f,5);
        var h=Part(p,"Head",.016f,1.235f,.033f);
        h.localRotation=Quaternion.Euler(12,13,-21);
        Shell(h,"Wood mask cut from a hinge",1,9,R(-.18f,.077f,.058f,-.026f),R(-.12f,.133f,.112f),
            R(.07f,.174f,.123f,.019f,.012f),R(.24f,.124f,.10f,.048f),R(.27f,.072f,.072f));
        Oval(h,"Nail eye socket",2,-.057f,.095f,.136f,.043f,.055f,.029f,7);
        Oval(h,"Offset brass eye",4,.062f,.119f,.140f,.023f,.019f,.011f,7);
        Tube(h,"Mask seam",2,V(.104f,-.075f,.119f),V(.130f,.176f,.104f),.008f,.009f,5);
        Tube(h,"Split painted chin",3,V(-.07f,-.11f,.115f),V(.022f,-.07f,.148f),.012f,.008f);
        for(int s=-1;s<=1;s+=2)
        {
            var a=Part(p,s<0?"ArmL":"ArmR",s*.244f,1.05f,-.01f);
            a.localRotation=Quaternion.Euler(0,0,s*(s>0?16:31));
            float length=s<0?.75f:.60f;
            Vector3 elbow=V(s*.067f,-length*.50f,.064f), hand=V(s*.19f,-length,.114f);
            Tube(a,"Turned upper handle",0,V(0,.01f,0),elbow,.048f,.058f,7);
            Oval(a,"Exposed elbow pivot",4,elbow.x,elbow.y,elbow.z,.068f,.061f,.063f,8);
            Tube(a,"Splintered long forearm",1,elbow,hand,.046f,.064f,7);
            Oval(a,"Lacquered palm",0,hand.x,hand.y-.041f,hand.z,.072f,.072f,.044f);
            for (int j=0;j<3;j++)
                Tube(a,"Split clawlet",0,hand+V((j-1)*.056f,-.073f,.018f),
                    hand+V((j-1)*.077f,-.24f+(j%2)*.036f,.077f),.023f,.012f,5);
            AddLeg(p,s,0,.62f,.122f,.54f);
        }
        Tube(p,"Slack upper string",5,V(-.19f,1.19f,.016f),V(-.12f,1.68f,-.093f),.008f,.004f,5);
        Tube(p,"Slack upper string",5,V(.27f,1.18f,-.076f),V(.18f,1.71f,-.075f),.006f,.004f,5);
    }

    static void Empty(Transform p)
    {
        var t=Part(p,"Torso",.009f,.69f,-.021f);
        Shell(t,"Ribbed coat back",5,9,R(-.21f,.164f,.088f,.024f,-.091f),R(-.11f,.23f,.119f,0,-.071f),
            R(.17f,.224f,.104f,-.025f,-.070f),R(.34f,.204f,.085f,.029f,-.041f),R(.42f,.077f,.062f,.058f,-.052f));
        Shell(t,"Void behind the ribs",2,9,R(-.125f,.139f,.04f,0,.026f),R(.06f,.145f,.051f,0,.019f),
            R(.26f,.118f,.048f,.025f,.034f),R(.353f,.07f,.03f,.032f,.033f));
        for(int i=0;i<4;i++) for(int s=-1;s<=1;s+=2)
        {
            float y=-.12f+i*.116f;var a=V(.226f*s,y,-.015f);
            Vector3 b=V(.16f*s,y+.024f,.097f),c=V(.062f*s,y+.041f,.119f);
            Tube(t,"Ceramic rib",1,a,b,.033f,.027f,7);
            if(i!=1 || s!=1)Tube(t,"Unjoined rib tip",i==2?4:1,b,c,.025f,.011f,7);
        }
        var h=Part(p,"Head",.033f,1.20f,-.04f);
        h.localRotation=Quaternion.Euler(18,-12,4);
        Shell(h,"Washed ceramic head shell",1,11,R(-.18f,.092f,.086f,.027f,.036f),R(-.07f,.175f,.112f,.013f,.02f),
            R(.07f,.212f,.135f,0,.01f),R(.24f,.146f,.117f,-.027f,-.034f),R(.273f,.046f,.051f,-.031f,-.025f));
        Oval(h,"Hollow face shadow",2,.006f,.022f,.147f,.112f,.148f,.026f,10);
        Tube(h,"Chipped face rim left",4,V(-.075f,.12f,.173f),V(-.12f,.046f,.174f),.020f,.017f,6);
        Tube(h,"Chipped face rim right",4,V(.081f,.121f,.167f),V(.112f,.013f,.168f),.019f,.014f,6);
        Oval(h,"Single deep glaze",3,.02f,-.013f,.175f,.021f,.029f,.007f,7);
        for(int s=-1;s<=1;s+=2)
        {
            var a=Part(p,s<0?"ArmL":"ArmR",s*.227f+.02f,1.002f,-.057f);
            Shell(a,"Vacant sleeve",5,7,R(-.55f,.068f,.051f,s*.032f,.04f),R(-.42f,.093f,.068f,s*.054f),
                R(-.1f,.105f,.084f,s*.037f),R(.069f,.099f,.078f));
            Oval(a,"Empty porcelain cuff",2,s*.034f,-.552f,.026f,.045f,.030f,.043f,7);
            AddLeg(p,s,5,.50f,.120f,.43f);
        }
    }

    static void Twin(Transform p,bool other)
    {
        int fabric=other?5:0;
        var t=Part(p,"Torso",0,.691f,0);
        t.localRotation=Quaternion.Euler(other?21:-10,0,other?-15:17);
        Shell(t,"Old casing with stitched seam",fabric,9,R(-.17f,.14f,.104f),R(-.061f,.176f,.113f),
            R(.133f,.193f,.143f,other?-.024f:.035f,.023f),R(.281f,.216f,.141f,other?-.026f:.043f),
            R(.381f,.078f,.069f));
        for(int i=0;i<4;i++) Tube(t,"Repair seam",4,V(-.10f+i*.053f,.009f,.133f),V(-.075f+i*.053f,.093f,.157f),.013f,.009f,5);
        Oval(t,"Silk thread exit",3,other?-.166f:.179f,.19f,.10f,.084f,.052f,.058f,9);
        var h=Part(p,"Head",other?-.033f:.05f,1.121f,.079f);
        h.localRotation=Quaternion.Euler(other?23:9,other?7:-13,other?-23:19);
        Shell(h,other?"Thin receiver mask":"Swollen matching mask",1,10,R(-.155f,.069f,.07f,.035f),
            R(-.111f,.123f,.093f,.021f,.03f),R(.013f,other?.127f:.181f,.129f),
            R(.13f,other?.125f:.16f,.127f,-.026f),R(.231f,.054f,.064f,-.059f,-.022f));
        Oval(h,"Torn left eye",2,-.064f,.058f,.134f,.032f,.041f,.024f);
        Oval(h,"Torn right eye",2,.061f,.066f,.132f,.041f,.031f,.024f);
        if(other)
        {
            Oval(h,"Speaking tube interior",2,.009f,-.062f,.14f,.053f,.042f,.025f);
            Tube(h,"Bent lower face tube",4,V(.016f,-.106f,.149f),V(.02f,-.18f,.205f),.013f,.017f,7);
            Oval(h,"Turquoise witness bead",5,-.058f,.067f,.163f,.015f,.019f,.011f);
        }
        else
        {
            Oval(h,"Horizontal stitched mouth",2,-.002f,-.072f,.137f,.092f,.030f,.032f);
            for(int j=0;j<4;j++) Tube(h,"Wire stitch",4,V(-.071f+j*.050f,-.105f,.146f),V(-.073f+j*.048f,-.052f,.165f),.008f,.008f,5);
            Oval(h,"Red witness bead",3,.068f,.063f,.154f,.018f,.018f,.011f);
        }
        for(int s=-1;s<=1;s+=2)
        {
            var a=Part(p,s<0?"ArmL":"ArmR",s*.225f,1.024f,.009f);
            float length=other?.43f:(s<0?.73f:.55f);
            var elbow=V(s*.08f,-length*.47f,.096f);
            var hand=V(s*.123f,-length,.137f);
            Tube(a,"Mismatched sleeve",fabric,V(0,0,0),elbow,.082f,.067f,8);
            Tube(a,"Bent joint",other?4:1,elbow,hand,.055f,.047f,7);
            Oval(a,"Small open palm",1,hand.x,hand.y-.043f,hand.z,.058f,.069f,.043f);
            AddLeg(p,s,fabric,.53f,.107f,.458f);
        }
    }

    static void AddLeg(Transform p,int s,int mat,float height,float offset,float length)
    {
        var leg=Part(p,s<0?"LegL":"LegR",s*offset,height,-.025f);
        var knee=V(s*.065f,-length*.44f,.10f);
        Tube(leg,"Bent thigh",mat,V(0,.01f,.0f),knee,.068f,.059f,7);
        Oval(leg,"Pronounced knee rivet",4,knee.x,knee.y,knee.z,.061f,.060f,.061f,7);
        Tube(leg,"Thin shin spindle",mat,knee,V(s*.075f,-length,.014f),.053f,.041f,7);
        Oval(leg,"Offset foot",2,s*.075f,-length,.066f,.079f,.064f,.145f,8);
    }
}
