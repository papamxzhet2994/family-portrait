using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroBedroomArt
    {
        private const string Finish = "Bedroom · interior finish";
        private const string ThrowName = "Wool blanket over mattress edge";
        private const float InsideWest = 8.385f;
        private const float InsideEast = 12.865f;
        private const float InsideSouth = -2.255f;
        private const float InsideNorth = 2.255f;
        private const string ChildhoodTextures = Root + "/Art/Environment/Childhood/Textures/";

        public static void Apply(Transform bedroom)
        {
            if (bedroom.Find(Finish) != null)
            {
                RefineSharedRoom(bedroom);
                return;
            }

            var surfaces = new Surfaces();
            PaintShell(bedroom, surfaces);
            OrientMonitor(bedroom);
            TuneLights(bedroom);

            Transform finish = Group(bedroom, Finish);
            var north = Group(finish, "North wall trim");
            var south = Group(finish, "South wall trim");
            var east = Group(finish, "East wall trim");
            var west = Group(finish, "West wall trim");

            Panel(north, surfaces, new Vector3(10.625f, 0, InsideNorth - .003f), 0f, 4.46f);
            Panel(south, surfaces, new Vector3(10.625f, 0, InsideSouth + .003f), 180f, 4.46f);
            Panel(east, surfaces, new Vector3(InsideEast - .003f, 0, 0), 90f, 4.49f);
            Panel(west, surfaces, new Vector3(InsideWest + .003f, 0, -1.555f), -90f, 1.37f);
            Panel(west, surfaces, new Vector3(InsideWest + .003f, 0, 1.555f), -90f, 1.37f);

            Pinboard(south, surfaces);
            DeskDetails(finish, surfaces);
            BedsideRadio(finish, surfaces);
            Transform fabric = Model(finish, ThrowName, IntroArtAssets.Mesh("Bedroom blanket folds", BlanketMesh),
                surfaces.Blanket, Vector3.zero, Vector3.one);
            PositionBlanket(fabric);
        }

        private static void RefineSharedRoom(Transform bedroom)
        {
            Transform fabric = bedroom.Find(Finish + "/Folded wool blanket");
            if (fabric == null)
                return;

            // Replace the folds in place and preserve the existing mesh reference.
            Mesh asset = fabric.GetComponent<MeshFilter>().sharedMesh;
            Mesh folds = BlanketMesh();
            folds.name = asset.name;
            EditorUtility.CopySerialized(folds, asset);
            Object.DestroyImmediate(folds);
            EditorUtility.SetDirty(asset);
            PositionBlanket(fabric);
            TuneLights(bedroom);
        }

        private static void PaintShell(Transform room, Surfaces surfaces)
        {
            Assign(room.Find("Linoleum continuous from the corridor"), surfaces.Floor);
            foreach (Transform item in room)
            {
                if (item.name is "Peeling painted wallpaper" or "Wall beside bed" or
                    "Entrance wall north" or "Entrance wall south" or "Entrance overdoor")
                    Assign(item, surfaces.Wallpaper);
                else if (item.name is "Low ceiling" or "Paint lip under ceiling")
                    Assign(item, surfaces.Ceiling);
                else if (item.name == "Skirting")
                    Assign(item, surfaces.Molding);
            }
        }

        private static void Panel(Transform parent, Surfaces surfaces, Vector3 position, float angle, float width)
        {
            Transform wall = Group(parent, "Painted lower wall", position);
            wall.localRotation = Quaternion.Euler(0, angle, 0);
            QuietBox(wall, "Faded blue paint", surfaces.Wainscot, new Vector3(0, .56f, -.008f),
                new Vector3(width, .85f, .013f));
            QuietBox(wall, "Dark cap edge", surfaces.Molding, new Vector3(0, .991f, -.019f),
                new Vector3(width, .027f, .030f));
            QuietBox(wall, "Worn wood cap", surfaces.Cap, new Vector3(0, 1.009f, -.026f),
                new Vector3(width, .025f, .042f));
            QuietBox(wall, "Base trim", surfaces.Molding, new Vector3(0, .071f, -.025f),
                new Vector3(width, .139f, .045f));
        }

        private static void Pinboard(Transform southWall, Surfaces surfaces)
        {
            var board = Group(southWall, "Bedroom pinboard", new Vector3(11.45f, 1.667f, -2.231f));
            board.localRotation = Quaternion.Euler(0, 180f, -2f);
            Box(board, "Dark backing frame", 0, 0, 0, .64f, .49f, .037f, surfaces.Molding);
            Box(board, "Old cork", 0, 0, -.024f, .6f, .45f, .018f, surfaces.Cork);

            Pin(board, surfaces, "Old family print", new Vector2(-.168f, .065f), new Vector2(.177f, .143f), -11f, surfaces.FamilyPhoto);
            Pin(board, surfaces, "Loose contact print", new Vector2(-.035f, -.057f), new Vector2(.138f, .128f), 13f, surfaces.SmallPhoto);
            var note = Pin(board, surfaces, "Marked notebook leaf", new Vector2(.132f, .047f), new Vector2(.14f, .207f), -8f, surfaces.Paper);
            for (int line = 0; line < 5; line++)
            {
                float length = .041f + .022f * Mathf.Cos(line * 2.3f);
                QuietBox(note, "Pencil stroke", surfaces.Pencil, new Vector3(-.007f + length * .13f, .058f - line * .022f, -.006f),
                    new Vector3(length, .0018f, .0009f));
            }

            Pin(board, surfaces, "Ticket stub", new Vector2(.163f, -.136f), new Vector2(.115f, .044f), 17f, surfaces.Cover);
        }

        private static Transform Pin(Transform board, Surfaces surfaces, string name, Vector2 center, Vector2 size,
            float rotation, Material print)
        {
            var note = Group(board, name, new Vector3(center.x, center.y, -.039f));
            note.localRotation = Quaternion.Euler(0, 0, rotation);
            QuietBox(note, "Heavy paper", surfaces.Paper, Vector3.zero, new Vector3(size.x, size.y, .008f));
            QuietBox(note, "Paper face", print, new Vector3(0, -.002f, -.0048f),
                new Vector3(size.x - .009f, size.y - .012f, .0015f));
            QuietBox(note, "Pin", surfaces.Cap, new Vector3(-.014f, size.y * .43f, -.009f),
                new Vector3(.009f, .008f, .007f));
            return note;
        }

        private static void DeskDetails(Transform finish, Surfaces surfaces)
        {
            var stack = Group(finish, "Cassette recordings", new Vector3(11.14f, .858f, 2.027f));
            stack.localRotation = Quaternion.Euler(0, -9f, 0);
            QuietBox(stack, "Cassette tray", surfaces.Radio, new Vector3(0, .011f, 0),
                new Vector3(.245f, .022f, .133f));
            for (int i = 0; i < 4; i++)
            {
                var cassette = Group(stack, $"Tape case {i + 1}", new Vector3(-.083f + i * .052f, .053f, 0));
                cassette.localRotation = Quaternion.Euler(0, 0, -10f + i * 2.5f);
                QuietBox(cassette, "Worn cassette spine", i % 2 == 0 ? surfaces.Cover : surfaces.Paper, Vector3.zero,
                    new Vector3(.020f, .081f, .111f));
                QuietBox(cassette, "Sleeve label block", surfaces.Radio, new Vector3(0, -.005f, -.057f),
                    new Vector3(.015f, .039f, .002f));
            }

            var card = Group(finish, "Receipt left on the desk", new Vector3(10.87f, .861f, 1.48f));
            card.localRotation = Quaternion.Euler(0, -21f, 0);
            QuietBox(card, "Creased paper", surfaces.Paper, Vector3.zero, new Vector3(.094f, .004f, .142f));
            for (int i = 0; i < 5; i++)
                QuietBox(card, "Faded receipt line", surfaces.Pencil, new Vector3(-.008f, .0027f, -.04f + .013f * i),
                    new Vector3(.061f - .009f * (i % 3), .001f, .0015f));
        }

        private static void BedsideRadio(Transform finish, Surfaces surfaces)
        {
            var radio = Group(finish, "Bedside clock radio", new Vector3(12.54f, .718f, -.34f));
            radio.localRotation = Quaternion.Euler(0, 62f, 0);
            Box(radio, "Cassette clock shell", 0, .044f, 0, .218f, .088f, .130f, surfaces.Radio);
            QuietBox(radio, "Recessed smoked display", surfaces.Pencil, new Vector3(-.035f, .047f, -.066f),
                new Vector3(.105f, .030f, .003f));
            for (int i = 0; i < 4; i++)
                QuietBox(radio, "Vent slot", surfaces.Pencil, new Vector3(.063f, .030f + .011f * i, -.0663f),
                    new Vector3(.037f, .0026f, .0032f));
            QuietBox(radio, "Dim clock indicator", surfaces.Led, new Vector3(-.065f, .047f, -.069f),
                new Vector3(.019f, .003f, .001f));
            QuietBox(radio, "Alarm button", surfaces.Cap, new Vector3(-.056f, .089f, .009f),
                new Vector3(.038f, .009f, .044f));
        }

        private static Mesh BlanketMesh()
        {
            const int width = 8;
            const int depth = 11;
            var vertices = new Vector3[(width + 1) * (depth + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[width * depth * 6];
            int triangle = 0;
            for (int z = 0; z <= depth; z++)
            for (int x = 0; x <= width; x++)
            {
                int i = z * (width + 1) + x;
                float u = x / (float)width;
                float v = z / (float)depth;
                float flat = Mathf.Min(v / .80f, 1f);
                float overhang = Mathf.InverseLerp(.80f, 1f, v);
                float ripple = Mathf.Sin(u * 17f + v * 1.8f);
                float height = .030f + .010f * ripple + .005f * Mathf.Sin(v * 22f + u * 4f);
                vertices[i] = new Vector3((u - .5f) * Mathf.Lerp(.47f, .33f, flat) - flat * .11f,
                    height - overhang * (.140f + .019f * Mathf.Sin(u * 8f)),
                    -.54f + .601f * flat + .045f * Mathf.Sin(overhang * Mathf.PI * .5f) + .009f * ripple);
                uv[i] = new Vector2(u, v * 1.6f);
                if (z == depth || x == width)
                    continue;

                int next = i + width + 1;
                triangles[triangle++] = i;
                triangles[triangle++] = next;
                triangles[triangle++] = i + 1;
                triangles[triangle++] = i + 1;
                triangles[triangle++] = next;
                triangles[triangle++] = next + 1;
            }

            var mesh = new Mesh { vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void PositionBlanket(Transform fabric)
        {
            fabric.name = ThrowName;
            fabric.SetLocalPositionAndRotation(new Vector3(11.00f, .427f, -.80f), Quaternion.identity);
        }

        private static void OrientMonitor(Transform bedroom)
        {
            Transform screen = bedroom.Find("Desk insert · computer/Idle computer screen");
            if (screen != null)
                screen.localRotation = Quaternion.Euler(0, 0, 180f);
        }

        private static void TuneLights(Transform bedroom)
        {
            Spot("Desk lamp · tungsten", 1.42f, "#F5C793");
            Light window = bedroom.Find("Window · washed evening blue").GetComponent<Light>();
            window.type = LightType.Spot;
            window.transform.localPosition = new Vector3(12.62f, 1.91f, -.62f);
            window.transform.localRotation = Quaternion.LookRotation(new Vector3(-1.38f, -.93f, -.21f));
            window.spotAngle = 92f;
            window.innerSpotAngle = 57f;
            window.color = PrototypeArt.Hex("#AEC7E0");
            window.intensity = 1.48f;
            window.range = 4.0f;
            Spot("Bed bounce", .61f, "#C9B6A3");

            void Spot(string name, float intensity, string color)
            {
                var light = bedroom.Find(name)?.GetComponent<Light>();
                if (light == null)
                    return;
                light.intensity = intensity;
                light.color = PrototypeArt.Hex(color);
            }
        }

        private static void Assign(Transform item, Material material)
        {
            if (item != null && item.TryGetComponent(out Renderer renderer))
                renderer.sharedMaterial = material;
        }

        private static void QuietBox(Transform parent, string name, Material material, Vector3 position, Vector3 dimensions)
        {
            var item = Box(parent, name, position.x, position.y, position.z,
                dimensions.x, dimensions.y, dimensions.z, material);
            item.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private sealed class Surfaces
        {
            public readonly Material Floor = Tiled("Oak strip floor", "#DDC5A8", ChildhoodTextures + "Floorboards.png", new Vector2(2.2f, 1.7f));
            public readonly Material Wallpaper = Tiled("Faded bedroom wallpaper", "#D1DFDB", ChildhoodTextures + "Wallpaper.png", new Vector2(1.7f, 1.15f));
            public readonly Material Ceiling = Tiled("Bedroom ceiling plaster", "#A9A99A", Root + "/Art/Textures/Damp Plaster.png", new Vector2(1.4f, 1.4f));
            public readonly Material Wainscot = Surface("Blue paint", "#657D7D", "Damp Plaster");
            public readonly Material Molding = Surface("Dark bedroom molding", "#644D43", "Walnut Grain");
            public readonly Material Cap = Surface("Aged blonde trim", "#9A8167", "Walnut Grain");
            public readonly Material Cork = Surface("Soft cork", "#A98965", "Table Cloth");
            public readonly Material Paper = Surface("Bedroom paper stock", "#D0BD91", "Damp Plaster");
            public readonly Material FamilyPhoto = Surface("Old snapshot", "#DFD29E", "Family Photograph A");
            public readonly Material SmallPhoto = Surface("Contact print", "#BDD0C5", "Family Photograph B");
            public readonly Material Cover = Surface("Muted cover stock", "#806563", "Table Cloth");
            public readonly Material Pencil = Surface("Graphite and smoked plastic", "#39322B", "Damp Plaster");
            public readonly Material Radio = Surface("Clock radio bakelite", "#484038", "Damp Plaster");
            public readonly Material Blanket = Surface("Bedroom folded wool", "#78666F", "Table Cloth");
            public readonly Material Led = IntroArtAssets.Material("Bedroom · faded indicator", "#B6754D", unlit: true);

            private static Material Surface(string name, string color, string texture) =>
                IntroArtAssets.Material("Bedroom · " + name, color,
                    AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Textures/{texture}.png"), .17f);

            private static Material Tiled(string name, string color, string texturePath, Vector2 tiling)
            {
                var material = IntroArtAssets.Material("Bedroom · " + name, color,
                    AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), .19f);
                if (material.GetTextureScale("_BaseMap") != tiling)
                {
                    material.SetTextureScale("_BaseMap", tiling);
                    EditorUtility.SetDirty(material);
                }
                return material;
            }
        }
    }
}
