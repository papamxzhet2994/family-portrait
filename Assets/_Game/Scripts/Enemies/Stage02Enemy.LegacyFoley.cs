using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private static Dictionary<string, AudioClip> firstFloorLegacyFoley;

        // Called from first-floor-only legacy refresh initialization, before
        // the actor's Spawn state. Never replaces shared mixer defaults.
        private void BindFirstFloorLegacyFoley()
        {
            if (archetype > Archetype.Tantrum)
                return;
            if (firstFloorLegacyFoley == null)
            {
                firstFloorLegacyFoley = new Dictionary<string, AudioClip>(System.StringComparer.Ordinal);
                foreach (var clip in Resources.LoadAll<AudioClip>("ChildhoodILegacyFoley"))
                    firstFloorLegacyFoley[clip.name] = clip;
            }

            string prefix = archetype.ToString() + "-";
            AudioClip Pick(string cue, AudioClip fallback)
                => firstFloorLegacyFoley.TryGetValue(prefix + cue, out var clip) ? clip : fallback;
            sound.spawn = Pick("Spawn", sound.spawn);
            sound.movement = Pick("Movement", sound.movement);
            sound.movementAlternate = Pick("MovementAlternate", sound.movementAlternate);
            sound.tell = Pick("Tell", sound.tell);
            sound.strike = Pick("Strike", sound.strike);
            sound.hurt = Pick("Hurt", sound.hurt);
            sound.hurtAlternate = Pick("HurtAlternate", sound.hurtAlternate);
            sound.death = Pick("Death", sound.death);
            sound.frenzy = Pick("Frenzy", sound.frenzy);
        }
    }
}
