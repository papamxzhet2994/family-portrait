using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal static class ArenaLine
    {
        // Stop an actual ray at the first wall, rather than bending it by clamping its far endpoint.
        internal static float Travel(Rect area, Vector2 start, Vector2 heading, float distance)
        {
            if (heading.x > .0001f)
                distance = Mathf.Min(distance, (area.xMax - start.x) / heading.x);
            else if (heading.x < -.0001f)
                distance = Mathf.Min(distance, (area.xMin - start.x) / heading.x);
            if (heading.y > .0001f)
                distance = Mathf.Min(distance, (area.yMax - start.y) / heading.y);
            else if (heading.y < -.0001f)
                distance = Mathf.Min(distance, (area.yMin - start.y) / heading.y);
            return Mathf.Max(0f, distance);
        }

        internal static float DistanceSquaredToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < .00001f)
                return (point - start).sqrMagnitude;
            float along = Mathf.Clamp01(Vector2.Dot(point - start, delta) / delta.sqrMagnitude);
            return (point - (start + along * delta)).sqrMagnitude;
        }
    }
}
