using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // Film-only close-up assets. Neither the gameplay prefabs nor the existing
    // Unity opening assets are overriden by these instances.
    internal sealed class IntroAlbumHeroProps : IDisposable
    {
        private const string Path="FamilyAlbumCut/HeroProps/";
        private readonly Transform stage;
        private readonly Dictionary<string,Material> materials=new(StringComparer.Ordinal);
        private readonly HashSet<Transform> styled=new();
        public Transform Key {get; private set;}
        public Transform Grip {get; private set;}
        private readonly List<(SkinnedMeshRenderer part,int reach,int pressure,int thumb,int index)> gripDigits=new();
        public int ModelCount {get; private set;}

        public IntroAlbumHeroProps(Transform stage) { this.stage=stage; }

        public Transform Spawn(string title,Transform root=null)
        {
            var asset=Resources.Load<GameObject>(Path+title);
            if(!asset) throw new InvalidOperationException("Missing Blender close-up asset: "+title);
            var view=Object.Instantiate(asset,root?root:stage,false).transform;
            view.name="Album hero / "+title;
            Style(view);
            ModelCount++;
            return view;
        }

        public void AddBinding(Transform authoringTree)
        {
            Transform album=null;
            foreach(var t in authoringTree.GetComponentsInChildren<Transform>(true))
                if(t.name=="Old brown family album") {album=t;break;}
            if(!album) throw new InvalidOperationException("The authored album holograph has no page rig.");
            foreach(Transform t in album)
                if(t.name=="Rear binding" || t.name=="Rounded spine" || t.name=="Spine stitch")
                    t.gameObject.SetActive(false);
            var binding=Spawn("AlbumBinding",album);
            binding.localRotation=Quaternion.Euler(-90,0,0);
            var cover=album.Find("Hinged cover and leaves");
            foreach(var r in binding.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.name.StartsWith("Leather__"))r.enabled=false;
                else if(album.InverseTransformPoint(r.bounds.center).x>.006f)
                    r.transform.SetParent(cover,true);
            }
        }

        internal static Transform ArticulateLever(Transform plate,string name,bool mirrored=false)
        {
            var pivot=new GameObject(name).transform;
            pivot.SetParent(plate,false);
            pivot.position=plate.position+Vector3.up*.03f;
            foreach(var r in plate.GetComponentsInChildren<Renderer>(true))
                if(r.name.Contains("arcing") || r.name.Contains("ribbing"))
                    r.transform.SetParent(pivot,true);
            // Mirror just the lever and grip detail, not the escutcheon or keyhole.
            if(mirrored)pivot.localScale=new Vector3(-1,1,1);
            return pivot;
        }

        public void AddDoorInsert()
        {
            Key=Spawn("DoorKey");
            Grip=Spawn("KeyHand");
            foreach(var part in Grip.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh=part.sharedMesh;
                gripDigits.Add((part,mesh.GetBlendShapeIndex("Reach"),mesh.GetBlendShapeIndex("Pressure"),
                    mesh.GetBlendShapeIndex("ThumbOff"),mesh.GetBlendShapeIndex("IndexOff")));
            }
            Key.gameObject.SetActive(false);
            Grip.gameObject.SetActive(false);
        }

        public void PoseGrip(float reach,float pressure,float thumb,float index)
        {
            foreach(var digit in gripDigits)
            {
                if(digit.reach>=0)digit.part.SetBlendShapeWeight(digit.reach,100f*reach);
                if(digit.pressure>=0)digit.part.SetBlendShapeWeight(digit.pressure,100f*pressure);
                if(digit.thumb>=0)digit.part.SetBlendShapeWeight(digit.thumb,100f*thumb);
                if(digit.index>=0)digit.part.SetBlendShapeWeight(digit.index,100f*index);
            }
        }

        public void Style(Transform asset)
        {
            if(!asset || !styled.Add(asset))return;
            foreach(var r in asset.GetComponentsInChildren<Renderer>(true))
            {
                string n=r.name;
                int index=n.IndexOf("__",StringComparison.Ordinal);
                if(index<0)continue;
                if(n.StartsWith("Crystal__",StringComparison.Ordinal))
                {
                    var glass=GameObject.Find("Faceted glass");
                    if(glass)r.sharedMaterial=glass.GetComponent<Renderer>().sharedMaterial;
                }
                else r.sharedMaterial=MaterialFor(n.Substring(0,index));
            }
        }

        private Material MaterialFor(string key)
        {
            if(materials.TryGetValue(key,out var existing)) return existing;
            var (color,roughness,metal,grain) = key switch
            {
                "Oak"=>("#A0724D",.56f,.0f,"DoorOak"),
                "Blackened"=>("#46362F",.44f,.56f,"MetalPatina"),
                "Garnet"=>("#D6232C",.37f,.13f,"CellCaseGrain"),
                "Enamel"=>("#FF6348",.29f,.22f,"CellCaseGrain"),
                "Cushion"=>("#241C24",.77f,0f,"LeatherGrain"),
                "Hinge"=>("#B5A69B",.34f,.67f,"MetalPatina"),
                "Tea"=>("#AD5927",.19f,.04f,"CellCaseGrain"),
                "Case"=>("#34353B",.60f,.05f,"CellCaseGrain"),
                "Rim"=>("#656C76",.33f,.49f,"MetalPatina"),
                "Glass"=>("#20313E",.20f,.14f,"CellCaseGrain"),
                "Leather"=>("#664638",.78f,.01f,"LeatherGrain"),
                "Canvas"=>("#A3493A",.86f,0f,"WoolGrain"),
                "Webbing"=>("#374758",.82f,0f,"WoolGrain"),
                "Piping"=>("#452823",.64f,0f,"LeatherGrain"),
                "Stitch"=>("#D5B676",.86f,0f,"WoolGrain"),
                "Patch"=>("#286377",.83f,0f,"WoolGrain"),
                "Edge"=>("#775138",.65f,.03f,"LeatherGrain"),
                "Paper"=>("#C3AB82",.90f,0f,"WoolGrain"),
                "Brass"=>("#AE915D",.36f,.59f,"MetalPatina"),
                "BrassDark"=>("#715941",.43f,.57f,"MetalPatina"),
                "Steel"=>("#989293",.31f,.68f,"MetalPatina"),
                "Skin"=>("#FFFAF8",.61f,0f,"ElenaHand"),
                "Nail"=>("#DB9C91",.33f,0f,"SkinGrain"),
                "Bordeaux"=>("#762F3D",.84f,0f,"WoolGrain"),
                "Seam"=>("#A85461",.74f,0f,"WoolGrain"),
                "Horn"=>("#4C2020",.33f,.12f,"MetalPatina"),
                "Cloth"=>("#4E4651",.85f,0f,"WoolGrain"),
                "Ink"=>("#494152",.84f,0f,"WoolGrain"),
                "Diode"=>("#586064",.32f,.22f,"CellCaseGrain"),
                _=>("#282322",.71f,0f,"MetalPatina"),
            };
            ColorUtility.TryParseHtmlString(color,out var tint);
            var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
            var m=new Material(shader){name="Album contact material / "+key,color=tint};
            var tex=Resources.Load<Texture2D>(Path+grain);
            if(tex)m.mainTexture=tex;
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",1f-roughness);
            materials.Add(key,m);
            return m;
        }

        public void Dispose()
        {
            foreach(var m in materials.Values) if(m) Object.Destroy(m);
            materials.Clear();
        }
    }
}
