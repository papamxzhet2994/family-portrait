using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // Keep the Timeline targets. Only the opening wears the portrait mesh and finger rig.
    internal static class AlbumPortrait
    {
        const string Path="FamilyAlbumCut/Portrait/";

        internal static void Fit(Transform actor)
        {
            var legacy=actor.GetComponentInChildren<FamilyPortrait.Characters.AdamAppearance>(true);
            if(legacy)legacy.RetireHeadphones();
            var body=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Body");
            var fabric=body.sharedMaterial;
            var joints=body.bones.ToDictionary(b=>b.name);
            var model=Resources.Load<GameObject>(Path+"AdamPortrait");
            Transform Bind(Transform source)
            {
                if(joints.TryGetValue(source.name,out var target))return target;
                var parent=Bind(source.parent);
                target=new GameObject(source.name).transform;
                target.SetParent(parent,false);
                target.SetLocalPositionAndRotation(source.localPosition,source.localRotation);
                target.localScale=source.localScale;
                joints.Add(source.name,target);
                return target;
            }
            foreach(var part in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var r=part.name=="Body"?body:new GameObject(part.name).AddComponent<SkinnedMeshRenderer>();
                if(r!=body)r.transform.SetParent(body.transform.parent,false);
                r.transform.SetLocalPositionAndRotation(part.transform.localPosition,part.transform.localRotation);
                r.transform.localScale=part.transform.localScale;
                r.sharedMesh=part.sharedMesh;
                r.bones=part.bones.Select(Bind).ToArray();
                r.rootBone=joints["Pelvis"];
                r.updateWhenOffscreen=true;
                r.sharedMaterial=part.name.StartsWith("Worn tour")?fabric:part.sharedMaterial;
                if(part.name.StartsWith("Tongue"))
                    Tint(r,new(.26f,.11f,.115f),Texture2D.whiteTexture,.1f);
                if(part.name.StartsWith("Brow arcs"))
                    Tint(r,new(.16f,.095f,.061f),Resources.Load<Texture2D>(Path+"HairStrand"),.06f);
                if(part.name.StartsWith("Irises"))
                    Tint(r,new(.86f,.83f,.80f),Resources.Load<Texture2D>(Path+"AmberIris"),.32f);
                if(part.name=="Body"||part.name.StartsWith("Adam articulated"))
                    Tint(r,new Color(.84f,.79f,.79f));
            }
            foreach(var item in actor.GetComponentsInChildren<Transform>(true))
                if(item.name=="Neck_Headphones" || item.name=="Red wired headphones · worn" ||
                    item.name.StartsWith("Адам · поднимает наушники") || item.name.StartsWith("Адам · снимает наушники"))
                    foreach(var r in item.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
            Style(actor);
        }

        static void Tint(Renderer r,Color color,Texture map=null,float gloss=.24f)
        {
            var block=new MaterialPropertyBlock();
            block.SetColor("_BaseColor",color);
            if(map)block.SetTexture("_BaseMap",map);
            block.SetFloat("_Smoothness",gloss);
            r.SetPropertyBlock(block);
        }

        internal static Color Hair(Renderer part,bool sonya)
        {
            part.sharedMaterial=Resources.Load<Material>(Path+"CombedHair");
            float value=part.name switch
            {
                "Groom Roots"=>.74f,
                "Groom Shade"=>.8f,
                "Groom Sun"=>1.52f,
                _=>1f
            };
            var tint=sonya ? new Color(.173f,.086f,.056f) : new Color(.124f,.076f,.054f);
            return new Color(tint.r*value,tint.g*value,tint.b*value);
        }

        internal static void Style(Transform actor)
        {
            bool sonya=!actor.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Eyes Mount");
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(r.name.StartsWith("Groom "))
                {
                    var color=Hair(r,sonya);
                    Tint(r,color,null,.18f);
                }
                if(r.name.StartsWith("Wrist knit") || r.name=="Ribbed neckline")
                    Tint(r,new(.108f,.091f,.091f),Texture2D.whiteTexture,.1f);
                if(r.name.StartsWith("Wrist thread"))Tint(r,new(.48f,.093f,.053f),Texture2D.whiteTexture,.14f);
                if(r.name.StartsWith("Teeth"))Tint(r,new(.31f,.29f,.244f),Texture2D.whiteTexture,.1f);
                if(r.name.StartsWith("Antique gold"))Tint(r,new(.82f,.47f,.17f),Texture2D.whiteTexture,.52f);
                if(r.name.StartsWith("Fisherman"))Tint(r,new(.73f,1.36f,1.59f));
                if(r.name.StartsWith("Buttoned blouse"))Tint(r,new(.46f,.19f,.24f),Resources.Load<Texture2D>("FamilyAlbumCut/HeroProps/WoolGrain"));
            }
        }

        const float CupOffset=.117f;
        const string LeftFork="Left fork", RightFork="Right fork";

        internal static Transform Headset(AlbumRig actor,IntroAlbumHeroProps props)
        {
            var t=Object.Instantiate(Resources.Load<GameObject>(Path+"RedHeadset"),actor.Root,false).transform;
            t.name="Adam • red studio headphones";
            props.Style(t);
            // These joints are shared between shots. Keep each mesh in its exported
            // pose until all parts are parented to the hinges in StudioHeadset.py.
            Transform Pivot(Transform parent,string name,Vector3 position)
            {
                var p=new GameObject(name).transform;
                p.SetParent(parent,false);
                p.localPosition=position;
                return p;
            }
            var band=Pivot(t,"Band",Vector3.zero);
            var slides=Pivot(t,"Slides",Vector3.up*.063f);
            var left=Pivot(t,LeftFork,Vector3.left*CupOffset);
            var right=Pivot(t,RightFork,Vector3.right*CupOffset);
            var leftCapsule=Pivot(left,"Cup",Vector3.zero);
            var rightCapsule=Pivot(right,"Cup",Vector3.zero);
            foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var centre=t.InverseTransformPoint(r.transform.TransformPoint(r.localBounds.center));
                bool negative=centre.x<0;
                Transform joint=r.name.EndsWith("__Band") ? band :
                    r.name.EndsWith("__Slides") ? slides :
                    r.name.Contains("__Fork") ? (negative?left:right) :
                    (negative?leftCapsule:rightCapsule);
                r.transform.SetParent(joint,true);
            }
            return t;
        }

        internal static Transform Cup(Transform phones,int side)
            => phones.Find(side<0?LeftFork:RightFork).Find("Cup");

        internal static void Wear(Transform phones,AlbumRig a,float lift)
        {
            // Remove the small bone roll of this rig. The collar moves with the
            // chest, while the ear line follows the full pitch, yaw and roll.
            var chest=a.Chest.rotation*Quaternion.Euler(-1.86f,-.96f,-.96f);
            var face=a.Head.rotation*Quaternion.Euler(-3.59f,.59f,.59f);
            var neck=a.Head.parent.position+chest*new Vector3(0,-.024f,.089f);
            var ear=a.Head.position+face*new Vector3(.002f,.095f,.025f);
            float transit=Mathf.Sin(Mathf.PI*lift);
            var rotation=Quaternion.Slerp(chest,face,lift)*Quaternion.Euler(-65*(1-lift*lift),0,0);
            phones.SetPositionAndRotation(Vector3.Lerp(neck,ear,lift),rotation);

            // The rails extend over the nape, then retract as the pads seal.
            float travel=.049f*(1-lift)+.034f*transit;
            float spread=1+.14f*transit;
            var band=phones.Find("Band");
            band.localPosition=Vector3.up*travel;
            band.localScale=new Vector3(spread,1,1);
            phones.Find("Slides").localScale=new Vector3(spread,1+travel/.017f,1);
            float swivel=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.72f,lift));
            for(int side=-1;side<=1;side+=2)
            {
                var pivot=phones.Find(side<0?LeftFork:RightFork);
                pivot.localPosition=Vector3.right*(side*CupOffset*spread);
                pivot.localRotation=Quaternion.Euler(0,-side*68*swivel,0);
                pivot.Find("Cup").localRotation=Quaternion.Euler(0,0,-side*21*swivel);
            }
        }
    }
}
