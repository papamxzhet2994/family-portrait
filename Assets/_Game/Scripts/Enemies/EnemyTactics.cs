using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Enemies
{
    internal static class EnemyTactics
    {
        internal const float ToyTrackFraction = .34f;
        internal const float WatcherTrackFraction = .48f;
        internal const float MockeryFollowupTime = .27f;
        internal const int MockeryAllLanes = 0b11111;
        internal const int MockeryOpeningLanes = 0b10101;
        internal const int MockeryFollowupLanes = 0b01010;

        internal static Vector3 Pursuit(Kind kind, Vector3 toward, Vector3 targetVelocity, float distance,
            float side, float age, bool repositioning, bool frenzied)
        {
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * side;
            return (kind switch
            {
                Kind.Whisper => toward + tangent * WhisperOffset(distance, age, repositioning),
                Kind.Watcher => WatcherDirection(toward, tangent, distance, repositioning),
                Kind.Toy => toward + tangent * (repositioning ? 1.65f : .22f),
                Kind.Crawler when distance < 8f => CrawlerDirection(toward, tangent, targetVelocity, repositioning),
                Kind.Mockery when distance < 6.2f => tangent + toward * (distance < 3.8f ? -.36f : .12f),
                Kind.Tantrum when frenzied => toward + tangent * (repositioning ? 1.35f : .29f),
                _ => toward
            }).normalized;
        }

        internal static float Pace(Kind kind, float age, bool repositioning, bool frenzied) => kind switch
        {
            Kind.Whisper when repositioning => 1.10f,
            Kind.Watcher when repositioning => 1.55f,
            Kind.Toy when repositioning => Mathf.Lerp(1.23f, 1.76f, Mathf.Sin(Mathf.Clamp01(age / .42f) * Mathf.PI)),
            Kind.Crawler when repositioning => 1.13f,
            Kind.Tantrum when frenzied => Mathf.Lerp(.37f, 1.40f, Mathf.SmoothStep(0f, 1f,
                Mathf.PingPong(age * 5.1f + (repositioning ? .33f : 0f), 1f))),
            _ => 1f
        };

        internal static Vector3 Aim(Kind kind, Vector3 offset, Vector3 targetVelocity, Vector3 fallback)
        {
            if (kind == Kind.Crawler)
            {
                // A short lead changes the dash lane. The creature commits at the start of its tell.
                Vector3 across = Vector3.ProjectOnPlane(targetVelocity, offset.normalized);
                offset += Vector3.ClampMagnitude(across * .23f, .68f);
            }
            return offset.sqrMagnitude > .0001f ? offset.normalized : fallback;
        }

        internal static float Tracking(Kind kind, bool frenzied) => kind switch
        {
            Kind.Whisper => .23f,
            Kind.Watcher => WatcherTrackFraction,
            Kind.Toy => ToyTrackFraction,
            Kind.Mockery => .24f,
            Kind.Tantrum when frenzied => .19f,
            _ => 0f
        };

        private static float WhisperOffset(float distance, float age, bool repositioning) =>
            repositioning ? 1.31f : Mathf.Lerp(.36f, .68f, Mathf.InverseLerp(6f, 2.3f, distance)) *
                Mathf.Lerp(.65f, 1f, Mathf.PingPong(age * 1.35f, 1f));

        private static Vector3 WatcherDirection(Vector3 toward, Vector3 side, float distance, bool repositioning)
        {
            if (repositioning)
                return side + toward * (distance < 4.5f ? -.57f : distance > 7.2f ? .45f : -.09f);
            float closing = Mathf.Lerp(-1f, 1f, Mathf.InverseLerp(2.9f, 7.4f, distance));
            float circle = Mathf.Lerp(1f, .48f, Mathf.Abs(closing));
            return toward * closing + side * circle;
        }

        private static Vector3 CrawlerDirection(Vector3 toward, Vector3 side, Vector3 targetVelocity, bool repositioning)
        {
            float momentum = Vector3.Dot(targetVelocity, side);
            // Stay on the chosen shoulder unless Adam gives a clear opening across the room.
            Vector3 cut = !repositioning && momentum < -1.6f ? -side * .30f : side * (repositioning ? 1.74f : .64f);
            return toward + cut + Vector3.ClampMagnitude(targetVelocity * .18f, .45f);
        }
    }
}
