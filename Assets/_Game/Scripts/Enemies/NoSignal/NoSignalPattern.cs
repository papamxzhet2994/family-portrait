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
