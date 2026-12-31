using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Cinematics
{
    // Only one adult Adam is on screen at a time. Share a single GPU copy of
    // his atlas between dinner, the hall and the bedroom for the life of this cut.
    internal sealed class AlbumGazeAtlas
    {
        static readonly int Look = Shader.PropertyToID("_Look");
        Material material;
        readonly Dictionary<Texture,RenderTexture> irises=new();
        RenderTexture atlas, eyes;
        Vector2 previous = new(100,100);
        internal AlbumGazeAtlas()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            var shader=Resources.Load<Shader>("FamilyAlbumCut/Portrait/Eyelids/AdamGaze");
            if(shader && shader.isSupported)material=new Material(shader);
        }

        internal void PrepareEyes(Transform root)
        {
            if(!material)return;
            foreach(var part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!part.name.StartsWith("Irises and sclera"))continue;
                Texture source=part.sharedMaterial.GetTexture("_BaseMap");
                if(!source)continue;
                if(!irises.TryGetValue(source,out var texture))
                {
                    var target=RenderTexture.active;
                    texture=Target(512,512,"Album iris");
                    Graphics.Blit(source,texture,material,1);
                    texture.GenerateMips();
                    RenderTexture.active=target;
                    irises.Add(source,texture);
                }
                var block=new MaterialPropertyBlock();
                part.GetPropertyBlock(block);
                block.SetTexture("_BaseMap",texture);
                block.SetFloat("_Smoothness",.34f);
                if(part.sharedMaterial.name=="SonyaMH_Eyes")
                    block.SetColor("_BaseColor",new Color(1.38f,1.36f,1.32f));
                part.SetPropertyBlock(block);
            }
        }

        internal Texture Sample(Texture source, Vector2 direction)
        {
            if (!material || !source || source.width != 2048 || source.height != 2048 ||
                (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic)==0)
                return source;
            if (!atlas)
            {
                atlas = Target(2048,2048,"Adam gaze");
                eyes = Target(256,128,"Adam eye detail");
            }
            var target = RenderTexture.active;
            if (!atlas.IsCreated() || !eyes.IsCreated())
            {
                Graphics.Blit(source,atlas);
                atlas.GenerateMips();
                previous = new Vector2(100,100);
            }
            direction = new Vector2(Mathf.Round(direction.x*64),Mathf.Round(direction.y*64))/64;
            if (previous != direction)
            {
                material.SetVector(Look,new Vector4(direction.x,direction.y,0,0));
                Graphics.Blit(source,eyes,material,0);
                eyes.GenerateMips();
                for (int level=0; level<5; level++)
                    Graphics.CopyTexture(eyes,0,level,0,0,256>>level,128>>level,atlas,0,level,1792>>level,1344>>level);
                previous = direction;
            }
            RenderTexture.active = target;
            return atlas;
        }

        static RenderTexture Target(int width,int height,string name) =>
            new(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
            {
                name=name, useMipMap=true, autoGenerateMips=false, filterMode=FilterMode.Trilinear
            };

        internal void Dispose()
        {
            if (material) Object.Destroy(material);
            foreach(var texture in irises.Values)
            {
                texture.Release();
                Object.Destroy(texture);
            }
            irises.Clear();
            if (eyes) { eyes.Release(); Object.Destroy(eyes); }
            if (atlas) { atlas.Release(); Object.Destroy(atlas); }
        }
    }
}
