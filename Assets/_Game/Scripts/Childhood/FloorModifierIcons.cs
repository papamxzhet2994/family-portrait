using System.Collections.Generic;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // Original single-colour stamps, drawn as vector strokes and cached as tiny sprite textures.
    internal static class FloorModifierIcons
    {
        private const int Size = 48;
        private static readonly Dictionary<FloorModifier, Sprite> Cache = new();

        internal static Sprite Icon(FloorModifier id)
        {
            if (Cache.TryGetValue(id, out var sprite) && sprite != null)
                return sprite;
            var pixels = new Color32[Size * Size];
            void Line(float ax, float ay, float bx, float by, float width = 2.8f)
            {
                Vector2 a = new(ax, ay), b = new(bx, by), d = b - a;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Vector2 offset = new Vector2(x, y) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(d, offset) / Mathf.Max(.001f, d.sqrMagnitude));
                    float distance = (offset - t * d).magnitude;
                    byte alpha = (byte)(255f * Mathf.Clamp01(width * .5f + .5f - distance));
                    int index = y * Size + x;
                    if (alpha > pixels[index].a)
                        pixels[index] = new Color32(255, 255, 255, alpha);
                }
            }

            void Trace(params float[] xy)
            {
                for (int i = 0; i + 3 < xy.Length; i += 2)
                    Line(xy[i], xy[i + 1], xy[i + 2], xy[i + 3]);
            }

            switch (id)
            {
                case FloorModifier.LostMemories: // Two torn squares.
                    Trace(7, 37, 18, 38, 18, 27, 8, 27, 7, 37);
                    Trace(29, 22, 39, 23, 40, 9, 29, 10, 29, 22);
                    Line(19, 26, 22, 24); Line(25, 23, 28, 22); break;
                case FloorModifier.Paranoia: // Eye with duplicate pupil.
                    Trace(5, 23, 12, 31, 24, 35, 36, 31, 43, 23, 36, 16, 23, 13, 12, 16, 5, 23);
                    Line(21, 22, 21, 27, 4); Line(28, 21, 28, 26, 4); break;
                case FloorModifier.BrokenReality: // A broken diamond.
                    Trace(22, 43, 5, 24, 21, 5); Trace(29, 44, 44, 26, 30, 7);
                    Trace(26, 41, 18, 29, 29, 24, 18, 19, 25, 8); break;
                case FloorModifier.EmptyPockets: // Inverted fabric pocket.
                    Trace(7, 33, 40, 34, 36, 14, 24, 7, 12, 14, 7, 33);
                    Line(10, 27, 37, 28); Line(16, 39, 32, 39); break;
                case FloorModifier.UnwantedAttention: // Lit threshold.
                    Trace(10, 8, 10, 36, 30, 36, 30, 8, 10, 8);
                    Line(20, 20, 20, 20, 5); Line(36, 26, 43, 27); Line(36, 19, 42, 17); break;
                case FloorModifier.Insomnia: // Moon and two wake ticks.
                    Trace(29, 42, 17, 40, 9, 32, 7, 22, 12, 12, 21, 7, 32, 8, 39, 15, 28, 15, 21, 23, 21, 31, 29, 42);
                    Line(36, 36, 40, 39); Line(35, 31, 42, 31); break;
                case FloorModifier.FalseHope: // Closed box with a question.
                    Trace(7, 10, 40, 10, 39, 37, 8, 36, 7, 10);
                    Trace(19, 29, 23, 32, 28, 30, 28, 25, 24, 22, 24, 20);
                    Line(24, 15, 24, 15, 3.2f); break;
                case FloorModifier.FamilyPressure: // Descending clamp with arrows.
                    Trace(9, 12, 9, 6, 39, 6, 39, 12); Trace(8, 38, 39, 38);
                    Line(18, 34, 18, 18); Line(30, 34, 30, 18);
                    Trace(12, 24, 18, 17, 24, 24); Trace(24, 24, 30, 17, 36, 24); break;
                case FloorModifier.GoodMemories: // Old instant photograph.
                    Trace(7, 6, 40, 7, 39, 42, 8, 40, 7, 6);
                    Trace(12, 15, 21, 27, 29, 17, 34, 23); Line(30, 31, 30, 31, 5); break;
                case FloorModifier.LuckyChildhood: // Four-leaf clover.
                    Trace(24, 23, 9, 25, 6, 32, 10, 38, 18, 38, 24, 28, 29, 38, 38, 38, 42, 32,
                        37, 26, 24, 23, 35, 21, 38, 13, 30, 9, 24, 16, 16, 9, 9, 14, 12, 20, 24, 23, 22, 7);
                    break;
                case FloorModifier.QuietDay: // Unplugged bell.
                    Trace(10, 16, 14, 20, 14, 29, 19, 35, 28, 35, 33, 29, 33, 20, 38, 16, 10, 16);
                    Trace(20, 11, 24, 8, 27, 10); Line(8, 39, 41, 8, 3.4f); break;
                case FloorModifier.StrangeBirthday: // Crooked cone and confetti.
                    Trace(10, 8, 36, 8, 27, 36, 10, 8); Line(14, 15, 34, 15); Line(18, 22, 31, 22);
                    Line(12, 34, 8, 39); Line(33, 34, 37, 39); Line(41, 27, 44, 29); break;
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = id + " ink", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f);
            sprite.name = id.ToString();
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[id] = sprite;
            return sprite;
        }

        internal static bool Conceal(FloorSession floor, string itemId) =>
            floor?.HasModifier(FloorModifier.FalseHope) == true && floor.Current != null &&
            FloorModifierRules.IsMasked(floor.Current.ContentSeed, itemId);
    }
}
