using System;
using System.Collections.Generic;
using FamilyPortrait.Controls;
using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private const string StoryThresholdId = "childhood-ii-threshold";
        private const string StoryEpilogueId = "after-childhood-ii";
        private static readonly string[] StoryAnchorIds =
        {
            "behind-the-door", "her-empty-room", "the-comparison", "dont-tell-dad",
            "the-first-headphones", "nobody-asked-me", "another-birthday", "stay-a-little-longer"
        };
        private static readonly string[][] StoryPreferredRooms =
        {
            new[] { "ch2-stretched-hall", "ch2-landing", "ch2-disconnected-room" },
            new[] { "ch2-double-bedroom", "ch2-nursery-after", "ch2-nursery-stage" },
            new[] { "ch2-static-archive", "ch2-television-tide", "ch2-sideways-kitchen" },
            new[] { "ch2-drawing-wall", "ch2-unwound-toyroom", "ch2-nursery-stage" },
            new[] { "ch2-disconnected-room", "ch2-unclaimed-gifts", "ch2-static-archive" },
            new[] { "ch2-turning-table", "ch2-crooked-clockwall", "ch2-sideways-kitchen" },
            new[] { "ch2-faded-projection", "ch2-overgrown-frames", "ch2-negative-darkroom" },
            new[] { "ch2-folded-luggage", "ch2-linen-canyon", "ch2-stretched-hall" }
        };

        // This is a fixed authored assignment for a given layout rather than a pool draw.
        // Old saves therefore get the same anchors after every Continue without adding unsafe
        // fields to the room snapshot or changing the validated generation signature.
        internal static int[] PlanStoryRooms(FloorLayout layout)
        {
            var assignment = new int[StoryAnchorIds.Length];
            if (layout == null || layout.Rooms.Count == 0)
            {
                Array.Fill(assignment, -1);
                return assignment;
            }
            var load = new int[layout.Rooms.Count];
            for (int memory = 0; memory < assignment.Length; memory++)
            {
                int best = -1;
                long bestScore = long.MinValue;
                foreach (var room in layout.Rooms)
                {
                    if (room.Id == layout.Routes.DangerRoomId || room.Id == layout.Routes.RareEventRoomId ||
                        room.Kind is not (RoomKind.Start or RoomKind.Combat or RoomKind.Treasure or RoomKind.Event) ||
                        layout.SpecialRooms.KindFor(room.Id) != ChildhoodIISpecialRoomKind.None)
                        continue;
                    // Prefer a fitting authored room, but avoid putting several anchors
                    // in the same one if this seed has another ordinary room available.
                    int theme = Array.IndexOf(StoryPreferredRooms[memory], room.Template.Identifier);
                    int score = (theme < 0 ? 0 : 12 - theme) - load[room.Id] * 24;
                    if (room.Kind == RoomKind.Start && memory != 0)
                        score -= 4;
                    uint tie = FloorRoutePlan.RollForRoom(layout.Seed, room.ContentSeed, 0x379F1EABu + (uint)memory);
                    long rank = ((long)score << 32) + tie;
                    if (rank <= bestScore)
                        continue;
                    best = room.Id;
                    bestScore = rank;
                }
                assignment[memory] = best;
                if (best >= 0)
                    load[best]++;
            }
            return assignment;
        }

        private sealed class StoryAnchor
        {
            internal string Id;
            internal GameObject Node;
            internal Transform Unread;
            internal Transform Read;
        }

        private readonly Dictionary<int, List<StoryAnchor>> storyAnchors = new();
        private readonly Dictionary<Color, Material> storyMaterials = new();
        private List<StoryAnchor> currentStoryAnchors;
        private int[] storyRoomAssignment;
        private Mesh storyCube;
        private bool storyLocked, storyPauseOnReturn, storyHadControl, storyThresholdPending;
        private float storyPreviousTimeScale;

        private void EnterStoryAnchors(Stage02Room room)
        {
            currentStoryAnchors = null;
            if (!IsSecondFloor || IsDemoCampaign || Floor?.Current is not FloorRoom selected)
                return;
            if (storyAnchors.TryGetValue(selected.Id, out currentStoryAnchors))
            {
                RefreshStoryAnchors();
                return;
            }
            storyRoomAssignment ??= PlanStoryRooms(Floor.Layout);
            var anchors = new List<StoryAnchor>();
            var occupied = new List<Vector3>();
            Vector2 size = Floor.RoomDimensions(selected);
            for (int i = 0; i < StoryAnchorIds.Length; i++)
            {
                if (storyRoomAssignment[i] != selected.Id || ChildhoodIIStory.Find(StoryAnchorIds[i]) == null)
                    continue;
                float quarter = i % 2 == 0 ? -.29f : .29f;
                Vector3 desired = new(size.x * quarter, 0f, size.y * (i % 4 < 2 ? .27f : -.25f));
                if (Floor.FindStoryAnchor(selected, desired, occupied) is not Vector3 position)
                    continue;
                occupied.Add(position);
                var node = new GameObject("Воспоминание: " + StoryAnchorIds[i]);
                node.transform.SetParent(room.transform, false);
                node.transform.position = position + Vector3.up * .016f;
                node.transform.rotation = Quaternion.Euler(0, i % 2 == 0 ? -14f : 17f, 0);
                var anchor = new StoryAnchor { Id = StoryAnchorIds[i], Node = node };
                DressStoryAnchor(anchor, i);
                anchors.Add(anchor);
            }
            storyAnchors[selected.Id] = currentStoryAnchors = anchors;
            RefreshStoryAnchors();
        }

        private void RefreshStoryAnchors()
        {
            if (currentStoryAnchors == null)
                return;
            bool cleared = current?.State == Stage02Room.Progress.Cleared;
            foreach (var anchor in currentStoryAnchors)
            {
                if (anchor.Node.activeSelf != cleared)
                    anchor.Node.SetActive(cleared);
                if (!cleared)
                    continue;
                bool known = ChildhoodIIStory.Discovered(anchor.Id);
                if (anchor.Unread.gameObject.activeSelf == known)
                    anchor.Unread.gameObject.SetActive(!known);
                if (anchor.Read.gameObject.activeSelf != known)
                    anchor.Read.gameObject.SetActive(known);
            }
        }

        private StoryAnchor NearbyStoryAnchor
        {
            get
            {
                if (storyLocked || currentStoryAnchors == null || combat?.CanControl != true ||
                    current?.State != Stage02Room.Progress.Cleared)
                    return null;
                StoryAnchor nearest = null;
                float best = 1.24f * 1.24f;
                var position = player.transform.position;
                foreach (var anchor in currentStoryAnchors)
                {
                    if (ChildhoodIIStory.Discovered(anchor.Id))
                        continue;
                    Vector3 delta = position - anchor.Node.transform.position;
                    float distance = delta.x * delta.x + delta.z * delta.z;
                    if (distance < best)
                    {
                        nearest = anchor;
                        best = distance;
                    }
                }
                return nearest;
            }
        }

        private string NearbyStoryAction => ChildhoodIIStory.Find(NearbyStoryAnchor?.Id)?.Prompt;

        private void TryInspectStoryAnchor()
        {
            if (NearbyStoryAnchor is StoryAnchor anchor)
                TryPresentStory(anchor.Id);
        }

        private bool TryPresentStory(string id, Action continuation = null)
        {
            if (storyLocked || leaving || IsDemoCampaign || Paused || Dead || Completed ||
                current?.State != Stage02Room.Progress.Cleared || ChildhoodIIStory.Discovered(id))
                return false;
            var canvas = hud.GetComponentInChildren<Canvas>();
            if (canvas == null || !ChildhoodIIStoryPlayer.TryPlay(canvas.transform, id, () =>
                {
                    if (this == null || !storyLocked)
                        return;
                    ReleaseStoryControl(true);
                    continuation?.Invoke();
                    if (storyPauseOnReturn && !leaving && !Completed && !Dead)
                        SetPaused(true);
                    storyPauseOnReturn = false;
                }, () =>
                {
                    if (this == null || !storyLocked)
                        return;
                    ReleaseStoryControl(true);
                    if (storyPauseOnReturn && !leaving && !Completed && !Dead)
                        SetPaused(true);
                    storyPauseOnReturn = false;
                }))
                return false;

            storyLocked = true;
            storyHadControl = combat.CanControl;
            storyPreviousTimeScale = Time.timeScale;
            combat.SetControlEnabled(false);
            GameControls.StopRumble();
            stageAudio?.CutScream();
            // The story player uses unscaled time; pause only simulation, never the existing music.
            Time.timeScale = 0f;
            ChildhoodIIStory.Discover(id);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
            FlushProfileLedger();
            RefreshStoryAnchors();
            return true;
        }

        private void ReleaseStoryControl(bool resume)
        {
            if (!storyLocked)
                return;
            storyLocked = false;
            Time.timeScale = storyPreviousTimeScale;
            if (resume && combat != null)
            {
                // A held skip/pause button can't pause or re-trigger the hatch upon dismissal.
                pauseReady = false;
                combat.SetControlEnabled(storyHadControl && !Paused && !leaving && !Dead && !Completed);
            }
        }

        private void ClearStoryArt()
        {
            foreach (var material in storyMaterials.Values)
                Destroy(material);
            if (storyCube != null)
                Destroy(storyCube);
        }

        private void DressStoryAnchor(StoryAnchor anchor, int index)
        {
            var umber = new Color(.26f, .20f, .16f);
            var soot = new Color(.12f, .14f, .15f);
            var paper = new Color(.77f, .66f, .48f);
            var ink = new Color(.32f, .27f, .20f);
            var red = new Color(.55f, .13f, .12f);
            var blue = new Color(.23f, .36f, .41f);
            var light = new Color(.94f, .66f, .28f);
            var root = anchor.Node.transform;
            anchor.Unread = new GameObject("След тёплого света").transform;
            anchor.Unread.SetParent(root, false);
            anchor.Read = new GameObject("Воспоминание раскрыто").transform;
            anchor.Read.SetParent(root, false);
            // Three irregular, warm marks are readable on cold tiles and don't look like a trap ring.
            StoryBlock(anchor.Unread, "Above dust 1", new Vector3(-.55f,.01f,-.21f),
                new Vector3(.13f,.012f,.026f), light, 12f);
            StoryBlock(anchor.Unread, "Above dust 2", new Vector3(-.45f,.01f,-.28f),
                new Vector3(.11f,.012f,.025f), light, 28f);
            StoryBlock(anchor.Unread, "Above dust 3", new Vector3(-.34f,.01f,-.32f),
                new Vector3(.085f,.012f,.02f), light, 39f);
            StoryBlock(anchor.Read, "Dust seam", new Vector3(0,.01f,-.27f),
                new Vector3(.43f,.012f,.019f), ink, 5f);

            switch (index)
            {
                case 0:
                    StoryBlock(root, "Apartment panel", new Vector3(0,.56f,0), new Vector3(.61f,1.08f,.072f), umber);
                    StoryBlock(root, "Frame top", new Vector3(0,1.12f,0), new Vector3(.74f,.067f,.12f), soot);
                    foreach (float x in new[] {-.36f,.36f})
                        StoryBlock(root, "Frame jamb", new Vector3(x,.56f,0), new Vector3(.065f,1.15f,.12f), soot);
                    StoryBlock(root, "Door latch", new Vector3(.23f,.58f,-.05f), new Vector3(.095f,.04f,.05f), paper);
                    StoryBlock(anchor.Unread, "Light under the door", new Vector3(0,.01f,-.08f),
                        new Vector3(.55f,.014f,.16f), light);
                    break;
                case 1:
                    StoryBlock(root, "Empty frame", new Vector3(0,.39f,.08f),
                        new Vector3(.81f,.75f,.07f), umber);
                    StoryBlock(root, "Faded wallpaper", new Vector3(0,.39f,.035f),
                        new Vector3(.68f,.63f,.025f), paper);
                    StoryBlock(root, "Bare ledge", new Vector3(0,.13f,-.085f),
                        new Vector3(.84f,.07f,.29f), ink);
                    StoryBlock(anchor.Read, "Forgotten hair clip", new Vector3(.12f,.18f,-.12f),
                        new Vector3(.2f,.035f,.055f), red, -32f);
                    break;
                case 2:
                    StoryBlock(root, "Recorder case", new Vector3(0,.102f,0),
                        new Vector3(.77f,.19f,.43f), soot);
                    StoryBlock(root, "Cassette window", new Vector3(.12f,.204f,.016f),
                        new Vector3(.36f,.02f,.25f), blue);
                    foreach (float x in new[] {.032f,.209f})
                        StoryBlock(root, "Reel", new Vector3(x,.218f,.017f), new Vector3(.09f,.016f,.085f), paper, 15f);
                    for (int n = 0; n < 4; n++)
                        StoryBlock(root, "Speaker slat", new Vector3(-.257f + n*.041f,.204f,0),
                            new Vector3(.017f,.018f,.26f), ink);
                    StoryBlock(anchor.Unread, "Recorder pilot", new Vector3(.28f,.22f,-.15f),
                        new Vector3(.044f,.017f,.033f), red);
                    break;
                case 3:
                    StoryPaper(root, paper, ink, blue, false);
                    break;
                case 4:
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        StoryBlock(root, "Red ear cup", new Vector3(.235f*sign,.072f,-.105f),
                            new Vector3(.23f,.13f,.28f), red, sign*12);
                        StoryBlock(root, "Foam cushion", new Vector3(.15f*sign,.083f,-.1f),
                            new Vector3(.13f,.12f,.22f), soot, sign*12);
                    }
                    Vector3 last = Vector3.zero;
                    for (int n = 0; n <= 8; n++)
                    {
                        float angle = n * Mathf.PI / 8f;
                        Vector3 point = new(.296f * Mathf.Cos(angle), .075f, -.06f + .38f * Mathf.Sin(angle));
                        if (n != 0)
                            StoryStroke(root, "Flexible headband", last, point, .055f, soot);
                        last = point;
                    }
                    StoryStroke(root, "Lead 1", new Vector3(.25f,.025f,-.23f), new Vector3(.38f,.025f,-.35f), .02f, soot);
                    StoryStroke(root, "Lead 2", new Vector3(.38f,.025f,-.35f), new Vector3(.32f,.025f,-.49f), .02f, soot);
                    StoryBlock(root, "Metal plug", new Vector3(.32f,.029f,-.51f), new Vector3(.026f,.027f,.08f), paper, 21f);
                    break;
                case 5:
                    StoryPaper(root, paper, ink, red, true);
                    break;
                case 6:
                    StoryBlock(root, "Family print frame", new Vector3(0,.055f,0), new Vector3(.85f,.1f,.60f), umber, -6);
                    StoryBlock(root, "Photo white border", new Vector3(0,.112f,0), new Vector3(.74f,.02f,.49f), paper, -6);
                    StoryBlock(root, "Unexposed print", new Vector3(0,.128f,.02f), new Vector3(.6f,.016f,.36f), soot, -6);
                    for (int n = 0; n < 4; n++)
                        StoryBlock(anchor.Read, "Figure develops", new Vector3((n-1.5f)*.135f,.145f,.015f),
                            new Vector3(.089f,.018f,n%2 == 0 ? .20f : .27f), n == 1 ? red : umber, n*6f-11f);
                    break;
                case 7:
                    StoryBlock(root, "Suitcase body", new Vector3(0,.185f,0), new Vector3(.76f,.34f,.50f), umber);
                    foreach (float x in new[] { -.265f, .265f })
                        StoryBlock(root, "Cross strap", new Vector3(x,.364f,0),
                            new Vector3(.09f,.028f,.53f), soot);
                    StoryBlock(root, "Folded handle", new Vector3(0,.22f,-.267f), new Vector3(.29f,.055f,.036f), ink);
                    StoryBlock(anchor.Read, "Paper luggage tag", new Vector3(.18f,.389f,.057f),
                        new Vector3(.17f,.025f,.26f), paper, 23f);
                    break;
            }
        }

        private void StoryPaper(Transform host, Color paper, Color ink, Color accent, bool ruled)
        {
            StoryBlock(host, "Bent paper", new Vector3(0,.035f,0), new Vector3(.71f,.032f,.59f), paper, -8f);
            if (ruled)
            {
                for (int n = 0; n < 4; n++)
                    StoryBlock(host, "Pencil timetable", new Vector3(-.04f,.054f,.10f - n*.081f),
                        new Vector3(.43f - (n%2)*.08f,.012f,.014f), ink, -8f);
                StoryStroke(host, "Red check down", new Vector3(.16f,.068f,.18f), new Vector3(.20f,.068f,.13f), .018f, accent);
                StoryStroke(host, "Red check up", new Vector3(.20f,.068f,.13f), new Vector3(.28f,.068f,.23f), .018f, accent);
            }
            else
            {
                foreach (float x in new[] {-.16f, .13f})
                {
                    var top = new Vector3(x,.066f,.11f);
                    var center = new Vector3(x,.066f,-.02f);
                    StoryBlock(host,"Child's head",top,new Vector3(.067f,.014f,.062f),accent,20f);
                    StoryStroke(host, "Child's back",top-Vector3.forward*.047f,center,.018f,ink);
                    StoryStroke(host, "Child's leg",center,center+new Vector3(.047f,0,-.11f),.016f,ink);
                    StoryStroke(host, "Child's leg",center,center+new Vector3(-.047f,0,-.11f),.016f,ink);
                }
            }
        }

        private void StoryStroke(Transform root, string caption, Vector3 start, Vector3 end, float width, Color color)
        {
            var shift = end - start;
            StoryBlock(root, caption, (start + end)*.5f, new Vector3(width, width, shift.magnitude),
                color, Mathf.Atan2(shift.x, shift.z) * Mathf.Rad2Deg);
        }

        private void StoryBlock(Transform root, string caption, Vector3 position, Vector3 scale, Color color, float yaw = 0f)
        {
            if (storyCube == null)
                storyCube = MakeStoryCube();
            var node = new GameObject(caption, typeof(MeshFilter), typeof(MeshRenderer));
            var transform = node.transform;
            transform.SetParent(root, false);
            transform.localPosition = position;
            transform.localScale = scale;
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            node.GetComponent<MeshFilter>().sharedMesh = storyCube;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (!storyMaterials.TryGetValue(color, out Material material))
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { color = color };
                material.SetFloat("_Smoothness", .14f);
                storyMaterials.Add(color, material);
            }
            renderer.sharedMaterial = material;
        }

        private static Mesh MakeStoryCube()
        {
            Vector3[] normals = { Vector3.forward, Vector3.back, Vector3.up, Vector3.down, Vector3.right, Vector3.left };
            var points = new Vector3[24];
            var triangles = new int[36];
            for (int face = 0; face < normals.Length; face++)
            {
                Vector3 normal = normals[face];
                Vector3 u = Vector3.Cross(Mathf.Abs(normal.y) > .5f ? Vector3.forward : Vector3.up, normal);
                Vector3 v = Vector3.Cross(normal, u);
                int start = face * 4, triangle = face * 6;
                points[start] = (normal - u - v) * .5f;
                points[start + 1] = (normal + u - v) * .5f;
                points[start + 2] = (normal + u + v) * .5f;
                points[start + 3] = (normal - u + v) * .5f;
                triangles[triangle] = start;
                triangles[triangle+1] = start+1;
                triangles[triangle+2] = start+2;
                triangles[triangle+3] = start;
                triangles[triangle+4] = start+2;
                triangles[triangle+5] = start+3;
            }
            var mesh = new Mesh { name = "Story fragment planes", vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
