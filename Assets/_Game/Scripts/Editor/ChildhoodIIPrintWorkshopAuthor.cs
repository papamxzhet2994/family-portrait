using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    // Prefab-only pass. The original interaction transforms and the gameplay colliders stay in place.
    internal static class ChildhoodIIPrintWorkshopAuthor
    {
        private const string Art = "Assets/_Game/Art/Environment/ChildhoodII/";
        private const string Folder = Art + "PrintWorkshop/";
        private const string Rooms = "Assets/_Game/Floors/ChildhoodII/Rooms/ch2-";

        [MenuItem("Family Portrait/CHILDHOOD II/Обновить мастерскую и подвесы")]
        public static void Bake()
        {
            foreach (var (id, name) in new[]
            {
                ("negative-darkroom", "Silver nitrate darkroom"),
                ("mirror-seam", "Loose silvering on the wall"),
                ("supply-counter", "Stall with weighted drawers"),
                ("static-archive", "Cold wall of CRT ghosts"),
                ("nursery-stage", "Ripped hanging stage flats")
            })
            {
                string path = Rooms + id + ".prefab";
                var room = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Apply(room.transform.Find(name));
                    if (!PrefabUtility.SaveAsPrefabAsset(room, path))
                        throw new InvalidOperationException(path);
                }
                finally { PrefabUtility.UnloadPrefabContents(room); }
            }
        }

        internal static void Apply(Transform group)
        {
            switch (group.name)
            {
                case "Silver nitrate darkroom":
                    Darkroom(group);
                    break;
                case "Stall with weighted drawers":
                    var cards = Named(group, "Stamped stock card");
                    for (int i = 0; i < cards.Length; i++)
                    {
                        Fit(cards[i], "Receipt");
                        cards[i].localPosition = new Vector3(i == 0 ? 2.56f : 5.017f, .984f, -4.64f);
                        cards[i].localScale = new Vector3(.35f, .46f, .12f);
                    }
                    Line(group.Find("Claims without owners"), "ShopLine", new(-3.76f, .84f, -5.46f), .44f);
                    break;
                case "Loose silvering on the wall":
                    var mirror = group.Find("Photographs reflected backwards");
                    mirror.localRotation = Quaternion.Euler(0, 180, 0);
                    Line(mirror, "MirrorLine", new(5.04f, .99f, -5.82f), .45f);
                    break;
                case "Cold wall of CRT ghosts":
                    foreach (var socket in Named(group, "Worn aerial socket"))
                    {
                        Fit(socket, "Aerial");
                        socket.localPosition = new Vector3(socket.localPosition.x, 1.736f, -5.02f);
                    }
                    foreach (var ticket in Named(group, "Hanging repair ticket"))
                        Line(ticket, "TicketLine", ticket.localPosition, .25f);
                    break;
                case "Ripped hanging stage flats":
                    var posts = Named(group, "Dented puppet mask stand");
                    var faces = Named(group, "Puppet's blank face");
                    for (int i = 0; i < posts.Length; i++)
                    {
                        int variant = Mathf.RoundToInt((faces[i].localPosition.y - .68f) / .17f);
                        Fit(posts[i], "MaskPost" + variant);
                        posts[i].localPosition = new Vector3(posts[i].localPosition.x, 0, -4.82f);
                        Fit(faces[i], "StageMask" + variant);
                    }
                    break;
            }
        }

        private static void Darkroom(Transform group)
        {
            foreach (var t in Named(group, "Bent rack support"))
                Fit(t, Mathf.Abs(t.localPosition.x + 3.83f) < .02f ? "WashBenchTall" : "WashBench");
            foreach (var t in Named(group, "Stained developing dish"))
                Fit(t, "EnamelBath");

            var wet = Named(group, "Unfinished print in bath");
            for (int i = 0; i < wet.Length; i++)
            {
                Fit(wet[i], "Print" + i);
                wet[i].localPosition = new Vector3(-4.6f + .77f * i, 1.292f, -4.54f);
                wet[i].localScale = new Vector3(.423f, .31f, .13f);
            }
            var fallen = Named(group, "Dropped silver nitrate print");
            for (int i = 0; i < fallen.Length; i++)
            {
                Fit(fallen[i], "Print" + ((i + 1) % 4));
                fallen[i].localPosition = new Vector3(fallen[i].localPosition.x, .0045f, fallen[i].localPosition.z);
            }
            var cabinets = Named(group, "Developing shelf brace");
            for (int i = 0; i < cabinets.Length; i++)
            {
                Fit(cabinets[i], "WetCabinet");
                if (i % 2 == 0)
                    Detail(cabinets[i], "Supplies", "Chemicals" + (i / 2), new(0, .725f, 0));
            }
            var large = group.Find("Large ruined negative");
            var proof = group.Find("Wall-sized proof");
            proof.localPosition = new Vector3(2.42f, 1.48f, -4.58f);
            Mount(large, 0);
            Mount(proof, 1);
            Line(group.Find("Wet contact sheets (west)"), "LongLine", new(-4.24f, 1.52f, -5.44f), .43f);
            Line(group.Find("Unlabelled contact sheets (east)"), "UpperLine", new(4.79f, 1.47f, -5.48f), .47f);
            Line(group.Find("Lower print wire"), "LowerLine", new(4.76f, .86f, -5.36f), .32f);
        }

        private static void Mount(Transform print, int number)
        {
            Fit(print, "Print" + number);
            Transform stand = Detail(print, "Proof stand", "ProofStand" + number, Vector3.zero);
            stand.localScale = new Vector3(1f / print.localScale.x, 1f / print.localScale.y, 1);
        }

        private static void Line(Transform rack, string model, Vector3 centre, float spacing)
        {
            rack.localPosition = centre;
            var rail = rack.Find("Iron wire");
            Fit(rail, model);
            rail.localPosition = new Vector3(0, .62f, 0);
            rail.localRotation = Quaternion.identity;
            var clips = Named(rack, "Twist of wire");
            for (int i = 0; i < clips.Length; i++)
            {
                float x = spacing * (i - (clips.Length - 1) * .5f);
                Fit(clips[i], "SpringClip");
                clips[i].localPosition = new Vector3(x, .62f, -.012f);
                var print = rack.Find("Torn print " + (i + 1));
                bool ticket = model == "TicketLine";
                Fit(print, ticket ? "Receipt" : "Print" + ((i + clips.Length) % 4));
                float h = ticket ? .31f : .385f + .046f * (i % 3);
                print.localScale = new Vector3(spacing * .807f, h, 1);
                print.localPosition = new Vector3(x, .567f - h * .5f, .006f);
                print.localRotation = Quaternion.Euler(0, (i % 4 - 1.5f) * 5, (i % 3 - 1) * 3);
            }
        }

        private static Transform[] Named(Transform root, string name) =>
            root.Cast<Transform>().Where(t => t.name == name).OrderBy(t => t.localPosition.x).ToArray();

        private static Transform Detail(Transform parent, string name, string model, Vector3 position)
        {
            var detail = parent.Find(name);
            if (!detail)
            {
                detail = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                detail.SetParent(parent, false);
            }
            detail.localPosition = position;
            Fit(detail, model);
            return detail;
        }

        private static void Fit(Transform t, string model)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + model + ".asset");
            bool photo = model.StartsWith("Print", StringComparison.Ordinal);
            var material = AssetDatabase.LoadAssetAtPath<Material>(photo ?
                Folder + "FP_ContactPrint.mat" : Art + "EverydayDetails/FP_Everyday.mat");
            if (!mesh || !material) throw new InvalidOperationException("Missing workshop asset " + model);
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = photo || model == "Receipt" ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }
    }
}
