using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FamilyPortrait.Cinematics
{
    // One projector follows the active set. The bedroom is already in the additive gameplay scene.
    internal sealed class AlbumEvening
    {
        private enum Set { None, Supper, Landing, Bedroom, Memory, Threshold }
        private readonly ApartmentLook library;
        private readonly RoomLightRig projection;
        private readonly Volume grade;
        private readonly Texture2D window, grille, blinds;
        private RoomLightRig bedroom;
        private Set active;
        private Volume bedroomGrade;

        private readonly IntroAlbumDinnerProps dinner;
        private readonly Light candle, faces;
        private readonly Light edge, accent;

        // Only affect the film's private lights. The additive bedroom also owns its gameplay lights.
        private static void ShapePractical(Light bulb)
        {
            switch (bulb.name)
            {
                case "Lamp key":
                    bulb.color = new Color(1f,.57f,.23f);
                    bulb.intensity = 1.38f;
                    bulb.range = 2.45f;
                    break;
                case "Film finish | sideboard practical":
                    bulb.intensity = .75f;
                    bulb.color = new Color(1f,.62f,.34f);
                    break;
                case "Photo wall bounce":
                case "Warm floor bounce":
                case "Soft bounce above the table":
                case "Table lamp | soft face bounce":
                    bulb.intensity *= .21f;
                    break;
                case "Bedroom | bedside shade spill":
                    bulb.intensity = .71f;
                    bulb.color = new Color(1f,.50f,.20f);
                    break;
                case "Hall | amber pool":
                    bulb.color = new Color(1f,.52f,.19f);
                    break;
                case "Dining window | sky softbox":
                case "Dining window | far rim":
                case "Bedroom | blue hour":
                    bulb.color = new Color(.29f,.59f,1f);
                    break;
            }
        }

        private static Light Spot(Transform owner, string name)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(owner, false);
            light.type = LightType.Spot;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void Aim(Light light, Vector3 origin, Vector3 focus, Color color, float power, float cone)
        {
            light.transform.SetLocalPositionAndRotation(origin,Quaternion.LookRotation(focus-origin));
            light.range = (focus-origin).magnitude + 2.5f;
            light.spotAngle = cone;
            light.innerSpotAngle = .43f * cone;
            light.intensity = power;
            light.color = color;
            light.enabled = true;
        }

        private void DinnerLight()
        {
            // The Timeline rewrites these channels before the album shot is staged.
            float heat=dinner.Brightness;
            Vector3 first=dinner.Flame(0), second=dinner.Flame(1);
            Vector3 centre=(first+second)*.5f;
            if (candle)
            {
                candle.transform.position=centre+new Vector3(0,.042f,-.127f);
                candle.color = new Color(1f,.68f,.39f);
                candle.range=1.28f;
                candle.intensity=.101f*heat;
            }
            if (faces)
            {
                faces.color = new Color(1f,.74f,.52f);
                faces.intensity = 1.86f;
            }
            accent.transform.position=centre+Vector3.up*.034f;
            accent.intensity = 1.87f * (.47f+.53f*heat);
            projection.Candlelight(first,second,.48f*heat);
        }

        internal AlbumEvening(ApartmentLook library, Transform owner, Transform[] nodes, IntroAlbumDinnerProps dinner)
        {
            this.dinner = dinner;
            this.library = library;
            projection = Object.Instantiate(library.rig, owner, false);
            grade = projection.GetComponent<Volume>();
            edge = Spot(projection.transform, "Blue window rim");
            accent = Spot(projection.transform, "Reflected light");
            // Grade a private profile. Preserve the film camera's animated depth of field.
            if (grade.profile.TryGet(out ColorAdjustments color))
            {
                color.postExposure.Override(-.85f);
                color.contrast.Override(19);
                color.saturation.Override(-13);
            }
            if (grade.profile.TryGet(out Vignette vignette)) vignette.intensity.Override(.37f);
            if (grade.profile.TryGet(out SplitToning split))
            {
                split.shadows.Override(new Color(.29f,.48f,.63f));
                split.highlights.Override(new Color(.71f,.52f,.34f));
                split.balance.Override(-8f);
            }
            if (grade.profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(.91f);
                bloom.scatter.Override(.73f);
                bloom.intensity.Override(.48f);
            }
            projection.gameObject.SetActive(false);
            ApartmentLook.Scheme Pick(string id) => System.Array.Find(library.rooms, item => item.room == id);
            var dining = Pick("playroom-truck");
            var hall = Pick("hall-clock");
            window = dining.window;
            grille = hall.window;
            blinds = Pick("playroom-rabbit").window;

            // These wall panels belong to the film scene only. Keep the existing frames and trim.
            var block = new MaterialPropertyBlock();
            foreach (Transform node in nodes)
            {
                if (node.TryGetComponent(out Light bulb))
                {
                    if (node.name == "Candle light") candle = bulb;
                    if (node.name == "Faces · warm bounce") faces = bulb;
                    ShapePractical(bulb);
                }
                if (!node.TryGetComponent(out MeshRenderer surface) || !surface.sharedMaterial) continue;
                string material = surface.sharedMaterial.name;
                bool floor = material == "Film burnished stone-print linoleum";
                bool wallpaper = material == "Film Printed Wall";
                if (!floor && !wallpaper && material != "Ecru corridor paint") continue;
                Vector3 size = surface.bounds.size;
                float width = Mathf.Max(size.x,size.z);
                float height = floor ? Mathf.Min(size.x,size.z) : size.y;
                float scale = floor ? .5f : .94f;
                surface.sharedMaterial = floor ? library.linoleum : wallpaper ? dining.paper : hall.paper;
                surface.GetPropertyBlock(block);
                if (!floor)
                    block.SetColor("_BaseColor", wallpaper ? new Color(.40f,.48f,.415f) : new Color(.56f,.49f,.41f));
                block.SetVector("_BaseMap_ST",new Vector4(width*scale,height*scale,0,0));
                surface.SetPropertyBlock(block);
            }
        }

        internal void Sample(float clock, int memory, ChildhoodArrival arrival)
        {
            Set next = clock >= AlbumStory.CorridorReveal ? Set.Threshold :
                memory != 0 ? Set.Memory : clock < AlbumStory.Hall ? Set.Supper :
                clock < AlbumStory.Room ? Set.Landing : Set.Bedroom;
            if (next != active)
            {
                active = next;
                projection.Candlelight(Vector3.zero,Vector3.zero,0);
                projection.gameObject.SetActive(false);
                if (bedroom) bedroom.gameObject.SetActive(false);
                switch (next)
                {
                    case Set.Supper:
                        Stage(new(0,0,0), new(9.4f,3.2f,7.2f),
                            new(-3.86f,2.65f,.45f), new(.54f,1.35f,3.36f),
                            new(.35f,.70f,1f), blinds, 96f, 53f, .86f);
                        Aim(edge,new(-2.66f,2.32f,2.94f),new(.04f,1.15f,1.58f), new(.28f,.61f,1f),23,72);
                        Aim(accent,new(.86f,1.24f,.75f),new(.94f,1.36f,1.83f), new(1f,.60f,.29f),2.26f,105);
                        break;
                    case Set.Memory:
                        Stage(new(118,1,-96), new(4.6f,2.65f,4.6f),
                            new(-1.78f,2.22f,-1.34f), new(-.46f,.64f,.18f),
                            new(.27f,.64f,.95f), window, 10.1f, 65f, .87f);
                        Aim(edge,new(.72f,1.82f,.95f),new(-.78f,.82f,.09f),new(1f,.42f,.16f),7f,75f);
                        break;
                    case Set.Landing:
                        Stage(new(6.42f,0,0), new(5.8f,3.2f,2.58f),
                            new(1.7f,2.41f,-.79f), new(-.98f,.7f,.28f),
                            new(1f,.54f,.19f), grille, 32f, 70f, .85f);
                        Aim(edge,new(-1.88f,2.36f,-.41f),new(.8f,1.39f,0),new(.22f,.62f,1f),16f,51f);
                        break;
                    case Set.Bedroom:
                        Stage(new(10.63f,0,0),new(4.8f,3.2f,4.8f),
                            new(2.07f,2.47f,.23f), new(.52f,1.23f,-2.14f),
                            new(.28f,.62f,1f), blinds, 34f, 62f, .84f);
                        Aim(edge,new(1.83f,1.96f,-1.99f),new(.49f,1.25f,-1.04f),new(.23f,.58f,1f),9.2f,75f);
                        Aim(accent,new(-1.26f,1.78f,-.43f),new(.33f,1.31f,-1.22f),new(1f,.43f,.16f),4.8f,76f);
                        break;
                    case Set.Threshold:
                        bedroom = arrival.LightAlbumBedroom(library);
                        bedroomGrade = bedroom.GetComponent<Volume>();
                        break;
                }
            }
            if (next == Set.Supper) DinnerLight();
            if (next == Set.Threshold)
            {
                bedroomGrade.weight = Mathf.SmoothStep(.53f,1f,Mathf.InverseLerp(401.62f,404.63f,clock));
                bedroom.FilmTime(clock);
            }
            else projection.FilmTime(clock);
        }

        private void Stage(Vector3 center, Vector3 size, Vector3 source, Vector3 focus, Color color,
            Texture2D cookie, float intensity, float cone, float mix)
        {
            projection.transform.SetPositionAndRotation(center,Quaternion.identity);
            projection.StageProjection(size, source, focus, color, cookie, intensity, cone);
            grade.weight = mix;
            projection.gameObject.SetActive(true);
        }

        internal void Finish()
        {
            if (projection) projection.gameObject.SetActive(false);
            if (bedroomGrade) bedroomGrade.weight = 1;
            if (bedroom) bedroom.FilmTime(-1);
        }
    }
}
