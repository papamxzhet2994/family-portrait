using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace FamilyPortrait
{
    /// <summary>A small, noninteractive soundstage shared by found scenes and archive replay.
    /// No room objects, global lighting, player cameras, listeners or source assets are edited.</summary>
    internal sealed class ChildhoodIIStoryVisual : IDisposable
    {
        private const int StageLayer = 30;
        // Outside the gameplay cameras, lights, physics and normal room generation.
        private static readonly Vector3 Studio = new Vector3(0, -2048, 0);
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture target;
        private readonly List<Object> owned = new();
        private readonly string medium;
        private readonly Shader unlit;
        private readonly Material ink, dark, oak, shade, chalk, warm, paper, wall, floor, red, blue;
        private Transform moving, shutter, lift, extra, print;
        private Transform[] frames = Array.Empty<Transform>();
        private Actor adam, sonya, elena, viktor;
        private bool hasPhoto, disposed;
        private Vector3 eye = new Vector3(.35f, 1.65f, -5f);
        private Vector3 focus = new Vector3(0f, 1.14f, 0f);
        private float height = 1.42f;
        private int composedBeat = -1;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private float previousSize;

        internal Texture Texture => target;

        internal ChildhoodIIStoryVisual(string medium)
        {
            this.medium = medium;
            root = new GameObject("CHILDHOOD II — memory set");
            root.hideFlags = HideFlags.DontSave;
            root.transform.position = Studio;
            root.SetActive(false);

            try
            {
                target = new RenderTexture(768, 432, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Childhood II story frame", antiAliasing = 1, useMipMap = false,
                    filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
                };
                var mount = Node("Memory camera", root.transform, eye);
                camera = mount.gameObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.034f, .039f, .050f);
                camera.orthographic = true;
                camera.aspect = 768f / 432f;
                camera.nearClipPlane = .03f;
                camera.farClipPlane = 18f;
                camera.cullingMask = unchecked(1 << StageLayer);
                camera.targetTexture = target;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.depth = -100f;
                camera.useOcclusionCulling = false;
                var options = camera.GetUniversalAdditionalCameraData();
                options.renderPostProcessing = false;
                options.renderShadows = false;
                options.volumeLayerMask = 0;

                unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                ink = Pigment(0x302a31); dark = Pigment(0x262933); oak = Pigment(0x835044);
                shade = Pigment(0x403640); chalk = Pigment(0xeecc98); warm = Pigment(0xad714b);
                paper = Pigment(0xdac59c, Grain()); wall = Pigment(0x5d6869, Grain());
                floor = Pigment(0x464451); red = Pigment(0xb64345); blue = Pigment(0x426577);

                switch (medium)
                {
                    case "Door": Door(); break;
                    case "Room": EmptyRoom(); break;
                    case "Tape": Tape(); break;
                    case "Drawing": Drawing(false); break;
                    case "Object": Headphones(); break;
                    case "Document": Document(); break;
                    case "Photo": Photo(); break;
                    case "Scene": Landing(); break;
                    case "Threshold": Threshold(); break;
                    case "Epilogue": Drawing(true); break;
                    default: EmptyRoom(); break;
                }

                Show(0, 0f);
                root.SetActive(true);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Show(int beat, float elapsed)
        {
            if (disposed || root == null) return;
            beat = Mathf.Max(0, beat);
            float t = Mathf.Max(0, elapsed);
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * .85f));
            var pos = eye;
            var at = focus;
            float size = height;

            switch (medium)
            {
                case "Door":
                    pos += new Vector3(-.12f * beat - .05f * eased, -.045f * beat, 0f);
                    if (moving != null) moving.localPosition = new Vector3(Mathf.Lerp(-.45f, .42f, Mathf.PingPong(beat * .37f + t * .14f, 1f)), .036f, .17f);
                    if (extra != null) extra.localPosition = new Vector3(Mathf.Lerp(.48f, -.34f, Mathf.PingPong(.48f + beat * .27f + t * .11f, 1f)), .035f, .15f);
                    if (shutter != null) shutter.localScale = new Vector3(1.42f, beat > 2 ? Mathf.Lerp(.11f, .021f, eased) : .11f, .08f);
                    adam?.Pose(0f, -4f - beat * 3f, 5f, t, false);
                    break;
                case "Room":
                    pos.x -= .12f * beat + eased * .055f;
                    at.x = Mathf.Lerp(.08f, .58f, (beat + eased) / 4f);
                    if (moving != null)
                    {
                        moving.gameObject.SetActive(beat == 1 || beat == 2);
                        moving.localScale = Vector3.one * (beat == 1 ? Mathf.Lerp(.94f, 1f, eased) : 1f);
                    }
                    if (extra != null) extra.gameObject.SetActive(beat > 0);
                    elena?.Pose(0f, 10f, 5f, t, beat == 1 || beat == 3);
                    break;
                case "Tape":
                    if (moving != null) moving.localRotation = Quaternion.Euler(0, 0, (beat * 2.5f + t) * 145f);
                    if (extra != null) extra.localRotation = Quaternion.Euler(0, 0, -(beat * 2.5f + t) * 176f);
                    at.x = Mathf.Lerp(-.2f, .45f, (beat + eased) / 4f);
                    size -= .075f * beat;
                    break;
                case "Drawing":
                case "Epilogue":
                    if (lift != null) lift.localRotation = Quaternion.Euler(10f - 10f * eased, 4f * Mathf.Cos(t * .7f + beat), -4f + 2f * beat);
                    for (int i = 0; i < frames.Length; i++)
                    {
                        bool visible = beat >= i;
                        frames[i].gameObject.SetActive(visible);
                        frames[i].localScale = visible && i == beat ? Vector3.one * Mathf.Lerp(.86f, 1f, eased) : Vector3.one;
                    }
                    size -= .06f * (beat + eased);
                    break;
                case "Object":
                    if (moving != null) moving.localRotation = Quaternion.Euler(8f, -18f + 13f * (beat + eased), -6f);
                    if (extra != null) extra.localRotation = Quaternion.Euler(0f, 0f, -15f * eased * (beat == 0 ? 1f : .3f));
                    at.x = beat >= 2 ? .22f : -.16f;
                    size -= .08f * (beat + eased);
                    break;
                case "Document":
                    if (moving != null) moving.localRotation = Quaternion.Euler(0f, beat < 2 ? -8f + eased * 8f : 180f - 17f * (1f - eased), -6f);
                    if (extra != null) extra.gameObject.SetActive(beat >= 1);
                    pos.x += .13f * beat;
                    size -= .08f * beat;
                    break;
                case "Photo":
                    bool posed = beat == 0;
                    if (hasPhoto && print != null)
                    {
                        print.localPosition = new Vector3(0f, posed ? 0f : Mathf.Lerp(-.03f, -.04f, eased) * (1f - eased) - .56f * eased, .55f + eased * .02f);
                        print.gameObject.SetActive(posed || (beat == 1 && t < 1.15f));
                    }
                    adam?.Pose(-4f, beat >= 2 ? 18f : -8f, -4f, t, false);
                    sonya?.Pose(beat > 0 ? 8f : 0f, beat > 0 ? -23f : 11f, beat > 0 ? 14f : 0f, t, beat == 1);
                    elena?.Pose(beat > 1 ? -11f : -2f, 8f, 6f, t, beat == 2);
                    viktor?.Pose(7f, -12f, -4f, t, beat == 0);
                    if (moving != null) moving.localRotation = Quaternion.Euler(0f, 0f, beat > 1 ? -4f : -2f - 5f * eased);
                    break;
                case "Scene":
                    adam?.Pose(beat > 1 ? -9f : 6f, 20f, -10f, t, beat == 0 || beat == 2);
                    sonya?.Pose(beat > 1 ? 12f : 4f, -12f - beat * 5f, 6f, t, beat == 1 || beat == 3);
                    if (moving != null) moving.localPosition = new Vector3(0, beat > 0 ? .31f : Mathf.Lerp(.62f, .32f, eased), 0);
                    if (sonya != null)
                    {
                        sonya.Body.localRotation = Quaternion.Euler(0, 8f - 5f * (beat + eased), 0);
                        sonya.Settle(beat == 0 ? 0f : beat == 1 ? eased : 1f, .32f);
                    }
                    if (adam != null)
                    {
                        var origin = adam.Body.localPosition;
                        adam.Body.localPosition = new Vector3(-.66f + eased * .06f, origin.y, -.16f);
                        adam.Settle(beat < 2 ? 0f : beat == 2 ? eased : 1f, .25f);
                    }
                    pos.x -= .10f * beat;
                    at.y -= .055f * beat;
                    break;
                case "Threshold":
                    pos += new Vector3(-.18f * eased, .02f * beat, .75f * (beat + eased));
                    size -= .13f * (beat + eased);
                    if (moving != null) moving.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-26f, beat == 0 ? -12f : -3f, eased), 0f);
                    adam?.Pose(6f, 8f, 4f, t, false);
                    break;
            }

            if (composedBeat != beat)
            {
                previousPosition = camera.transform.localPosition;
                previousRotation = camera.transform.localRotation;
                previousSize = camera.orthographicSize;
                composedBeat = beat;
            }
            float blend = beat == 0 ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / .24f));
            camera.transform.localPosition = Vector3.Lerp(previousPosition, pos, blend);
            camera.transform.localRotation = Quaternion.Slerp(previousRotation, Quaternion.LookRotation(at - pos), blend);
            camera.orthographicSize = Mathf.Lerp(previousSize, Mathf.Max(.48f, size), blend);
        }

        private void Door()
        {
            RoomKit(new Vector3(0, 0, .76f), 4.65f);
            eye = new Vector3(.42f, 1.47f, -4.7f);
            focus = new Vector3(.10f, .98f, 0);
            height = 1.38f;
            DoorFrame(root.transform, 0f, .23f);
            DoorLeaf(root.transform, new Vector3(-.70f, .18f, .20f));
            shutter = Box("Light under the door", root.transform, new Vector3(0, .064f, .22f), new Vector3(1.42f, .11f, .08f), chalk);
            Quad("Spilt hall light", root.transform, new Vector3(0, .014f, -.23f), Quaternion.Euler(-90f, 0f, 0f), new Vector2(1.48f, .96f), warm);
            moving = Box("Passing shadow one", root.transform, Vector3.zero, new Vector3(.19f, .043f, .49f), ink);
            extra = Box("Passing shadow two", root.transform, Vector3.zero, new Vector3(.13f, .043f, .30f), ink);
            adam = Cast("Adam", new Vector3(-1.28f, .002f, -.44f), 1.14f, 152f);
            Lamp(new Vector3(-1.19f, 2.12f, -1.73f), 2.8f, new Color(.82f, .91f, 1f));
            Box("Scuffed runner", root.transform, new Vector3(.74f, .021f, -1.28f), new Vector3(1.45f, .014f, 1.40f), shade);
        }

        private void EmptyRoom()
        {
            RoomKit(new Vector3(0, 0, .60f), 4.8f);
            eye = new Vector3(.65f, 1.72f, -4.5f);
            focus = new Vector3(.12f, 1.16f, .34f);
            height = 1.35f;
            Quad("Unfaded map shadow", root.transform, new Vector3(.35f, 1.62f, .516f), Quaternion.identity, new Vector2(1.52f, 1.15f), Pigment(0x87908a, Grain()));
            Pin("Map nail", root.transform, new Vector3(.39f, 2.255f, .508f), .04f, .16f, ink, Quaternion.Euler(90f, 0f, 0f));
            Box("Empty shelf", root.transform, new Vector3(.38f, 1.04f, .27f), new Vector3(1.66f, .10f, .49f), oak);
            Box("Forgotten barrette", root.transform, new Vector3(.80f, 1.102f, .07f), new Vector3(.23f, .023f, .075f), red).localRotation = Quaternion.Euler(0, 18, 0);
            moving = Node("Briefly remembered shelf", root.transform, Vector3.zero);
            Box("Folded sweater lower", moving, new Vector3(.66f, 1.15f, .29f), new Vector3(.55f, .13f, .34f), shade);
            Box("Folded sleeve", moving, new Vector3(.80f, 1.23f, .27f), new Vector3(.31f, .07f, .30f), blue);
            for (int i = 0; i < 4; i++)
                Box("School notebooks", moving, new Vector3(-.21f + .115f * i, 1.30f + .018f * i, .29f), new Vector3(.088f, .45f, .29f), i % 2 == 0 ? red : dark)
                    .localRotation = Quaternion.Euler(0, 0, 7f + 4f * i);
            extra = Node("The cup she left", root.transform, new Vector3(-.32f, 1.09f, .03f));
            Mug(extra, blue);
            elena = Cast("Elena", new Vector3(-1.50f, .002f, .10f), 1.61f, -37f);
            Lamp(new Vector3(-.45f, 2.78f, -2.04f), 2.55f, new Color(.95f, .93f, .83f));
            // Low bed under a drained blue blanket, arranged around the empty shelf.
            Box("Bed frame", root.transform, new Vector3(1.79f, .31f, -.51f), new Vector3(1.12f, .30f, 2.01f), dark);
            Box("Blanket", root.transform, new Vector3(1.78f, .50f, -.52f), new Vector3(1.13f, .12f, 1.98f), blue);
            Box("Pillow", root.transform, new Vector3(1.75f, .63f, .12f), new Vector3(.76f, .15f, .40f), paper);
        }

        private void Tape()
        {
            Desk();
            eye = new Vector3(.27f, 1.75f, -3.4f);
            focus = new Vector3(0, .95f, .12f);
            height = 1.16f;
            var deck = Node("Dictaphone", root.transform, new Vector3(-.49f, .91f, -.02f));
            deck.localRotation = Quaternion.Euler(-18, -9, 0);
            Box("Bakelite shell", deck, Vector3.zero, new Vector3(1.57f, .88f, .29f), shade);
            Box("Tape face", deck, new Vector3(0, .05f, -.17f), new Vector3(1.35f, .49f, .052f), dark);
            Box("Tape window", deck, new Vector3(0, .06f, -.203f), new Vector3(1.00f, .31f, .042f), oak);
            moving = Spool(deck, -.26f); extra = Spool(deck, .26f);
            Box("Run light", deck, new Vector3(.56f, -.32f, -.173f), new Vector3(.15f, .063f, .038f), red);
            for (int i = 0; i < 5; i++)
                Box("Key", deck, new Vector3(-.56f + .16f * i, -.33f, -.16f), new Vector3(.125f, .111f, .11f), i == 0 ? red : ink);
            var note = Node("Almost solved", root.transform, new Vector3(.81f, .85f, .13f));
            note.localRotation = Quaternion.Euler(28f, 0, -10f);
            PrintSheet(note, .90f, 1.25f, -.006f, false);
            for (int i = 0; i < 4; i++)
                Stroke(note, new Vector2(-.31f, .31f - .17f * i), new Vector2(.16f + .105f * (i % 2), .34f - .17f * i), -.037f, .022f, ink);
            Stroke(note, new Vector2(-.01f, -.22f), new Vector2(.24f, -.13f), -.041f, .017f, red);
        }

        private void Drawing(bool epilogue)
        {
            Desk();
            eye = new Vector3(.19f, 1.54f, -3.6f); focus = new Vector3(0, .98f, 0); height = 1.06f;
            lift = Node("Unfolding paper", root.transform, new Vector3(.02f, .97f, -.22f));
            PrintSheet(lift, 2.28f, 1.55f, 0f, false);
            Stroke(lift, new Vector2(0, -.73f), new Vector2(.018f, .73f), -.03f, .017f, Pigment(0xa48669));
            Stroke(lift, new Vector2(-1.08f, .09f), new Vector2(1.06f, .137f), -.03f, .012f, Pigment(0xa48669));
            frames = new Transform[epilogue ? 3 : 4];
            for (int i = 0; i < frames.Length; i++) frames[i] = Node("Paper reveal " + i, lift, Vector3.zero);
            if (epilogue)
            {
                // Three increasingly less certain repetitions: a remembered row, never a playable location.
                CrayonDoor(frames[0], new Vector2(-.15f, -.43f), .61f, 1.16f, blue);
                CrayonDoor(frames[1], new Vector2(-.78f, -.42f), .42f, .89f, shade);
                CrayonDoor(frames[2], new Vector2(.53f, -.40f), .41f, .98f, ink);
                Stroke(frames[2], new Vector2(-.96f, -.50f), new Vector2(1.00f, -.50f), -.046f, .018f, red);
            }
            else
            {
                StickChild(frames[0], new Vector2(-.66f, -.36f), .79f, blue);
                StickChild(frames[0], new Vector2(-.16f, -.36f), .96f, oak);
                Loop(frames[1], new Vector2(.55f, .20f), .22f, .16f, -.041f, .032f, blue, 10);
                Stroke(frames[1], new Vector2(.49f, .34f), new Vector2(.62f, .11f), -.048f, .028f, ink);
                CrayonDoor(frames[2], new Vector2(.39f, -.46f), .48f, .34f, oak, false);
                Arrow(frames[2], new Vector2(.55f, .01f), new Vector2(.58f, -.15f), red);
                Arrow(frames[3], new Vector2(.37f, -.30f), new Vector2(.03f, -.28f), ink);
                Stroke(frames[3], new Vector2(.10f, -.44f), new Vector2(.27f, -.16f), -.054f, .027f, red);
                Stroke(frames[3], new Vector2(.13f, -.18f), new Vector2(.30f, -.45f), -.054f, .028f, red);
            }
        }

        private void Headphones()
        {
            Desk();
            eye = new Vector3(.10f, 1.64f, -3.3f); focus = new Vector3(0, .94f, 0); height = 1.12f;
            moving = Node("Red wired headphones", root.transform, new Vector3(-.25f, .82f, -.05f));
            Band(moving, new Vector2(0f, .24f), .60f, .56f, 10f, 169f, 0f, .122f, red, 19);
            Band(moving, new Vector2(0f, .25f), .527f, .48f, 26f, 154f, -.026f, .079f, ink, 15);
            for (int i = -1; i <= 1; i += 2)
            {
                Pin("Red cup shell", moving, new Vector3(i * .535f, .17f, 0), .20f, .14f, red, Quaternion.Euler(90f, 0f, 0));
                Pin("Soft chipped pad", moving, new Vector3(i * .535f, .17f, -.13f), .162f, .16f, ink, Quaternion.Euler(90f, 0f, 0));
                Pin("Cup highlight", moving, new Vector3(i * .535f, .17f, -.213f), .105f, .018f, shade, Quaternion.Euler(90f, 0f, 0));
            }
            Box("Repair tape", moving, new Vector3(-.587f, .43f, -.01f), new Vector3(.108f, .135f, .155f), ink).localRotation = Quaternion.Euler(0f, 0f, -11f);
            Band(root.transform, new Vector2(.48f, .53f), .75f, .15f, 181f, 345f, -.19f, .028f, ink, 17);
            extra = Node("Loose jack", root.transform, new Vector3(1.15f, .48f, -.20f));
            Stroke(extra, new Vector2(0, 0), new Vector2(.27f, .075f), 0f, .066f, ink);
            Stroke(extra, new Vector2(.19f, .05f), new Vector2(.41f, .12f), 0f, .040f, chalk);
            Stroke(extra, new Vector2(.30f, .081f), new Vector2(.33f, .094f), -.021f, .045f, dark);
            var cassette = Node("Marked cassette", root.transform, new Vector3(1.02f, .68f, .06f));
            cassette.localRotation = Quaternion.Euler(17f, -5f, 12f);
            Box("Cassette case", cassette, Vector3.zero, new Vector3(.64f, .39f, .075f), oak);
            Box("Cassette label", cassette, new Vector3(0f, .08f, -.043f), new Vector3(.54f, .13f, .007f), paper);
            Stroke(cassette, new Vector2(.13f, .021f), new Vector2(.15f, .123f), -.05f, .025f, red);
        }

        private void Document()
        {
            Desk();
            eye = new Vector3(.32f, 1.46f, -3.25f); focus = new Vector3(0, .94f, 0); height = 1.13f;
            moving = Node("Schedule, front and reverse", root.transform, new Vector3(.05f, 1.02f, -.16f));
            PrintSheet(moving, 1.82f, 1.58f, 0f, false);
            var reverse = Node("Route home", moving, Vector3.zero);
            reverse.localRotation = Quaternion.Euler(0, 180f, 0);
            PrintSheet(reverse, 1.82f, 1.58f, .001f, false);
            for (int i = 0; i < 6; i++)
                Stroke(moving, new Vector2(-.65f, .42f - .135f * i), new Vector2(.68f, .43f - .135f * i), -.041f, .014f, blue);
            for (int i = 0; i < 3; i++)
                Stroke(moving, new Vector2(-.55f + .48f * i, .48f), new Vector2(-.55f + .48f * i, -.34f), -.041f, .011f, blue);
            for (int i = 0; i < 8; i++)
                Stroke(moving, new Vector2(-.66f + i * .108f, .59f), new Vector2(-.596f + i * .108f, .61f), -.045f, .032f, ink);
            extra = Node("Red check mark", moving, Vector3.zero);
            Stroke(extra, new Vector2(.27f, .10f), new Vector2(.40f, -.01f), -.052f, .04f, red);
            Stroke(extra, new Vector2(.40f, -.01f), new Vector2(.68f, .29f), -.052f, .045f, red);
            CrayonDoor(reverse, new Vector2(-.60f, -.42f), .30f, .55f, oak);
            CrayonDoor(reverse, new Vector2(.27f, .09f), .38f, .43f, blue);
            Arrow(reverse, new Vector2(-.19f, -.29f), new Vector2(.66f, -.28f), red);
            Arrow(reverse, new Vector2(.64f, -.27f), new Vector2(.58f, .30f), red);
        }

        private void Photo()
        {
            RoomKit(new Vector3(0, 0, .96f), 5.2f);
            eye = new Vector3(0, 1.41f, -4.5f); focus = new Vector3(0, 1.05f, .18f); height = 1.22f;
            // Border mounted in camera space: the set is exposed inside a physical print.
            var mat = Node("Contact print border", camera.transform, new Vector3(0, 0, .62f));
            Box("Print top edge", mat, new Vector3(0, 1.04f, 0), new Vector3(4.0f, .13f, .01f), paper);
            Box("Print lower caption margin", mat, new Vector3(0, -1.03f, 0), new Vector3(4.0f, .27f, .01f), paper);
            Box("Print edge left", mat, new Vector3(-1.95f, 0, 0), new Vector3(.12f, 2.17f, .01f), paper);
            Box("Print edge right", mat, new Vector3(1.95f, 0, 0), new Vector3(.12f, 2.17f, .01f), paper);
            print = Node("Earlier exposure", camera.transform, new Vector3(0, 0, .55f));
            var oldPrint = Resources.Load<Texture2D>("OldBirthdayPrint");
            hasPhoto = oldPrint != null;
            if (hasPhoto)
                Quad("Original birthday contact", print, new Vector3(0f, .03f, .006f), Quaternion.identity, new Vector2(3.82f, 1.94f), Pigment(0xd2c3ad, oldPrint));
            else
                print.gameObject.SetActive(false);

            adam = Cast("Adam", new Vector3(-.42f, 0, -.12f), 1.17f, -13f);
            sonya = Cast("Sonya", new Vector3(.38f, 0, .14f), 1.42f, 12f);
            elena = Cast("Elena", new Vector3(1.13f, 0, .23f), 1.61f, -11f);
            viktor = Cast("Viktor", new Vector3(-1.20f, 0, .04f), 1.74f, 16f);
            Lamp(new Vector3(.15f, 2.1f, -1.94f), 3.40f, new Color(1f, .92f, .77f));
            var table = Node("Birthday table", root.transform, new Vector3(.06f, .61f, -.62f));
            Box("Colored tablecloth", table, Vector3.zero, new Vector3(2.51f, .10f, .72f), Pigment(0x9b766d, Grain()));
            Box("Cloth front", table, new Vector3(0f, -.25f, -.345f), new Vector3(2.50f, .53f, .035f), oak);
            moving = Node("Crooked cake", table, new Vector3(.42f, .05f, .04f));
            Pin("Plate", moving, Vector3.up * .016f, .31f, .029f, paper, Quaternion.identity);
            Pin("Sponge", moving, Vector3.up * .09f, .24f, .13f, oak, Quaternion.identity);
            Pin("Pink icing", moving, Vector3.up * .166f, .25f, .043f, Pigment(0xc98e85), Quaternion.identity);
            for (int i = 0; i < 4; i++)
                Pin("Unlit candles", moving, new Vector3(-.13f + .081f * i, .235f, -.037f), .012f, .095f, i % 2 == 0 ? chalk : red, Quaternion.identity);
        }

        private void Landing()
        {
            RoomKit(new Vector3(0f, 0f, 1f), 4.8f);
            eye = new Vector3(.77f, 1.41f, -4.60f); focus = new Vector3(.08f, 1.14f, .04f); height = 1.23f;
            DoorFrame(root.transform, .86f, .57f);
            Box("Landing light in distant gap", root.transform, new Vector3(.86f, 1.21f, .62f), new Vector3(1.42f, 2.35f, .046f), blue);
            DoorLeaf(root.transform, new Vector3(.171f, .095f, .38f)).localRotation = Quaternion.Euler(0, -33f, 0);
            adam = Cast("Adam", new Vector3(-.66f, 0, -.16f), 1.14f, -34f);
            sonya = Cast("Sonya", new Vector3(.68f, 0, .14f), 1.52f, -11f);
            Lamp(new Vector3(-.38f, 2.12f, -1.85f), 2.72f, new Color(.81f, .88f, 1f));
            var caseRoot = Node("Suitcase", root.transform, new Vector3(.37f, .10f, -.54f));
            caseRoot.localRotation = Quaternion.Euler(0, 11f, 0);
            Box("Travel case", caseRoot, Vector3.up * .11f, new Vector3(.56f, .42f, .25f), oak);
            for (int i = -1; i <= 1; i += 2)
                Box("Canvas binding", caseRoot, new Vector3(i * .147f, .11f, -.129f), new Vector3(.049f, .42f, .017f), ink);
            moving = Node("Collapsing handle", caseRoot, new Vector3(0, .62f, 0));
            Box("Handle", moving, Vector3.zero, new Vector3(.25f, .042f, .056f), shade);
            for (int i = -1; i <= 1; i += 2)
                Box("Handle rails", moving, new Vector3(i * .086f, -.169f, 0), new Vector3(.027f, .338f, .038f), ink);
        }

        private void Threshold()
        {
            RoomKit(new Vector3(0f, 0f, .95f), 4.75f);
            eye = new Vector3(-.31f, 1.57f, -4.49f); focus = new Vector3(.18f, 1.18f, .11f); height = 1.14f;
            DoorFrame(root.transform, .50f, .60f);
            Box("Cool other side", root.transform, new Vector3(.50f, 1.18f, .76f), new Vector3(1.46f, 2.35f, .05f), blue);
            moving = DoorLeaf(root.transform, new Vector3(-.18f, .088f, .58f));
            Box("Small pencil mark", root.transform, new Vector3(-.247f, 1.07f, .460f), new Vector3(.113f, .019f, .028f), chalk);
            Box("Upper mark with erased end", root.transform, new Vector3(-.247f, 1.45f, .461f), new Vector3(.103f, .016f, .029f), chalk);
            Box("Lifted wood fibres", root.transform, new Vector3(-.261f, 1.431f, .455f), new Vector3(.071f, .018f, .010f), paper);
            Quad("Sliver of warmer hall light", root.transform, new Vector3(.10f, .019f, -.11f), Quaternion.Euler(-90, 0, 0), new Vector2(.68f, 1.31f), warm);
            adam = Cast("Adam", new Vector3(-1.01f, 0, -.52f), 1.35f, 150f);
            Lamp(new Vector3(-1f, 2.0f, -1.65f), 2.57f, new Color(1f, .88f, .74f));
        }

        private void RoomKit(Vector3 rear, float width)
        {
            Box("Rear wall", root.transform, rear + Vector3.up * 1.46f, new Vector3(width, 2.94f, .14f), wall);
            Box("Parquet", root.transform, new Vector3(0, -.076f, -.76f), new Vector3(width, .15f, 3.23f), floor);
            Box("Scuffed skirting", root.transform, rear + new Vector3(0, .087f, -.09f), new Vector3(width, .17f, .075f), shade);
            for (int i = 0; i < 12; i++)
            {
                float px = -(width * .49f) + i * width * .09f;
                Box("Vertical wallpaper seam", root.transform, new Vector3(px, 1.47f, rear.z - .073f), new Vector3(.015f, 2.88f, .004f), shade);
                Box("Parquet gap", root.transform, new Vector3(px, .003f, -.77f), new Vector3(.010f, .004f, 3.19f), dark);
            }
        }

        private void Desk()
        {
            RoomKit(new Vector3(0, 0f, .88f), 4.8f);
            Box("Desk top", root.transform, new Vector3(0f, .46f, .05f), new Vector3(3.80f, .13f, 1.46f), oak);
            Box("Desk fascia", root.transform, new Vector3(0f, .19f, -.628f), new Vector3(3.73f, .43f, .09f), shade);
            Box("Desk highlight", root.transform, new Vector3(0, .510f, -.682f), new Vector3(3.76f, .039f, .04f), warm);
            Box("Pencil", root.transform, new Vector3(1.38f, .535f, -.24f), new Vector3(.45f, .025f, .028f), red).localRotation = Quaternion.Euler(0f, 51f, 0f);
        }

        private void DoorFrame(Transform parent, float x, float z)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Box("Painted jamb", parent, new Vector3(x + side * .78f, 1.24f, z), new Vector3(.14f, 2.49f, .17f), oak);
                Box("Scuffed inner moulding", parent, new Vector3(x + side * .711f, 1.178f, z - .048f), new Vector3(.028f, 2.34f, .131f), warm);
            }
            Box("Lintel", parent, new Vector3(x, 2.45f, z), new Vector3(1.69f, .16f, .18f), oak);
            Box("Threshold", parent, new Vector3(x, .023f, z - .028f), new Vector3(1.47f, .042f, .39f), shade);
        }

        private Transform DoorLeaf(Transform parent, Vector3 pivot)
        {
            var leaf = Node("Door with inset panels", parent, pivot);
            Box("Wood leaf", leaf, new Vector3(.70f, 1.105f, 0), new Vector3(1.40f, 2.21f, .095f), oak);
            for (int i = 0; i < 2; i++)
            {
                Box("Panel inset", leaf, new Vector3(.675f, .64f + .984f * i, -.056f), new Vector3(1.01f, .806f, .028f), shade);
                Box("Raised panel", leaf, new Vector3(.680f, .64f + .984f * i, -.075f), new Vector3(.925f, .718f, .017f), oak);
                Box("Panel bevel glint", leaf, new Vector3(.68f, .996f + .984f * i, -.084f), new Vector3(.92f, .015f, .008f), warm);
            }
            Box("Brass backplate", leaf, new Vector3(1.20f, .93f, -.068f), new Vector3(.09f, .21f, .036f), warm);
            Box("Brass handle", leaf, new Vector3(1.145f, .965f, -.102f), new Vector3(.19f, .035f, .067f), chalk);
            Box("Keyhole", leaf, new Vector3(1.20f, .888f, -.09f), new Vector3(.019f, .043f, .015f), ink);
            return leaf;
        }

        private Transform Spool(Transform deck, float x)
        {
            var wheel = Node("Turning spool", deck, new Vector3(x, .063f, -.233f));
            Pin("Wheel", wheel, Vector3.zero, .126f, .036f, shade, Quaternion.Euler(90f, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2f * Mathf.PI / 3f;
                Box("Reel spoke", wheel, new Vector3(.065f * Mathf.Cos(a), .065f * Mathf.Sin(a), -.028f), new Vector3(.096f, .031f, .017f), paper)
                    .localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }
            return wheel;
        }

        private void Mug(Transform parent, Material glaze)
        {
            Pin("Foot", parent, new Vector3(0f, .018f, 0), .087f, .035f, dark, Quaternion.identity);
            Pin("Cup body", parent, new Vector3(0, .113f, 0), .108f, .184f, glaze, Quaternion.identity);
            Pin("Dark tea stain", parent, new Vector3(0, .209f, 0), .081f, .010f, oak, Quaternion.identity);
            Band(parent, new Vector2(.101f, .115f), .074f, .064f, -87f, 88f, 0f, .024f, glaze, 10);
        }

        private void PrintSheet(Transform parent, float width, float height, float z, bool reverse)
        {
            Quad("Paper fibres", parent, new Vector3(0, 0, z - .012f), reverse ? Quaternion.Euler(0, 180f, 0) : Quaternion.identity, new Vector2(width, height), paper);
            Box("Uneven paper edge", parent, new Vector3(.016f, -height * .492f, z - .019f), new Vector3(width * .985f, .018f, .017f), oak)
                .localRotation = Quaternion.Euler(0, 0, .4f);
        }

        private void CrayonDoor(Transform p, Vector2 bottom, float width, float h, Material m, bool window = true)
        {
            Vector2 a = bottom, b = bottom + new Vector2(width, .02f), c = b + new Vector2(-.016f, h), d = a + new Vector2(.012f, h * 1.018f);
            Stroke(p, a, b, -.046f, .034f, m); Stroke(p, b, c, -.046f, .028f, m);
            Stroke(p, c, d, -.046f, .031f, m); Stroke(p, d, a, -.046f, .030f, m);
            if (!window) return;
            var w = bottom + new Vector2(width * .5f, h * .69f);
            Stroke(p, w + new Vector2(-width * .20f, -.07f), w + new Vector2(width * .21f, -.07f), -.049f, .018f, m);
            Stroke(p, w + new Vector2(-width * .20f, .08f), w + new Vector2(width * .21f, .08f), -.049f, .022f, m);
            Stroke(p, w + new Vector2(-width * .20f, -.07f), w + new Vector2(-width * .20f, .08f), -.049f, .019f, m);
            Stroke(p, w + new Vector2(width * .21f, -.07f), w + new Vector2(width * .21f, .08f), -.049f, .019f, m);
            Stroke(p, b + new Vector2(-.085f, h * .42f), b + new Vector2(-.13f, h * .42f), -.049f, .023f, chalk);
        }

        private void StickChild(Transform p, Vector2 at, float h, Material m)
        {
            Vector2 hips = at + new Vector2(0, h * .26f);
            Vector2 neck = at + new Vector2(.005f, h * .62f);
            Loop(p, at + new Vector2(.015f, h * .77f), h * .136f, h * .14f, -.042f, .032f, m, 10);
            Stroke(p, hips, neck, -.042f, .034f, m);
            Stroke(p, hips, at + new Vector2(-.10f, -.014f), -.042f, .031f, m);
            Stroke(p, hips, at + new Vector2(.139f, .021f), -.042f, .029f, m);
            Stroke(p, neck + new Vector2(-.025f, -.054f), at + new Vector2(-.17f, h * .36f), -.042f, .028f, m);
            Stroke(p, neck + new Vector2(.02f, -.041f), at + new Vector2(.19f, h * .44f), -.042f, .028f, m);
        }

        private void Arrow(Transform p, Vector2 a, Vector2 b, Material m)
        {
            var d = (b - a).normalized;
            var s = new Vector2(-d.y, d.x);
            Stroke(p, a, b, -.047f, .032f, m);
            Stroke(p, b, b - d * .115f + s * .06f, -.047f, .030f, m);
            Stroke(p, b, b - d * .115f - s * .061f, -.047f, .027f, m);
        }

        private void Loop(Transform p, Vector2 c, float rx, float ry, float z, float w, Material m, int steps) =>
            Band(p, c, rx, ry, 0, 360f, z, w, m, steps);

        private void Band(Transform p, Vector2 c, float rx, float ry, float a, float b, float z, float w, Material m, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                float f = Mathf.Lerp(a, b, i / (float)steps) * Mathf.Deg2Rad;
                float g = Mathf.Lerp(a, b, (i + 1f) / steps) * Mathf.Deg2Rad;
                Stroke(p, c + new Vector2(Mathf.Cos(f) * rx, Mathf.Sin(f) * ry),
                    c + new Vector2(Mathf.Cos(g) * rx, Mathf.Sin(g) * ry), z, w, m);
            }
        }

        private void Stroke(Transform p, Vector2 a, Vector2 b, float z, float w, Material m)
        {
            Vector2 line = b - a, mid = (a + b) * .5f;
            Box("Stroke", p, new Vector3(mid.x, mid.y, z), new Vector3(line.magnitude + w * .49f, w, Mathf.Min(w, .068f)), m)
                .localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        }

        private void Lamp(Vector3 p, float intensity, Color color)
        {
            var fill = Node("Memory actor fill", root.transform, p).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 6.5f;
            fill.color = color;
            fill.intensity = intensity;
            fill.cullingMask = unchecked(1 << StageLayer);
            fill.shadows = LightShadows.None;
        }

        private Actor Cast(string name, Vector3 at, float stature, float yaw)
        {
            var asset = Resources.Load<GameObject>("FamilyV42/" + name);
            if (asset == null) return null;
            var body = Node(name + " • performer", root.transform, at);
            body.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var orientation = Node("Normalized facing", body, Vector3.zero);
            var figure = Object.Instantiate(asset, orientation, false);
            foreach (Transform part in figure.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = StageLayer;
            foreach (Animator animator in figure.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (Collider col in figure.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var renderers = figure.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return null;
            // The stage is still inactive here. Read mesh-local extents, not a possibly empty
            // world-space SkinnedMeshRenderer.bounds, and normalize before turning the actor.
            Bounds bounds = default;
            bool firstCorner = true;
            foreach (Renderer renderer in renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                Bounds local = renderer.localBounds;
                var toBody = orientation.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 p = toBody.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f,
                            (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f)));
                    if (firstCorner) { bounds = new Bounds(p, Vector3.zero); firstCorner = false; }
                    else bounds.Encapsulate(p);
                }
            }
            float factor = stature / Mathf.Max(.01f, bounds.size.y);
            Vector3 floorCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            figure.transform.localScale *= factor;
            figure.transform.localPosition = (figure.transform.localPosition - floorCenter) * factor;
            var actor = new Actor(body, orientation);
            actor.TurnIntoFrame();
            return actor;
        }

        private sealed class Actor
        {
            internal Transform Body { get; }
            private readonly Transform model, head, jaw;
            private readonly Quaternion headRest, jawRest;
            private readonly Dictionary<string, Transform> map = new();
            private readonly List<(Transform thigh, Transform knee, Transform foot, Quaternion upper, Quaternion lower, float splay)> legs = new();
            private readonly float groundHeight;
            private readonly List<(SkinnedMeshRenderer mesh, int index, float magnitude)> speech = new();
            internal Actor(Transform body, Transform model)
            {
                Body = body;
                groundHeight = body.localPosition.y;
                this.model = model;
                foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
                    map.TryAdd(bone.name, bone);
                // Adam's source rig uses *_L/R rather than the relatives' anatomical chains.
                foreach (string side in new[] { "Left", "Right" })
                {
                    string suffix = side == "Left" ? "_L" : "_R";
                    Alias(side + "Arm", "UpperArm" + suffix);
                    Alias(side + "ForeArm", "Forearm" + suffix);
                    Alias(side + "Hand", "Hand" + suffix);
                    Alias(side + "UpLeg", "Thigh" + suffix);
                    Alias(side + "Leg", "Shin" + suffix);
                    Alias(side + "Foot", "Foot" + suffix);
                }
                map.TryGetValue("Head", out head);
                map.TryGetValue("Jaw", out jaw);
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (skin.sharedMesh == null) continue;
                    for (int i = 0; i < skin.sharedMesh.blendShapeCount; ++i)
                    {
                        string shape = skin.sharedMesh.GetBlendShapeName(i);
                        if (shape.EndsWith("MouthOpen", StringComparison.Ordinal)) speech.Add((skin, i, 38f));
                        else if (shape.EndsWith("Scream", StringComparison.Ordinal)) speech.Add((skin, i, 16f));
                    }
                }
                if (head != null) headRest = head.localRotation;
                if (jaw != null) jawRest = jaw.localRotation;
            }

            private void Alias(string semantic, string imported)
            {
                if (map.TryGetValue(imported, out var bone)) map.TryAdd(semantic, bone);
            }

            internal void TurnIntoFrame()
            {
                Vector3 forward = Vector3.zero;
                if (map.TryGetValue("LeftFoot", out var foot) && map.TryGetValue("LeftToeBase", out var toe))
                    forward = toe.position - foot.position;
                else if (map.TryGetValue("Socket_Chest", out var chest) && map.TryGetValue("Socket_Back", out var back))
                    forward = chest.position - back.position;
                Vector3 axes = Body.InverseTransformVector(forward);
                axes.y = 0;
                if (axes.sqrMagnitude > .0001f)
                    model.localRotation = Quaternion.AngleAxis(Vector3.SignedAngle(axes, Vector3.back, Vector3.up), Vector3.up) * model.localRotation;
                Lower("Left", -.115f); Lower("Right", .105f);
                CacheLeg("Left", -.14f); CacheLeg("Right", .13f);
            }

            private void CacheLeg(string side, float splay)
            {
                if (map.TryGetValue(side + "UpLeg", out var thigh) && map.TryGetValue(side + "Leg", out var knee) &&
                    map.TryGetValue(side + "Foot", out var foot))
                    legs.Add((thigh, knee, foot, thigh.localRotation, knee.localRotation, splay));
            }

            internal void Settle(float amount, float drop)
            {
                Vector3 position = Body.localPosition;
                Body.localPosition = new Vector3(position.x, groundHeight - amount * drop, position.z);
                foreach (var (thigh, knee, foot, upper, lower, splay) in legs)
                {
                    thigh.localRotation = upper;
                    knee.localRotation = lower;
                    if (amount <= .001f) continue;
                    Vector3 knees = Vector3.Lerp(Body.InverseTransformDirection(knee.position - thigh.position).normalized,
                        new Vector3(splay, -.50f, -.87f), amount);
                    Aim(thigh, knee, knees);
                    Vector3 shins = Vector3.Lerp(Body.InverseTransformDirection(foot.position - knee.position).normalized,
                        new Vector3(splay * .67f, -.85f, .52f), amount);
                    Aim(knee, foot, shins);
                }
            }

            private void Lower(string side, float x)
            {
                if (!map.TryGetValue(side + "Arm", out var arm) || !map.TryGetValue(side + "ForeArm", out var elbow)) return;
                Aim(arm, elbow, new Vector3(x, -.97f, -.04f));
                if (map.TryGetValue(side + "Hand", out var hand))
                    Aim(elbow, hand, new Vector3(x * .74f, -.80f, -.43f));
            }

            private void Aim(Transform start, Transform end, Vector3 target)
            {
                Vector3 original = end.position - start.position;
                if (original.sqrMagnitude > .00001f)
                    start.rotation = Quaternion.FromToRotation(original, Body.TransformDirection(target)) * start.rotation;
            }

            internal void Pose(float pitch, float yaw, float roll, float time, bool talking)
            {
                if (head != null)
                    head.localRotation = headRest * Quaternion.Euler(pitch + 1.3f * Mathf.Sin(time * 2f), yaw, roll);
                float syllable = talking ? Mathf.Max(0, Mathf.Sin(time * 21f)) : 0f;
                if (jaw != null)
                    jaw.localRotation = jawRest * Quaternion.Euler(-5.3f * syllable, 0, 0);
                foreach (var (mesh, i, magnitude) in speech)
                    mesh.SetBlendShapeWeight(i, magnitude * syllable);
            }
        }

        private static Transform Node(string name, Transform parent, Vector3 position)
        {
            var node = new GameObject(name) { layer = StageLayer };
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            return node.transform;
        }

        private static Transform Primitive(string name, Transform parent, Vector3 position, PrimitiveType type,
            Vector3 scale, Quaternion rotation, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = StageLayer;
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        private static Transform Box(string name, Transform parent, Vector3 pos, Vector3 dimensions, Material material) =>
            Primitive(name, parent, pos, PrimitiveType.Cube, dimensions, Quaternion.identity, material);

        private static Transform Quad(string name, Transform parent, Vector3 pos, Quaternion rotation, Vector2 dimensions, Material material) =>
            Primitive(name, parent, pos, PrimitiveType.Quad, new Vector3(dimensions.x, dimensions.y, 1), rotation, material);

        private static Transform Pin(string name, Transform parent, Vector3 pos, float r, float h, Material material, Quaternion rotation) =>
            Primitive(name, parent, pos, PrimitiveType.Cylinder, new Vector3(r * 2f, h * .5f, r * 2f), rotation, material);

        private Material Pigment(int rgb, Texture2D texture = null)
        {
            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            var material = new Material(unlit) { color = color, hideFlags = HideFlags.DontSave };
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                else if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            owned.Add(material);
            return material;
        }

        private Texture2D grain;
        private Texture2D Grain()
        {
            if (grain != null) return grain;
            grain = new Texture2D(128, 128, TextureFormat.RGBA32, false)
            {
                name = "Paper fibre · memory stage", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[128 * 128];
            var random = new System.Random(667);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                int value = random.Next(214, 254) - (x % 41 == y % 13 ? 21 : 0);
                pixels[y * 128 + x] = new Color32((byte)value, (byte)value, (byte)Mathf.Min(value + 3, 255), 255);
            }
            grain.SetPixels32(pixels);
            grain.Apply(false, true);
            owned.Add(grain);
            return grain;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root == null) return;
            root.SetActive(false);
            if (camera != null) camera.targetTexture = null;
            if (target != null)
            {
                target.Release();
                Object.Destroy(target);
            }
            foreach (Object asset in owned)
                if (asset != null) Object.Destroy(asset);
            Object.Destroy(root);
        }
    }
}
