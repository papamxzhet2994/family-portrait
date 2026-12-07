using System;
using System.Collections.Generic;

namespace FamilyPortrait.Combat
{
    internal sealed class RunItemLoadout
    {
        internal const string Microphone = "broken_microphone";
        internal const string Silenced = "silenced";
        internal const string Feedback = "feedback";
        internal const string Delay = "delay";
        internal const string Chorus = "chorus";
        internal const string SecondVoice = "second_voice";
        internal const string Distortion = "distortion";
        internal const string Overdrive = "overdrive";
        internal const string SisterGift = "sister_gift";
        internal const string LastCookie = "last_cookie";
        internal const string Octaver = "octaver";
        internal const string Resonance = "resonance";
        internal const string BrokenSpeaker = "broken_speaker";
        internal const string MothersSweater = "mothers_sweater";
        internal const string OldBackpack = "old_backpack";
        internal const string LooseTooth = "loose_tooth";
        internal bool GiftSpent { get; private set; }

        // Stable IDs and ordinal ordering are independent of pickup order and display language.
        private readonly SortedSet<string> equipped = new(StringComparer.Ordinal);

        internal string[] ItemIds()
        {
            var result = new string[equipped.Count];
            equipped.CopyTo(result);
            return result;
        }

        internal void ClearForCheckpoint()
        {
            equipped.Clear();
            GiftSpent = false;
        }

        internal bool Has(string id) => equipped.Contains(id);
        internal bool TryEquip(string id) =>
            (id == Microphone || id == Silenced || id == Feedback || id == Delay ||
                id == Chorus || id == SecondVoice || id == Distortion || id == Overdrive ||
                id == SisterGift || id == LastCookie || id == Octaver || id == Resonance || id == BrokenSpeaker ||
                id == MothersSweater || id == OldBackpack || id == LooseTooth) && equipped.Add(id);

        internal bool TrySpendGift()
        {
            if (GiftSpent || !Has(SisterGift))
                return false;
            GiftSpent = true;
            return true;
        }

        internal PlayerStatValues Resolve(PlayerStatValues basis, StatModifiers temporary)
        {
            // Sum the item's rates within the permanent layer; multiply independent temporary rates.
            // Clamp exactly once after both layers, so a temporary effect cannot depend on equip order.
            float itemDamage = (Has(Microphone) ? .20f : 0f) + (Has(Silenced) ? .30f : 0f) +
                (Has(Distortion) ? .12f : 0f);
            float itemRadius = (Has(Microphone) ? .19f : 0f) + (Has(Distortion) ? .24f : 0f);
            var composed = temporary;
            if (Has(MothersSweater))
                composed.MoveSpeedRatio = .91f * (1f + temporary.MoveSpeedRatio) - 1f;
            if (Has(LastCookie))
                composed.BonusMaximumHealth += 1f;
            composed.DamageRatio = (1f + itemDamage) * (1f + temporary.DamageRatio) - 1f;
            composed.RadiusRatio = (1f + itemRadius) * (1f + temporary.RadiusRatio) - 1f;
            if (Has(Chorus))
                composed.ExtraImpulses += 2;
            var result = composed.Apply(basis);
            if (Has(Chorus))
                result.Spread = Math.Max(13f, result.Spread);
            return result;
        }

        internal int WallBounces => Has(Feedback) ? 2 : 0;
        internal bool Echo => Has(Delay);
        internal bool Fans => Has(Chorus);
        internal bool RearVoice => Has(SecondVoice);
    }
}
