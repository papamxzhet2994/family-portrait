using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal enum NoSignalAttack { Static, Broadcast, Cable }

    internal static class NoSignalPattern
    {
        internal static NoSignalAttack Choose(int channel, int index, int offset)
        {
            int slot = (index + offset) % 4;
            if (channel == 1)
                return slot == 1 || slot == 3 ? NoSignalAttack.Broadcast : NoSignalAttack.Static;
            if (channel == 2)
                return slot switch { 0 => NoSignalAttack.Cable, 1 => NoSignalAttack.Static,
                    2 => NoSignalAttack.Broadcast, _ => NoSignalAttack.Cable };
            return slot switch { 0 => NoSignalAttack.Broadcast, 1 => NoSignalAttack.Cable,
                2 => NoSignalAttack.Static, _ => NoSignalAttack.Broadcast };
        }

        internal const float BroadcastRange = 11f, BroadcastRadius = .16f, CableEchoDelay = .34f;

        internal static int BroadcastCount(int channel, bool answer) => answer ? 2 : channel == 1 ? 3 : channel == 2 ? 4 : 5;

        internal static Vector2 BroadcastDirection(Vector2 facing, int count, int ray, bool answer)
        {
            float spread = answer ? 10f : 24f;
            return Rotate(facing, Mathf.Lerp(-spread, spread, ray / (float)(count - 1)));
        }

        internal static Vector2 Rotate(Vector2 value, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(c * value.x + s * value.y, -s * value.x + c * value.y);
        }

        // Stop an actual ray at the first wall, rather than bending it by clamping its far endpoint.
        internal static float BroadcastTravel(Rect area, Vector2 start, Vector2 heading)
        {
            float distance = BroadcastRange;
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

        // Rectangular patches, centred on one of two interleaved rows. A 3+ metre safe lane remains open.
        internal static Rect Tile(Rect playable, int index, bool flip)
        {
            int column = Mathf.Clamp(index, 0, 3);
            float width = playable.width / 4f;
            float depth = playable.height * .39f;
            bool high = ((column & 1) == 1) != flip;
            float z = high ? playable.yMax - depth : playable.yMin;
            return new Rect(playable.xMin + column * width + .13f, z, width - .26f, depth);
        }

        internal const int RasterPasses = 3, RasterLanes = 6;
        internal const float RasterFirstTell = 1.64f, RasterNextTell = 1.04f, RasterTravel = 1.16f,
            RasterHalfBand = .68f, RasterRest = 1.68f;

        internal static int RasterStart(Rect area, float playerX, bool alternate)
        {
            float u = Mathf.Clamp01((playerX - area.xMin) / Mathf.Max(.01f, area.width));
            int lane = Mathf.Min(RasterLanes - 1, Mathf.FloorToInt(u * RasterLanes));
            return Mathf.Clamp(lane - (alternate ? 1 : 0), 0, RasterLanes - 2);
        }

        internal static Rect RasterSafe(Rect area, int firstLane, int pass)
        {
            int side = firstLane <= 2 ? 1 : -1;
            float width = area.width / RasterLanes;
            float from = area.xMin + (firstLane + side * pass) * width;
            return Rect.MinMaxRect(from, area.yMin, from + width * 2f, area.yMax);
        }

        internal static float RasterCenter(Rect area, bool reverse, float fraction)
        {
            float t = Mathf.Clamp01(reverse ? 1f - fraction : fraction);
            return Mathf.Lerp(area.yMin - RasterHalfBand, area.yMax + RasterHalfBand, t);
        }

        internal static Rect RasterBand(Rect area, bool reverse, float previous, float current)
        {
            float a = RasterCenter(area, reverse, previous);
            float b = RasterCenter(area, reverse, current);
            return Rect.MinMaxRect(area.xMin, Mathf.Max(area.yMin, Mathf.Min(a, b) - RasterHalfBand),
                area.xMax, Mathf.Min(area.yMax, Mathf.Max(a, b) + RasterHalfBand));
        }

        internal static float DistanceSquaredToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < .00001f)
                return (point - start).sqrMagnitude;
            float along = Mathf.Clamp01(Vector2.Dot(point - start, delta) / delta.sqrMagnitude);
            return (point - (start + along * delta)).sqrMagnitude;
        }

        internal static Vector2 ClampInside(Rect area, Vector2 value)
            => new(Mathf.Clamp(value.x, area.xMin, area.xMax), Mathf.Clamp(value.y, area.yMin, area.yMax));

        internal static Vector2 Ground(Vector3 value) => new(value.x, value.z);
    }
}
