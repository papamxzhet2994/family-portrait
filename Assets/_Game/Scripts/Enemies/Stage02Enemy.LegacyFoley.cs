using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private static readonly Dictionary<string, ResourceRequest> firstFloorLegacyFoley = new();
        private static readonly string[] SharedCues = { "Spawn", "Movement", "Tell", "Strike", "Hurt", "Death" };
        private static readonly Dictionary<string, AudioClip> resolvedFoley = new();
        private bool recordedFirstFloorFoley;
        private bool secondFloorGuestFoley;

        internal static bool IsSecondFloorGuest(Archetype kind) =>
            kind is Archetype.Whisper or Archetype.Watcher;

        // Visiting classics use the already approved recorded bank, without
        // opting into first-floor balance, refresh timings or encounter roles.
        internal void BindSecondFloorGuestFoley()
        {
            if (!IsSecondFloorGuest(archetype)) return;
            BindFirstFloorLegacyFoley();
            secondFloorGuestFoley = true;
        }

        private bool UsesSecondFloorAssignedVariantFoley =>
            UsesSecondFloorCombat || secondFloorGuestFoley;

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

        // Audio has no dependency on the encounter recipe. Finish binding before
        // activation, including the tutorial, challenge and older Continue saves.
        // Even direct preview jumps must never briefly emit the old placeholder.
        internal void BindFirstFloorLegacyFoley()
        {
            if (archetype > Archetype.Tantrum || recordedFirstFloorFoley) return;
            PrepareLegacyFoley(archetype);
            string prefix = archetype + "-";
            AudioClip Resolve(string key)
            {
                if (resolvedFoley.TryGetValue(key, out AudioClip cached) && cached) return cached;
                firstFloorLegacyFoley.TryGetValue(key, out ResourceRequest request);
                var clip = request != null && request.isDone ? request.asset as AudioClip : null;
                if (!clip) clip = Resources.Load<AudioClip>("ChildhoodILegacyFoley/" + key);
                if (clip) resolvedFoley[key] = clip;
                return clip;
            }
            AudioClip Pick(string cue, AudioClip fallback)
            {
                return Resolve(prefix + cue) ?? Resolve("Whisper-" + cue) ?? fallback;
            }
            sound.spawn = Pick("Spawn", sound.spawn);
            sound.movement = Pick("Movement", sound.movement);
            sound.movementAlternate = Resolve(prefix + "MovementAlternate") ?? sound.movement;
            sound.tell = Pick("Tell", sound.tell);
            sound.strike = Pick("Strike", sound.strike);
            sound.hurt = Pick("Hurt", sound.hurt);
            sound.hurtAlternate = Resolve(prefix + "HurtAlternate") ?? sound.hurt;
            sound.death = Pick("Death", sound.death);
            if (archetype == Archetype.Tantrum) sound.frenzy = Pick("Frenzy", sound.frenzy);
            recordedFirstFloorFoley = true;
        }
    }
}
