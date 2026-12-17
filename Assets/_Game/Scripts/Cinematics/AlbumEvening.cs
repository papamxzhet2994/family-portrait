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

        internal AlbumEvening(ApartmentLook library, Transform owner, Transform[] nodes)
        {
            this.library = library;
            projection = Object.Instantiate(library.rig, owner, false);
            grade = projection.GetComponent<Volume>();
            // Grade a private profile. Preserve the film camera's animated depth of field.
            if (grade.profile.TryGet(out ColorAdjustments color))
            {
                color.postExposure.Override(-.68f);
                color.contrast.Override(21);
                color.saturation.Override(-21);
            }
            if (grade.profile.TryGet(out Vignette vignette)) vignette.intensity.Override(.37f);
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
                projection.gameObject.SetActive(false);
                if (bedroom) bedroom.gameObject.SetActive(false);
                switch (next)
                {
                    case Set.Supper:
                        Stage(new(0,0,0), new(9.4f,3.2f,7.2f),
                            new(-3.52f,2.52f,2.89f), new(.47f,1.14f,1.16f),
                            new(.50f,.77f,1f), blinds, 18f, 62f, .60f);
                        break;
                    case Set.Memory:
                        Stage(new(118,1,-96), new(4.6f,2.65f,4.6f),
                            new(-1.78f,2.22f,-1.34f), new(-.46f,.64f,.18f),
                            new(.49f,.69f,1f), window, 4.1f, 68f, .56f);
                        break;
                    case Set.Landing:
                        Stage(new(6.42f,0,0), new(5.8f,3.2f,2.58f),
                            new(1.7f,2.41f,-.79f), new(-.98f,.7f,.28f),
                            new(1f,.66f,.32f), grille, 7f, 70f, .56f);
                        break;
                    case Set.Bedroom:
                        Stage(new(10.63f,0,0),new(4.8f,3.2f,4.8f),
                            new(2.07f,2.47f,-.46f), new(.13f,.64f,-1.34f),
                            new(.46f,.68f,1f), window, 4.4f, 66f, .62f);
                        break;
                    case Set.Threshold:
                        bedroom = arrival.LightAlbumBedroom(library);
                        bedroomGrade = bedroom.GetComponent<Volume>();
                        break;
                }
            }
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
