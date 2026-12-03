using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal sealed class ApartmentSet
    {
        private readonly PrototypeArt art;
        public ApartmentSet(PrototypeArt art) => this.art = art;

        public Transform FurnishedDiningRoom()
        {
            string path = $"{InitialPrototypeBuilder.Root}/Prefabs/Environment/Dining Room - Blockout.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Transform source = DiningRoom();
                prefab = PrefabUtility.SaveAsPrefabAsset(source.gameObject, path);
                Object.DestroyImmediate(source.gameObject);
            }

            return ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        }

        private Transform DiningRoom()
        {
            Transform room = Group(null, "Apartment · dining room");
            Box(room, "Worn linoleum", 0f, -0.10f, 0f, 9.2f, 0.2f, 7f, art.Floor);
            Box(room, "Plaster ceiling", 0f, 2.98f, 0f, 9.2f, 0.14f, 7f, art.Plaster);
            Box(room, "Far wallpaper", 0f, 1.45f, 3.42f, 9.2f, 2.9f, 0.16f, art.Wallpaper);
            Box(room, "Street wall", -4.54f, 1.45f, 0, 0.16f, 2.9f, 7f, art.Wallpaper);
            Box(room, "Camera-side wallpaper", 0f, 1.45f, -3.48f, 9.2f, 2.9f, 0.16f, art.Wallpaper);
            Box(room, "Right wallpaper front", 4.54f, 1.45f, -2.2f, 0.16f, 2.9f, 2.6f, art.Wallpaper);
            Box(room, "Right wallpaper rear", 4.54f, 1.45f, 2.2f, 0.16f, 2.9f, 2.6f, art.Wallpaper);
            Box(room, "Lintel plaster", 4.54f, 2.57f, 0f, 0.16f, 0.66f, 1.82f, art.Wallpaper);
            Box(room, "Far skirting", 0f, 0.10f, 3.30f, 9.2f, 0.2f, 0.11f, art.Wood);
            Box(room, "Street skirting", -4.42f, 0.10f, 0f, 0.11f, 0.2f, 6.7f, art.Wood);
            Box(room, "Ceiling rail", 0f, 2.74f, 3.30f, 9.2f, 0.09f, 0.11f, art.Wood);
            SideDoorFrame(room, 4.49f, 0f, 0.87f, 2.21f);

            Transform dresser = Group(room, "Sideboard and CRT", new Vector3(2.87f, 0f, 2.65f));
            Box(dresser, "Sideboard carcass", 0f, 0.42f, 0, 1.54f, 0.74f, 0.67f, art.Wood);
            Box(dresser, "Overhanging top", 0f, 0.84f, 0, 1.65f, 0.12f, 0.76f, art.Wood);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.25f + 0.20f * i;
                Box(dresser, $"Drawer {i + 1}", 0, y, -0.35f, 1.40f, 0.178f, 0.045f, art.Bakelite);
                Box(dresser, $"Drawer pull {i + 1}", 0, y, -0.395f, 0.22f, 0.026f, 0.045f, art.Aluminum);
            }

            Transform tv = Group(dresser, "Woodgrain television", new Vector3(0.04f, 0.89f, 0.015f));
            tv.localRotation = Quaternion.Euler(0f, 9f, 0f);
            Box(tv, "CRT case", 0, 0.35f, 0f, 1.05f, 0.70f, 0.56f, art.Bakelite);
            Box(tv, "Front bezel", 0, 0.36f, -0.284f, 0.99f, 0.60f, 0.043f, art.Aluminum);
            Box(tv, "Rounded screen surround", -0.08f, 0.36f, -0.31f, 0.76f, 0.54f, 0.042f, art.Black);
            Box(tv, "Phosphor glass", -0.08f, 0.36f, -0.337f, 0.67f, 0.45f, 0.039f, art.Screen);
            for (int y = 0; y < 5; y++)
                Box(tv, $"Speaker slot {y + 1}", 0.39f, 0.19f + y * 0.058f, -0.313f, 0.09f, 0.015f, 0.012f, art.Black);
            Segment(tv, "Bent antenna", new Vector3(-0.15f, 0.70f, 0), new Vector3(-0.47f, 1.26f, 0.08f), 0.018f, art.Aluminum);
            Segment(tv, "Short antenna", new Vector3(-0.15f, 0.70f, 0), new Vector3(0.28f, 1.15f, 0), 0.014f, art.Aluminum);

            Window(room);
            FamilyFrames(room);
            Table(room);
            for (int i = 0; i < 3; i++)
            {
                Chair(room, -0.42f + i * 0.98f, 1.84f, 0f);
                Chair(room, -0.51f + i * 0.98f, -0.55f, 180f + (i == 0 ? 13f : 0f));
            }
            Chair(room, 2.46f, 0.60f, 92f);

            Point(room, "Television spill", new Vector3(2.81f, 1.29f, 2.12f), "#9DC5B9", 0.47f, 3.0f);
            Point(room, "Window spill", new Vector3(-2.87f, 2.10f, 3.00f), "#8BA5C5", 1.26f, 5.2f);
            Point(room, "Sodium light in doorway", new Vector3(4.0f, 1.92f, 0.16f), "#BC9B70", 0.52f, 3.45f);
            return room;
        }

        private void Window(Transform room)
        {
            Transform window = Group(room, "Window and curtains", new Vector3(-2.91f, 1.95f, 3.26f));
            Box(window, "Window trim", 0, 0, 0, 1.94f, 1.34f, 0.10f, art.Wood);
            Box(window, "Night glass", 0, 0.03f, -0.061f, 1.71f, 1.08f, 0.024f, art.DullGlass);
            Box(window, "Meeting rail", 0, 0.05f, -0.087f, 1.73f, 0.044f, 0.035f, art.Cream);
            Box(window, "Upright", 0, 0.03f, -0.09f, 0.051f, 1.1f, 0.039f, art.Cream);
            Box(window, "Sill", 0, -0.68f, -0.11f, 2.04f, 0.076f, 0.31f, art.Cream);
            for (int i = 0; i < 7; i++)
            {
                float drift = (i % 3 - 1) * 0.022f;
                Box(window, $"Curtain fold L{i + 1}", -1.02f + 0.085f * i, -0.08f, -0.14f + drift, 0.12f, 1.61f, 0.095f, art.Charcoal);
                Box(window, $"Curtain fold R{i + 1}", 0.54f + 0.085f * i, -0.08f, -0.14f - drift, 0.12f, 1.58f, 0.095f, art.Burgundy);
            }
            Segment(window, "Curtain rod", new Vector3(-1.22f, 0.72f, -0.16f), new Vector3(1.22f, 0.72f, -0.16f), 0.032f, art.Aluminum);
            for (int i = 0; i < 9; i++)
                Box(window, "Radiator fin", -0.40f + i * 0.10f, -1.59f, -0.07f, 0.074f, 0.50f, 0.22f, art.Cream);
        }

        private void FamilyFrames(Transform room)
        {
            Frame(room, -1.02f, 1.92f, 3.30f, 0.63f, 0.50f, -4f, art.Photo);
            Frame(room, -0.23f, 2.14f, 3.30f, 0.46f, 0.58f, 6f, art.PhotoB);
            Frame(room, 0.45f, 1.86f, 3.30f, 0.74f, 0.55f, 2f, art.Photo);
            Frame(room, 1.02f, 2.19f, 3.30f, 0.34f, 0.35f, -2f, art.PhotoB);
            Frame(room, 1.52f, 1.73f, 3.30f, 0.41f, 0.36f, -7f, art.Photo);
            for (int i = 0; i < 11; i++)
            {
                float x = Mathf.Lerp(-1.62f, 2.35f, i / 10f);
                float y = 2.68f - 0.23f * Mathf.Sin(i * 0.314f);
                Transform pennant = Group(room, $"Paper pennant {i + 1}", new Vector3(x, y, 3.29f));
                pennant.localRotation = Quaternion.Euler(0, 0, (i - 5) * 2f);
                Box(pennant, "Folded paper", 0, -0.04f, 0, 0.15f, 0.213f, 0.013f, i % 2 == 0 ? art.Paper : art.Burgundy);
                Box(pennant, "Paper point", 0, -0.13f, 0, 0.108f, 0.108f, 0.015f, i % 2 == 0 ? art.Paper : art.Burgundy)
                    .localRotation = Quaternion.Euler(0, 0, 45f);
            }
        }

        private void Frame(Transform parent, float x, float y, float z, float w, float h, float angle, Material picture)
        {
            Transform frame = Group(parent, "Family photograph", new Vector3(x, y, z));
            frame.localRotation = Quaternion.Euler(0, 0, angle);
            Box(frame, "Walnut frame", 0, 0, 0, w, h, 0.055f, art.Wood);
            Box(frame, "Paper mat", 0, 0, -0.035f, w - 0.052f, h - 0.05f, 0.011f, art.Paper);
            Box(frame, "Sepia print", 0, 0, -0.043f, w - 0.105f, h - 0.10f, 0.008f, picture);
        }

        private void Table(Transform room)
        {
            Transform table = Group(room, "Birthday table", new Vector3(0.55f, 0f, 0.71f));
            Box(table, "Solid walnut tabletop", 0, 0.748f, 0, 2.65f, 0.085f, 1.30f, art.Wood);
            Box(table, "Table cloth", 0, 0.801f, 0, 2.55f, 0.025f, 1.20f, art.Cloth);
            Box(table, "Cloth over front edge", 0, 0.743f, -0.643f, 2.50f, 0.13f, 0.018f, art.Cloth);
            Box(table, "Printed table runner", 0, 0.818f, -0.015f, 2.52f, 0.012f, 0.42f, art.Burgundy);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(table, "Square tapered leg", x * 1.17f, 0.365f, z * 0.53f, 0.105f, 0.73f, 0.105f, art.Wood);

            for (int i = 0; i < 3; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -0.98f + i * 0.94f;
                float z = side * 0.38f;
                Model(table, "Chipped plate", art.Plate, art.Cream, new Vector3(x, 0.817f, z), new Vector3(0.163f, 0.048f, 0.163f));
                Model(table, "Faceted glass", art.Tumbler, art.DullGlass, new Vector3(x + 0.22f, 0.817f, z - side * 0.16f), new Vector3(0.055f, 0.115f, 0.055f));
                Box(table, "Cutlery handle", x - 0.20f, 0.830f, z, 0.022f, 0.014f, 0.16f, art.Aluminum);
                Box(table, "Cutlery head", x - 0.20f, 0.831f, z + 0.065f, 0.043f, 0.009f, 0.068f, art.Aluminum);
                Box(table, "Folded paper napkin", x + 0.29f, 0.825f, z + 0.12f, 0.14f, 0.012f, 0.12f, art.Paper)
                    .localRotation = Quaternion.Euler(0, 33f * side, 0);
            }

            Transform cake = Group(table, "Birthday cake and candles", new Vector3(0.34f, 0.835f, 0.04f));
            cake.localScale = Vector3.one * .86f;
            Model(cake, "Cake stand", art.Plate, art.Cream, Vector3.zero, new Vector3(0.30f, 0.08f, 0.30f));
            Model(cake, "Layer cake", art.Cake, art.Frosting, new Vector3(0f, 0.043f, 0), new Vector3(0.245f, 0.16f, 0.245f));
            Model(cake, "Icing top", art.Cake, art.Cream, new Vector3(0f, 0.188f, 0), new Vector3(0.252f, 0.042f, 0.252f));
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Shape(cake, "Icing bead", PrimitiveType.Sphere, art.Frosting,
                    new Vector3(0.22f * Mathf.Cos(angle), 0.225f, 0.22f * Mathf.Sin(angle)), Vector3.one * 0.043f);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.075f;
                float z = (i % 2 == 0 ? -0.045f : 0.042f);
                float top = 0.32f + (i % 3) * 0.023f;
                Segment(cake, "Birthday candle", new Vector3(x, 0.21f, z), new Vector3(x, top, z), 0.016f, art.Cream);
                Shape(cake, "Candle flame", PrimitiveType.Sphere, art.Ember, new Vector3(x, top + 0.021f, z),
                    new Vector3(0.019f, 0.052f, 0.017f));
            }
            Point(cake, "Candle light", new Vector3(0.01f, 0.39f, -0.025f), "#FFAC5B", 0.25f, 1.38f);

            Transform lamp = Group(table, "Old table lamp", new Vector3(-1.04f, 0.832f, .12f));
            lamp.localScale = Vector3.one * .74f;
            Model(lamp, "Bakelite lamp foot", art.Cake, art.Bakelite, Vector3.zero, new Vector3(0.139f, 0.043f, 0.139f));
            Segment(lamp, "Brass stem", new Vector3(0, 0.025f, 0), new Vector3(0, 0.56f, 0), 0.042f, art.Aluminum);
            Model(lamp, "Amber fabric shade", art.Shade, art.Lampshade, new Vector3(0, 0.38f, 0), new Vector3(0.28f, 0.27f, 0.28f));
            Point(lamp, "Lamp key", new Vector3(0.0f, 0.35f, 0.0f), "#FFD09A", 1.38f, 2.25f);
            Point(room, "Soft bounce above the table", new Vector3(0.55f, 2.52f, 0.39f), "#E5BC96", .49f, 4.6f);
        }

        private void Chair(Transform room, float x, float z, float rotation)
        {
            Transform chair = Group(room, "Walnut dining chair", new Vector3(x, 0f, z));
            chair.localRotation = Quaternion.Euler(0, rotation, 0);
            Box(chair, "Padded seat", 0, 0.46f, 0, 0.51f, 0.09f, 0.45f, art.Burgundy);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(chair, "Front leg", s * 0.215f, 0.22f, -0.18f, 0.067f, 0.45f, 0.065f, art.Wood);
                Box(chair, "Back upright", s * 0.215f, 0.49f, 0.19f, 0.067f, 0.99f, 0.065f, art.Wood);
            }
            Box(chair, "Back top rail", 0, 0.965f, 0.19f, 0.50f, 0.10f, 0.085f, art.Wood);
            for (int i = -1; i <= 1; i++)
                Box(chair, "Back slat", i * 0.105f, 0.746f, 0.19f, 0.057f, 0.34f, 0.052f, art.Wood);
            Box(chair, "Seat rail", 0, 0.57f, 0.19f, 0.47f, 0.052f, 0.058f, art.Wood);
        }

        public Transform Hall()
        {
            Transform hall = Group(null, "Apartment · narrow hallway");
            Box(hall, "Hall floor", 6.42f, -0.10f, 0, 3.74f, 0.2f, 1.8f, art.Floor);
            Box(hall, "Hall ceiling", 6.42f, 2.83f, 0, 3.74f, 0.13f, 1.8f, art.Plaster);
            foreach (float z in new[] { -0.88f, 0.88f })
            {
                Box(hall, "Hall wall", 6.42f, 1.37f, z, 3.74f, 2.74f, 0.13f, art.HallPaint);
                Box(hall, "Hall skirting", 6.42f, 0.09f, z * 0.88f, 3.74f, 0.18f, 0.078f, art.Wood);
            }
            Box(hall, "Old coat rail", 6.58f, 1.69f, 0.78f, 1.18f, 0.14f, 0.08f, art.Wood);
            for (int i = 0; i < 4; i++)
                Box(hall, "Coat hook", 6.14f + i * 0.29f, 1.7f, 0.70f, 0.043f, 0.073f, 0.10f, art.Aluminum);
            Box(hall, "Ceiling bulb mount", 6.36f, 2.65f, 0, 0.42f, 0.11f, 0.22f, art.Cream);
            Box(hall, "Ceiling light diffuser", 6.36f, 2.57f, 0, 0.34f, 0.07f, 0.18f, art.Lampshade);
            Light ceilingLight = Point(hall, "Weak hallway ceiling light",
                new Vector3(6.36f, 2.45f, 0.0f), "#D1AB7E", 1.34f, 4.0f, true);
            ceilingLight.type = LightType.Spot;
            ceilingLight.spotAngle = 124f;
            ceilingLight.innerSpotAngle = 105f;
            ceilingLight.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return hall;
        }

        public Transform Bedroom(out Transform doorPivot, out Transform reflectionHead)
        {
            Transform room = Group(null, "Apartment · bedroom");
            Box(room, "Bedroom linoleum", 10.63f, -0.10f, 0, 4.64f, 0.2f, 4.70f, art.Floor);
            Box(room, "Ceiling", 10.63f, 2.90f, 0, 4.64f, 0.16f, 4.72f, art.Plaster);
            Box(room, "Near wall", 10.63f, 1.42f, -2.33f, 4.64f, 2.84f, 0.14f, art.HallPaint);

            foreach (float wallX in new[] { 8.31f, 12.94f })
            {
                Box(room, "Door wall lower side", wallX, 1.42f, -1.59f, 0.15f, 2.84f, 1.53f, art.HallPaint);
                Box(room, "Door wall upper side", wallX, 1.42f, 1.59f, 0.15f, 2.84f, 1.53f, art.HallPaint);
                Box(room, "Door lintel wall", wallX, 2.52f, 0, 0.15f, 0.64f, 1.69f, art.HallPaint);
                SideDoorFrame(room, wallX, 0f, 0.79f, 2.19f);
            }

            Box(room, "Mirror wall left", 8.97f, 1.42f, 2.33f, 1.33f, 2.84f, 0.14f, art.HallPaint);
            Box(room, "Mirror wall right", 11.83f, 1.42f, 2.33f, 2.24f, 2.84f, 0.14f, art.HallPaint);
            float mirrorX = 10.11f;
            Box(room, "Below mirror", mirrorX, 0.51f, 2.33f, 0.98f, 1.02f, 0.14f, art.HallPaint);
            Box(room, "Above mirror", mirrorX, 2.58f, 2.33f, 0.98f, 0.52f, 0.14f, art.HallPaint);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(room, "Mirror frame side", mirrorX + side * 0.476f, 1.65f, 2.237f, 0.118f, 1.33f, 0.15f, art.Wood);
                Box(room, "Mirror frame cap", mirrorX, 1.65f + side * 0.639f, 2.237f, 1.04f, 0.107f, 0.15f, art.Wood);
                Box(room, "Mirror inset side", mirrorX + side * 0.49f, 1.64f, 2.67f, 0.11f, 1.31f, 0.78f, art.MirrorBack);
            }
            Box(room, "Mirror well back", mirrorX, 1.65f, 3.10f, 1.03f, 1.32f, 0.10f, art.MirrorBack);
            Box(room, "Mirror dust line", mirrorX + 0.31f, 1.66f, 2.16f, 0.005f, 1.18f, 0.012f, art.Aluminum)
                .localRotation = Quaternion.Euler(0, 0, 9f);
            Transform reflection = Character(room, "Reflection double", new Vector3(mirrorX + 0.06f, -0.018f, 2.82f), 0f, art.HeroFabric, false, out reflectionHead);
            reflection.localScale = new Vector3(0.98f, 1.04f, 1f);
            Point(room, "Mirror well bounce", new Vector3(10.21f, 1.98f, 2.48f), "#A4B8AC", 0.59f, 1.31f);

            Box(room, "Bed frame", 11.67f, 0.29f, -1.35f, 1.91f, 0.28f, 1.10f, art.Wood);
            Box(room, "Sagging mattress", 11.67f, 0.49f, -1.35f, 1.86f, 0.25f, 1.07f, art.Cream);
            Box(room, "Rumpled blanket", 11.87f, 0.65f, -1.37f, 1.42f, 0.11f, 1.10f, art.Burgundy);
            Box(room, "Pillow", 10.99f, 0.68f, -1.36f, 0.39f, 0.13f, 0.76f, art.Cloth)
                .localRotation = Quaternion.Euler(0f, -6f, 0f);
            Box(room, "Cable trunk", 9.08f, 0.36f, 1.45f, 0.66f, 0.48f, 0.69f, art.Bakelite);
            Box(room, "Paper on trunk", 9.11f, 0.61f, 1.34f, 0.23f, 0.021f, 0.26f, art.Paper);
            Frame(room, 11.72f, 1.83f, 2.20f, 0.55f, 0.68f, -4f, art.PhotoB);

            doorPivot = Group(room, "Door pivot · animated", new Vector3(12.88f, 0f, -0.735f));
            Box(doorPivot, "Wooden door", 0, 1.10f, 0.735f, 0.075f, 2.14f, 1.45f, art.Wood);
            Box(doorPivot, "Recessed upper panel", -0.043f, 1.47f, 0.735f, 0.022f, 0.81f, 1.17f, art.Bakelite);
            Box(doorPivot, "Recessed lower panel", -0.043f, 0.60f, 0.735f, 0.022f, 0.68f, 1.17f, art.Bakelite);
            Box(doorPivot, "Latch rosette", -0.048f, 1.06f, 1.30f, 0.025f, 0.19f, 0.072f, art.Aluminum);
            Box(doorPivot, "Door handle", -0.095f, 1.08f, 1.258f, 0.078f, 0.041f, 0.14f, art.Aluminum);
            Point(room, "Cold bedroom practical", new Vector3(10.98f, 2.64f, 0.77f), "#ABBFB3", 1.48f, 4.25f, true);
            Point(room, "Bed bounce", new Vector3(10.40f, 1.06f, -1.29f), "#B8977C", 0.40f, 3.10f);
            return room;
        }

        public Transform ImpossiblePassage()
        {
            Transform passage = Group(null, "Impossible passage · repeated frames");
            Box(passage, "Sloping floor", 22.05f, -0.17f, 0, 18.3f, 0.22f, 1.65f, art.CorridorPaint)
                .localRotation = Quaternion.Euler(0, 0, -1.3f);
            Box(passage, "High dark ceiling", 22.05f, 3.08f, 0, 18.3f, 0.21f, 1.64f, art.Black);
            Box(passage, "Blind left wall", 22.05f, 1.50f, 0.79f, 18.3f, 3.10f, 0.15f, art.CorridorPaint);
            Box(passage, "Blind right wall", 22.05f, 1.50f, -0.79f, 18.3f, 3.10f, 0.15f, art.CorridorPaint);
            Box(passage, "Far black", 31.18f, 1.50f, 0, 0.20f, 3.13f, 1.65f, art.Black);
            for (int i = 0; i < 9; i++)
            {
                float x = 14.11f + i * 1.86f;
                Transform frame = Group(passage, $"Repeated jamb {i + 1}", new Vector3(x, 0.02f * i, 0));
                frame.localRotation = Quaternion.Euler(i * 2.8f, 0, 0);
                SideDoorFrame(frame, 0, 0, 0.62f - i * 0.022f, 2.26f + 0.04f * i);
                if (i % 3 == 0)
                    Point(frame, "Distant practical", new Vector3(0.22f, 2.29f, 0), "#79AEAA", 0.88f / (1 + i * 0.15f), 4.9f);
            }
            return passage;
        }

        public Transform Character(Transform parent, string role, Vector3 position, float facing, Material clothing,
            bool seated, out Transform head)
        {
            Transform root = Group(parent, role, position);
            root.localRotation = Quaternion.Euler(0, facing, 0);
            float pelvis = seated ? 0.53f : 0.88f;
            Model(root, "Torso", art.FacialPlanes, clothing, new Vector3(0, pelvis, 0), new Vector3(0.27f, 0.56f, 0.168f));
            Box(root, "Sweater hem", 0, pelvis + 0.035f, 0, 0.347f, 0.105f, 0.25f, clothing);
            Segment(root, "Neck", new Vector3(0, pelvis + 0.45f, 0), new Vector3(0, pelvis + 0.58f, 0), 0.119f, art.Skin);
            head = Group(root, "Head pivot", new Vector3(0, pelvis + 0.525f, 0.002f));
            Model(head, "Face planes", art.FacialPlanes, art.Skin, Vector3.zero, new Vector3(0.137f, 0.293f, 0.115f));
            Shape(head, "Hair silhouette", PrimitiveType.Sphere, art.Hair, new Vector3(0, 0.224f, 0.044f), new Vector3(0.261f, 0.175f, 0.246f));
            Box(head, "Shadow under brow", 0, 0.166f, -0.089f, 0.177f, 0.028f, 0.044f, art.Charcoal);
            Shape(head, "Nose plane", PrimitiveType.Cube, art.Skin, new Vector3(0, 0.125f, -0.108f), new Vector3(0.038f, 0.070f, 0.044f))
                .localRotation = Quaternion.Euler(-14f, 0, 0);
            Box(head, "Mouth plane", 0, 0.088f, -0.090f, 0.067f, 0.015f, 0.031f, art.Hair);
            for (int side = -1; side <= 1; side += 2)
            {
                string sideName = side < 0 ? "Left" : "Right";
                float x = side * 0.24f;
                float shift = seated ? 0.19f : 0.02f;
                Vector3 shoulder = new Vector3(x * 0.86f, pelvis + 0.394f, 0);
                Vector3 elbow = new Vector3(x * 1.16f, pelvis + 0.115f, -0.031f);
                Vector3 wrist = new Vector3(x, pelvis + 0.05f, -0.084f - shift);
                Segment(root, $"{sideName} sleeve", shoulder, elbow, 0.148f, clothing);
                Segment(root, $"{sideName} forearm", elbow, wrist, 0.117f, clothing);
                Shape(root, $"{sideName} hand", PrimitiveType.Sphere, art.Skin, wrist + new Vector3(0, -0.046f, -0.028f),
                    new Vector3(0.083f, 0.132f, 0.085f));

                Transform leg = Group(root, $"{sideName} leg pivot", new Vector3(x * 0.45f, pelvis, 0.02f));
                Vector3 knee = new Vector3(side * 0.018f, seated ? -0.015f : -0.43f, seated ? -0.39f : -0.019f);
                Vector3 ankle = new Vector3(side * 0.018f, 0.07f - pelvis, seated ? -0.43f : 0f);
                Segment(leg, "Trouser thigh", Vector3.zero, knee, 0.175f, art.Charcoal);
                Segment(leg, "Trouser leg", knee, ankle, 0.145f, art.Charcoal);
                Box(leg, "Shoe", ankle.x, ankle.y - 0.021f, ankle.z - 0.047f, 0.148f, 0.093f, 0.241f, art.Bakelite);
            }
            return root;
        }

        public void SideDoorFrame(Transform parent, float x, float z, float halfWidth, float height)
        {
            Box(parent, "Door frame near jamb", x, height * 0.5f, z - halfWidth, 0.21f, height, 0.102f, art.Wood);
            Box(parent, "Door frame far jamb", x, height * 0.5f, z + halfWidth, 0.21f, height, 0.102f, art.Wood);
            Box(parent, "Door frame lintel", x, height, z, 0.21f, 0.108f, 2f * halfWidth + 0.08f, art.Wood);
        }

        public static Transform Group(Transform parent, string name, Vector3 position = default)
        {
            Transform item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.localPosition = position;
            return item;
        }

        public static Transform Box(Transform parent, string name, float x, float y, float z, float w, float h, float d, Material material) =>
            Shape(parent, name, PrimitiveType.Cube, material, new Vector3(x, y, z), new Vector3(w, h, d));

        public static Transform Shape(Transform parent, string name, PrimitiveType type, Material material, Vector3 position, Vector3 scale)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape.transform;
        }

        public static Transform Model(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            Transform item = Group(parent, name, position);
            item.localScale = scale;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return item;
        }

        public static void Segment(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material material)
        {
            Transform segment = Shape(parent, name, PrimitiveType.Cylinder, material, (from + to) * 0.5f,
                new Vector3(thickness, Vector3.Distance(from, to) * 0.5f, thickness));
            segment.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        public static Light Point(Transform parent, string name, Vector3 position, string color, float intensity, float range, bool shadows = false)
        {
            Light light = Group(parent, name, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = PrototypeArt.Hex(color);
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Hard : LightShadows.None;
            light.shadowStrength = 0.9f;
            return light;
        }
    }
}
