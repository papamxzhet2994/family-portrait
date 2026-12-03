using System;
using System.Collections.Generic;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;

namespace FamilyPortrait.Editor
{
    internal sealed class FamilyActor
    {
        public enum Role { Mother, Father, Aunt, Uncle }

        public Transform Root { get; private set; }
        public Transform Head { get; private set; }
        public Transform Jaw { get; private set; }
        public Transform LeftArm { get; private set; }
        public Transform RightArm { get; private set; }
        public Transform LeftElbow { get; private set; }
        public Transform RightElbow { get; private set; }
        public Transform LeftLeg { get; private set; }
        public Transform RightLeg { get; private set; }
        public Transform LeftKnee { get; private set; }
        public Transform RightKnee { get; private set; }
        public Transform SmileNeutral { get; private set; }
        public Transform SmileMild { get; private set; }
        public Transform SmileFixed { get; private set; }

        private readonly Role role;
        private readonly PrototypeArt art;
        private readonly Material skin;

        private FamilyActor(Transform parent, Role role, Vector3 position, float facing, PrototypeArt art)
        {
            this.role = role;
            this.art = art;
            Texture skinGrain = art.Skin.GetTexture("_BaseMap");
            string skinColor = role switch
            {
                Role.Mother => "#C6A094", Role.Father => "#B18D73",
                Role.Aunt => "#BF927B", _ => "#BB9C83"
            };
            skin = IntroArtAssets.Material($"{role} skin", skinColor, skinGrain);
            Root = Group(parent, role.ToString(), position);
            Root.localRotation = Quaternion.Euler(0, facing, 0);
            Root.localScale = role switch
            {
                Role.Mother => new Vector3(.94f, .966f, 1f),
                Role.Father => new Vector3(1.13f, 1.044f, 1.07f),
                Role.Aunt => new Vector3(1.015f, .940f, 1.03f),
                _ => new Vector3(1.01f, 1.019f, .99f)
            };
        }

        public static FamilyActor Create(Transform parent, Role role, Vector3 position, float facing, PrototypeArt art)
        {
            var actor = new FamilyActor(parent, role, position, facing, art);
            actor.Body();
            actor.Face();
            actor.SetSeated(true);
            return actor;
        }

        public void SetSeated(bool seated)
        {
            Vector3 position = Root.localPosition;
            position.y = seated ? -.355f : 0f;
            Root.localPosition = position;
            LeftLeg.localRotation = Quaternion.Euler(seated ? 83f : 0f, seated ? -9f : 0f, 0f);
            RightLeg.localRotation = Quaternion.Euler(seated ? 83f : 0f, seated ? 7f : 0f, 0f);
            LeftKnee.localRotation = Quaternion.Euler(seated ? -81f : 0f, 0f, 0f);
            RightKnee.localRotation = Quaternion.Euler(seated ? -81f : 0f, 0f, 0f);
            LeftArm.localRotation = Quaternion.Euler(seated ? 18f : 4f, -7f, seated ? -7f : -6f);
            RightArm.localRotation = Quaternion.Euler(seated ? 19f : 3f, 7f, seated ? 8f : 6f);
            LeftElbow.localRotation = Quaternion.Euler(seated ? 66f : 9f, -9f, 0f);
            RightElbow.localRotation = Quaternion.Euler(seated ? 68f : 8f, 9f, 0f);
        }

        private void Body()
        {
            var wardrobe = new FamilyWardrobe(Root, role, skin, art);
            wardrobe.Torso();
            LeftArm = wardrobe.Arm(-1, out Transform leftElbow);
            RightArm = wardrobe.Arm(1, out Transform rightElbow);
            LeftElbow = leftElbow;
            RightElbow = rightElbow;
            LeftLeg = wardrobe.Leg(-1, out Transform leftKnee);
            RightLeg = wardrobe.Leg(1, out Transform rightKnee);
            LeftKnee = leftKnee;
            RightKnee = rightKnee;
        }

        private void Face()
        {
            Head = Group(Root, "Head", new Vector3(0, 1.427f, .020f));
            Head.localScale = role switch
            {
                Role.Mother => new Vector3(.94f, 1f, 1f),
                Role.Father => new Vector3(1.055f, .99f, 1.025f),
                Role.Aunt => new Vector3(1.012f, .98f, 1f),
                _ => new Vector3(.95f, 1.057f, 1.02f)
            };
            (Jaw, SmileNeutral, SmileMild, SmileFixed) = new FamilyPortraitHead(role, art, skin).Build(Head);
        }

        public static Mesh Rings(int sides, params (float y, float width, float depth, float x, float z)[] rings)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            int row = sides + 1;
            for (int r = 0; r < rings.Length; r++)
            {
                var (y, width, depth, x, z) = rings[r];
                for (int i = 0; i <= sides; i++)
                {
                    float u = i / (float)sides;
                    float angle = 2f * Mathf.PI * u;
                    vertices.Add(new Vector3(x + width * Mathf.Sin(angle), y, z - depth * Mathf.Cos(angle)));
                    uvs.Add(new Vector2(u, r / (float)(rings.Length - 1)));
                }
                if (r == 0)
                    continue;

                int bottom = (r - 1) * row;
                int top = r * row;
                for (int i = 0; i < sides; i++)
                {
                    if (rings[r - 1].width > 0f || rings[r - 1].depth > 0f)
                        faces.AddRange(new[] { bottom + i, top + i, bottom + i + 1 });
                    if (width > 0f || depth > 0f)
                        faces.AddRange(new[] { bottom + i + 1, top + i, top + i + 1 });
                }
            }
            Mesh mesh = MakeMesh(vertices, uvs, faces);
            Vector3[] normals = mesh.normals;
            for (int r = 0; r < rings.Length; r++)
            {
                int first = r * row;
                int last = first + sides;
                Vector3 seam = (normals[first] + normals[last]).normalized;
                normals[first] = seam;
                normals[last] = seam;
            }
            mesh.normals = normals;
            return mesh;
        }

        private static Mesh MakeMesh(List<Vector3> vertices, List<Vector2> uvs, List<int> faces)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
