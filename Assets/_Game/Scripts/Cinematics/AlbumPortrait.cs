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

        internal static void Style(Transform actor)
        {
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(r.name.StartsWith("Chestnut"))
                {
                    Color tint=r.name switch
                    {
                        "Chestnut roots"=>new(.072f,.042f,.037f),
                        "Chestnut shadow"=>new(.112f,.065f,.052f),
                        "Chestnut light"=>new(.248f,.152f,.111f),
                        _=>new(.169f,.099f,.068f)
                    };
                    Tint(r,tint,Resources.Load<Texture2D>("FamilyAlbumCut/HeroProps/WoolGrain"),.16f);
                }
                if(r.name.StartsWith("Wrist knit") || r.name=="Ribbed neckline")
                    Tint(r,new(.108f,.091f,.091f),Texture2D.whiteTexture,.1f);
                if(r.name.StartsWith("Wrist thread"))Tint(r,new(.48f,.093f,.053f),Texture2D.whiteTexture,.14f);
                if(r.name.StartsWith("Irises"))Tint(r,new(.81f,.79f,.76f),null,.35f);
                if(r.name.StartsWith("Teeth"))Tint(r,new(.62f,.60f,.53f));
                if(r.name.StartsWith("Antique gold"))Tint(r,new(.82f,.47f,.17f),Texture2D.whiteTexture,.52f);
                if(r.name.StartsWith("Fisherman"))Tint(r,new(.73f,1.36f,1.59f));
                if(r.name.StartsWith("Buttoned blouse"))Tint(r,new(.46f,.19f,.24f),Resources.Load<Texture2D>("FamilyAlbumCut/HeroProps/WoolGrain"));
            }
        }

        internal static Transform Headset(AlbumRig actor,IntroAlbumHeroProps props)
        {
            var t=Object.Instantiate(Resources.Load<GameObject>(Path+"RedHeadset"),actor.Root,false).transform;
            t.name="Adam • red studio headphones";
            props.Style(t);
            return t;
        }

        internal static Vector3 Wear(Transform phones,AlbumRig a,float lift)
        {
            var rest=Quaternion.LookRotation(a.Front,Vector3.up)*Quaternion.Euler(-90,0,0);
            var ear=a.Head.position+a.Head.up*.054f+a.Head.forward*.044f;
            var neck=a.Shoulder+Vector3.up*.014f+a.Front*.123f;
            var centre=Vector3.Lerp(neck,ear,lift)+a.Front*(.071f*Mathf.Sin(Mathf.PI*lift));
            var face=Quaternion.LookRotation(a.Front,Vector3.up);
            phones.SetPositionAndRotation(centre,Quaternion.Slerp(rest,face,lift));
            return centre;
        }
    }
}
