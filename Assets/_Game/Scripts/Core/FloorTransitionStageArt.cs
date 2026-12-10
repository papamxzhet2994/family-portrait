using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Core
{
    internal static class FloorTransitionLayout
    {
        internal const float Aspect = 16f / 9f;
        internal static readonly Vector2 WindowMin = new(.105f, .301f);
        internal static readonly Vector2 WindowMax = new(.895f, .869f);
        internal static readonly Vector2 MapMin = new(.350f, .885f);
        internal static readonly Vector2 MapMax = new(.650f, .990f);

        private const string Root = "FloorTransitions/Interlude";

        // Use the same built-in UI component as the video. Custom-generated Graphic meshes
        // were not visible on the reported Windows/DX12 setup even though the clip drew.
        internal static void AddTexture(RectTransform rect, string suffix)
        {
            var art = Resources.Load<Texture2D>(Root + suffix);
            if (art == null)
            {
                Debug.LogWarning("Floor transition art unavailable: " + Root + suffix);
                return;
            }
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        internal static void AddRoute(RectTransform rect, string destination) =>
            AddTexture(rect, RouteSuffix(destination));

        internal static string RouteSuffix(string destination) =>
            string.Equals(destination, "SCHOOL I", System.StringComparison.Ordinal) ? "RouteSchool" : "Route";

        internal static Sprite AddFrame(RectTransform rect)
        {
            var texture = Resources.Load<Texture2D>(Root + "Frame");
            if (texture == null)
            {
                Debug.LogWarning("Floor transition art unavailable: " + Root + "Frame");
                return null;
            }
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12f,12f,12f,12f));
            var frame = rect.gameObject.AddComponent<Image>();
            frame.sprite = sprite;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.raycastTarget = false;
            return sprite;
        }
    }
}
