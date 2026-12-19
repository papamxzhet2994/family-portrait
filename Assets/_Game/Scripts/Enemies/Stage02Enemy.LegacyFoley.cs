using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private static readonly Dictionary<string, ResourceRequest> firstFloorLegacyFoley = new();
        private static readonly string[] SharedCues = { "Spawn", "Movement", "Tell", "Strike", "Hurt", "Death" };

        internal static void PrepareLegacyFoley(Archetype kind)
        {
            if (kind > Archetype.Tantrum) return;
            string prefix = kind + "-";
            if (firstFloorLegacyFoley.ContainsKey(prefix + "Spawn")) return;
            void Request(string cue)
            {
                string key = prefix + cue;
                firstFloorLegacyFoley[key] = Resources.LoadAsync<AudioClip>("ChildhoodILegacyFoley/" + key);
            }
            foreach (string cue in SharedCues) Request(cue);
            if (kind is Archetype.Whisper or Archetype.Crawler or Archetype.Toy) Request("MovementAlternate");
            if (kind == Archetype.Whisper) Request("HurtAlternate");
            if (kind == Archetype.Tantrum) Request("Frenzy");
        }

        // Direct preview jumps can beat the streaming requests. Keep the default
        // sounds available and bind each late clip as it arrives, without blocking.
        private void BindFirstFloorLegacyFoley()
        {
            PrepareLegacyFoley(archetype);
            string prefix = archetype + "-";
            AudioClip Pick(string cue, AudioClip fallback)
            {
                if (!firstFloorLegacyFoley.TryGetValue(prefix + cue, out var request)) return fallback;
                if (request.isDone) return request.asset as AudioClip ?? fallback;
                request.completed += _ =>
                {
                    if (this && request.asset is AudioClip clip) SetLateCue(cue, clip);
                };
                return fallback;
            }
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

        private void SetLateCue(string cue, AudioClip clip)
        {
            switch (cue)
            {
                case "Spawn": sound.spawn = clip; break;
                case "Movement": sound.movement = clip; break;
                case "MovementAlternate": sound.movementAlternate = clip; break;
                case "Tell": sound.tell = clip; break;
                case "Strike": sound.strike = clip; break;
                case "Hurt": sound.hurt = clip; break;
                case "HurtAlternate": sound.hurtAlternate = clip; break;
                case "Death": sound.death = clip; break;
                case "Frenzy": sound.frenzy = clip; break;
            }
        }
    }
}
