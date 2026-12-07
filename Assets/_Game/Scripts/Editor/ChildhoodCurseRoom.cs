using FamilyPortrait.Childhood;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string CurseRoomId = "curse-faded-mirror";

        private static void AuthorCurseMirror(Transform interior)
        {
            var root = Node(interior, "Tarnished bargain mirror", new Vector3(.62f, 0f, 1.22f));
            var tilt = Node(root, "Mirror tilt", new Vector3(0f, .47f, 0f));
            tilt.localRotation = Quaternion.Euler(-52f, 0f, 0f);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PropArt + "Personal/HandMirror.fbx");
            if (source == null)
                throw new System.InvalidOperationException("The bargain mirror model is missing.");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, tilt);
            model.transform.localScale *= 4.2f;
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = LayerMask.NameToLayer("EnvironmentDecoration");

            var spill = Node(root, "Violet mirror spill", new Vector3(.03f, 1.21f, -.27f)).gameObject.AddComponent<Light>();
            spill.type = LightType.Point;
            spill.color = new Color(.52f, .37f, .88f);
            spill.range = 3.45f;
            spill.intensity = 2.45f;
            spill.shadows = LightShadows.None;
            var serialized = new SerializedObject(root.gameObject.AddComponent<CurseMirror>());
            serialized.FindProperty("offerLight").objectReferenceValue = spill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
