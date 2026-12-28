using System.Collections.Generic;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    internal static partial class ApartmentLookBuilder
    {
        private const string Root="Assets/_Game/Art/Environment/Apartment/";
        private const string Dinner="Assets/_Game/Art/Environment/AfterDinner/";
        private const string Path=Root+"Evening.asset";
        internal static ApartmentLook Library() => AssetDatabase.LoadAssetAtPath<ApartmentLook>(Path);

        [MenuItem("Family Portrait/Детство/Собрать отделку квартиры")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Root.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Game/Art/Environment","Apartment");
            var look=Library();
            if (!look)
            {
                look=ScriptableObject.CreateInstance<ApartmentLook>();
                AssetDatabase.CreateAsset(look,Path);
            }
            // Inherit the living room's light positions, profile and GPU dust, without its rug.
            GameObject rig=PrefabUtility.LoadPrefabContents(Dinner+"AfterDinner.prefab");
            try
            {
                rig.name="Evening light";
                InitialPrototypeBuilder.Configure(rig.GetComponent<RoomLightRig>(),
                    ("timber",AssetDatabase.LoadAssetAtPath<Material>(Root+"Flaking veneer.mat")),
                    ("fittings",AssetDatabase.LoadAssetAtPath<Material>(Root+"Old brass.mat")),
                    ("childhoodIIGrade",AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(Dinner+"Blue Hour Childhood II.asset")),
                    ("schoolGrade",AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(Dinner+"Blue Hour School I.asset")));
                Object.DestroyImmediate(rig.transform.Find("Threadbare medallion").gameObject);
                look.rig=PrefabUtility.SaveAsPrefabAsset(rig,Root+"Evening light.prefab").GetComponent<RoomLightRig>();
            }
            finally { PrefabUtility.UnloadPrefabContents(rig); }

            Material Ground(string name,int style) =>
                Surface(name,Texture(name,(u,v,n)=>Flooring(u,v,n,style)),Color.white,style == 2 ? .27f : .17f);
            look.oak=AssetDatabase.LoadAssetAtPath<Material>(Dinner+"Old Oak.mat");
            look.linoleum=Ground("Dulled linoleum",0);
            look.terrazzo=Ground("Octagonal inlay",1);
            look.tile=Ground("Sea glass",2);
            look.cement=Ground("Scored cement",3);

            const string shadePath=Root+"Footprints.mat";
            look.shade=AssetDatabase.LoadAssetAtPath<Material>(shadePath);
            if (!look.shade)
            {
                look.shade=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root+"FurnitureOcclusion.shader"));
                AssetDatabase.CreateAsset(look.shade,shadePath);
            }
            var grain=Texture("Fine scratches",(u,v,n) =>
            {
                float g=.37f+.16f*PerlinNoise(u*8,v*136)+.11f*n;
                g+=SmoothStep(0,1,(PerlinNoise(u*12,v*46)-.76f)*8)*.16f;
                return new Color(g,g,g,1);
            });
            Material Refinish(string original,string name,string color) =>
                Surface(name,grain,Dye(color),.32f,AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/"+original+".mat"));
            look.walnut=Refinish("Art/Environment/Childhood/Materials/Household","Polished walnut","FFE4CD");
            look.ash=Refinish("Floors/ChildhoodII/RoomSurfaces/Washed ash veneer","Flaking veneer","D3C5AE");

            Color[] pigments={Dye("281D1B"),Dye("754332"),Dye("B17B3D"),Dye("E9CA8B"),
                Dye("A62D27"),Dye("C9A97D"),Dye("314554"),Dye("9AAB9C")};
            look.ornaments=Surface("Old brass",Texture("Enamel",(u,v,n)=>
                pigments[FloorToInt(u*8)]*(.77f+.19f*n+.12f*PerlinNoise(81*u,81*v))),Color.white,.54f);
            var pair=new Ornament();
            pair.Portrait(new Vector3(-.36f,0f),1.12f);
            pair.Portrait(new Vector3(.38f,-.2f),.84f);
            var portraits=pair.Save("Two strangers");
            var mobile=new Ornament(); mobile.Mobile();
            var stars=mobile.Save("Tin stars");
            var wires=new Ornament(); wires.Wiring();
            var cable=wires.Save("Porcelain pull switch");
            var rail=new Ornament();
            rail.Rod(new(-.5f,0),new(.5f,0),.059f,1);
            rail.Rod(new(-.5f,-.063f),new(.5f,-.063f),.018f,2);
            look.cornice=rail.Save("Picture rail");
            var pulls=new Ornament();
            pulls.Handle(-.074f,.016f); pulls.Handle(.074f,.016f);
            look.pulls=pulls.Save("Escutcheons");
            var handles=new Ornament();
            foreach (float y in new[]{.24f,0f,-.24f}) {handles.Handle(-.22f,y);handles.Handle(.22f,y);}
            look.drawers=handles.Save("Brass drop handles");

            Material Paper(string name,string shade,int print) =>
                Surface(name,Texture(name,(u,v,n)=>Print(u,v,n,print)),Dye(shade),.11f);
            var rose=Paper("Briar rose","CE9E87",0);
            var sage=Paper("Thistle","94AE91",0);
            var iris=Paper("Iris","9396AD",2);
            var stripe=Paper("Stripped silk","A5937D",3);
            var honey=Paper("Honeycomb","D2B888",1);
            var silver=Paper("Silver stars","8CABB1",1);
            var blue=Paper("Reservoir","6A8B92",3);
            Texture2D panes=Window("Night window",0), bars=Window("Landing grille",1),
                crack=Window("Light through door",2), shutters=Window("Broken shutters",3),
                blinds=AssetDatabase.LoadAssetAtPath<Texture2D>(Dinner+"Transom.png");
            var list=new List<ApartmentLook.Scheme>();
            void Group(Material paper, Mesh accent, Texture2D mask,string key,string lamp,
                float power,params string[] rooms)
            {
                for (int i=0;i<rooms.Length;i++)
                {
                    bool bedroom=rooms[i]=="bedroom";
                    float sign=i%2==0 ? -1 : 1;
                    list.Add(new ApartmentLook.Scheme {
                        room=rooms[i], paper=paper, hanging=accent, window=mask,
                        daylight=Dye(key), lamp=Dye(lamp), exposure=power,
                        source=bedroom ? new Vector3(6.6f,2.38f,-1.69f) : new Vector3(8.15f*sign,6.6f,4.6f-(i%3)*1.8f),
                        focus=new Vector2(sign*(i%3-1)*1.55f,-1.32f+.68f*(i%4))
                    });
                }
            }
            Group(rose,portraits,panes,"94D2FF","FFD096",.95f,"bedroom","living-set","living-after","sonya-window");
            Group(honey,portraits,bars,"A9CDE3","FFB55C",1.04f,"hall-clock","hall-shoes","exchange","keepsake-room");
            Group(sage,stars,panes,"9DE7E5","FFBA76",1f,"playroom-truck","toys-corner","gift-room");
            Group(iris,stars,blinds,"9EBAFF","FF9C81",1.05f,"playroom-rabbit","mr-cuddles-arena","challenge-rehearsal");
            Group(stripe,cable,crack,"A5D5DA","FFC277",.93f,"storage-paper","storage-stacks","wardrobes","lost-corner");
            Group(rose,portraits,shutters,"B7CFFA","FF9665",.98f,"photo-event","photographs-wall","sonya-stacks");
            Group(silver,cable,shutters,"67DAFF","89AFD8",.89f,"televisions-single","televisions-twins","no-signal-arena");
            Group(blue,portraits,crack,"9FD3C9","F27C5F",.94f,"curse-faded-mirror","ch2-mirror-seam","ch2-other-me");
            Group(silver,portraits,bars,"8FD7EF","C79581",.95f,"ch2-double-bedroom","ch2-crooked-clockwall",
                "ch2-stretched-hall","ch2-folded-luggage","ch2-linen-canyon");
            Group(blue,cable,shutters,"72C6F8","82B6C5",.98f,"ch2-missing-water","ch2-television-tide",
                "ch2-static-archive","ch2-disconnected-room");
            Group(iris,stars,panes,"80B6F9","E79082",.94f,"ch2-nursery-after","ch2-nursery-stage",
                "ch2-unwound-toyroom","ch2-unclaimed-gifts","ch2-drawing-wall");
            Group(rose,portraits,crack,"FC8061","BF6C54",.91f,"ch2-negative-darkroom","ch2-faded-projection",
                "ch2-overgrown-frames","ch2-crooked-gallery");
            Group(stripe,cable,bars,"80DEDB","ED9952",1f,"ch2-sideways-kitchen","ch2-turning-table","ch2-supply-counter");
            Group(stripe,cable,crack,"9FC1F0","EDA06A",1f,"ch2-landing");
            Group(iris,stars,blinds,"8BBAF6","FF7B5F",1.04f,"ch2-empty-stage","ch2-puppet-master","ch2-uninvited");
            look.rooms=list.ToArray();
            InteriorFinishes.Bake();
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
        }
    }
}
