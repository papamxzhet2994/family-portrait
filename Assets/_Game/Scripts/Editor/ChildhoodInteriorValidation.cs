using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        [MenuItem("Family Portrait/Stage 04/Validate Interior")]
        public static void Validate()
        {
            var models = LoadLibrary();
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            var variants = new Dictionary<string, HashSet<string>>();
            var instances = new Dictionary<string, RoomDressing>();
            var preview = new GameObject("Validate furnished rooms");
            try
            {
                foreach (Model model in models.Values)
                    ValidateModel(model, preview.transform);

                foreach (RoomTemplate template in config.Templates.Where(template => template.Environment != null))
                {
                    var room = Object.Instantiate(template.Environment, preview.transform);
                    var dressing = room.GetComponentInChildren<RoomDressing>(true);
                    if (dressing == null)
                        throw new InvalidOperationException($"{template.Identifier} has no interior.");
                    instances.Add(template.Identifier, dressing);
                    variants.Add(template.Identifier, new HashSet<string>());
                    ValidateMaterials(room);
                    ValidateCirculation(room, dressing.gameObject, template);
                }

                int roomCount = 0;
                for (int seed = -17; seed < 79; seed++)
                {
                    FloorLayout plan = FloorGenerator.Generate(config, seed);
                    FloorLayout repeat = FloorGenerator.Generate(config, seed);
                    var signatures = PlanSignature(plan);
                    foreach (FloorRoom room in plan.Rooms.Where(room => room.Kind != RoomKind.Start))
                    {
                        RoomDressing dressing = instances[room.Template.Identifier];
                        dressing.Apply(room.ContentSeed);
                        string variant = DressingSignature(dressing);
                        dressing.Apply(unchecked(room.ContentSeed + 197));
                        dressing.Apply(room.ContentSeed);
                        if (!StringComparer.Ordinal.Equals(variant, DressingSignature(dressing)))
                            throw new InvalidOperationException($"{room.Template.Identifier} is not deterministic at {seed}.");
                        variants[room.Template.Identifier].Add(variant);
                        roomCount++;
                    }
                    if (!signatures.SequenceEqual(PlanSignature(repeat)))
                        throw new InvalidOperationException($"Floor {seed} is not deterministic.");
                }
                int variable = variants.Values.Count(set => set.Count > 1);
                Debug.Log($"FP_STAGE04_VALIDATE seeds=96 roomVisits={roomCount} templates={instances.Count} " +
                    $"variableTemplates={variable} modelImports={models.Count} fourAisles=clear " +
                    $"maximumCompositions={variants.Values.Max(set => set.Count)}");
            }
            finally
            {
                Object.DestroyImmediate(preview);
            }
        }

        private static void ValidateModel(Model model, Transform reference)
        {
            GameObject instance = Object.Instantiate(model.Source, reference);
            try
            {
                ValidateMaterials(instance);
                Vector3 size = BoundsIn(instance, reference).size;
                if ((model.Size - size).sqrMagnitude > .018f * .018f)
                    throw new InvalidOperationException($"{model.Name} has imported size {size}, expected {model.Size} m.");
                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh mesh = filter.sharedMesh;
                    if (mesh == null || !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                        !mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                        throw new InvalidOperationException($"{model.Name} has no UV0 or normals.");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static IEnumerable<string> PlanSignature(FloorLayout plan) =>
            plan.Rooms.Select(room => $"{room.Id},{room.Cell},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}");

        private static string DressingSignature(RoomDressing room)
        {
            var slots = new SerializedObject(room).FindProperty("slots");
            var signature = new List<string>(slots.arraySize);
            for (int i = 0; i < slots.arraySize; i++)
            {
                SerializedProperty choices = slots.GetArrayElementAtIndex(i).FindPropertyRelative("choices");
                if (choices.arraySize < 2)
                    continue;
                GameObject active = null;
                for (int j = 0; j < choices.arraySize; j++)
                {
                    var model = (GameObject)choices.GetArrayElementAtIndex(j).objectReferenceValue;
                    if (!model.activeSelf)
                        continue;
                    if (active != null)
                        throw new InvalidOperationException($"Multiple models enabled for {model.transform.parent.name}.");
                    active = model;
                }
                if (active == null)
                    throw new InvalidOperationException($"An optional slot in {room.transform.parent.name} is empty.");
                signature.Add(active.name);
            }
            return string.Join("|", signature);
        }

        private static void ValidateMaterials(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
                if (material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader")
                    throw new InvalidOperationException($"Missing material or shader in {root.name}/{renderer.name}.");
        }

        private static void ValidateCirculation(GameObject room, GameObject dressing, RoomTemplate template)
        {
            BoxCollider[] blockers = dressing.GetComponentsInChildren<BoxCollider>(true);
            Physics.SyncTransforms();
            var center = room.transform.position;
            Vector3 low = center + Vector3.up * .32f;
            Vector3 high = center + Vector3.up * 1.18f;
            foreach (Vector3 point in template.EntryPoints)
            {
                Vector3 end = center + point;
                for (int step = 0; step <= 16; step++)
                {
                    var offset = Vector3.Lerp(Vector3.zero, end - center, step / 16f);
                    foreach (Collider blocker in blockers)
                    {
                        Vector3 foot = low + offset;
                        Vector3 head = high + offset;
                        if ((blocker.ClosestPoint(foot) - foot).sqrMagnitude < .35f * .35f ||
                            (blocker.ClosestPoint(head) - head).sqrMagnitude < .35f * .35f)
                            throw new InvalidOperationException($"{template.Identifier}/{blocker.name} obstructs an entry path.");
                    }
                }
            }

            foreach (Vector3 spawn in template.EnemySpawns.ToArray().Append(template.RewardPoint))
            {
                Vector3 point = spawn + low;
                foreach (Collider blocker in blockers)
                    if ((blocker.ClosestPoint(point) - point).sqrMagnitude < .62f * .62f)
                        throw new InvalidOperationException($"{template.Identifier}/{blocker.name} obstructs an encounter anchor.");
            }

            for (int i = 0; i < blockers.Length; i++)
            for (int j = i + 1; j < blockers.Length; j++)
            {
                BoxCollider first = blockers[i];
                BoxCollider second = blockers[j];
                if (Physics.ComputePenetration(first, first.transform.position, first.transform.rotation,
                        second, second.transform.position, second.transform.rotation, out _, out float depth) && depth > .036f)
                    throw new InvalidOperationException(
                        $"{template.Identifier} has intersecting obstacles {first.name}/{second.name} ({depth:F2} m).");
            }
        }
    }
}
