using System;
using System.Collections.Generic;

namespace FamilyPortrait.Combat
{
    internal readonly struct RunItemContext
    {
        internal readonly bool LowHealth, Solo, PerfectClear;
        internal readonly int Birthday, IndependentClears;

        internal RunItemContext(bool lowHealth, bool solo, bool perfectClear, int birthday, int independentClears)
        {
            LowHealth = lowHealth;
            Solo = solo;
            PerfectClear = perfectClear;
            Birthday = birthday;
            IndependentClears = independentClears;
        }
    }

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
        internal const string Fuzz = "fuzz";
        internal const string Mute = "mute";
        internal const string BrokenJaw = "broken_jaw";
        internal const string UnstableFrequency = "unstable_frequency";
        internal const string UnsentMessage = "unsent_message";
        internal const string NotGoodEnough = "not_good_enough";
        internal const string WhiteNoise = "white_noise";
        internal const string ScreamingInside = "screaming_inside";
        internal const string Tinnitus = "tinnitus";
        internal const string FamilyPortrait = "family_portrait";
        internal const string PerfectChild = "perfect_child";
        internal const string EmptyChair = "empty_chair";
        internal const string BrokenGlasses = "broken_glasses";
        internal const string Independence = "independence";
        internal const string HappyBirthday = "happy_birthday";
        internal const string ChildhoodPhotograph = "childhood_photograph";
        internal bool GiftSpent { get; private set; }
        internal int Revision { get; private set; }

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
            Revision++;
        }

        internal bool Has(string id) => equipped.Contains(id);
        internal bool TryEquip(string id)
        {
            if (!IsKnownPassive(id) || !equipped.Add(id))
                return false;
            Revision++;
            return true;
        }

        internal static bool CanRelinquishForSpecialRoom(string id) =>
            id != Microphone && id != Silenced && id != SisterGift && id != ChildhoodPhotograph &&
            IsKnownPassive(id);

        internal bool TryExchangePassive(string from, string to)
        {
            // Validate both sides before changing the loadout. Protected keepsakes never leave it.
            if (!CanRelinquishForSpecialRoom(from) || !Has(from) || !TryEquip(to))
                return false;
            equipped.Remove(from);
            return true;
        }

        internal static bool IsKnownPassive(string id) =>
            id == Microphone || id == Silenced || id == Feedback || id == Delay ||
                id == Chorus || id == SecondVoice || id == Distortion || id == Overdrive ||
                id == SisterGift || id == LastCookie || id == Octaver || id == Resonance || id == BrokenSpeaker ||
                id == MothersSweater || id == OldBackpack || id == LooseTooth || id == Fuzz || id == Mute ||
                id == BrokenJaw || id == UnstableFrequency || id == UnsentMessage || id == NotGoodEnough ||
                id == WhiteNoise || id == ScreamingInside || id == Tinnitus || id == FamilyPortrait ||
                id == PerfectChild || id == EmptyChair || id == BrokenGlasses || id == Independence ||
                id == HappyBirthday || id == ChildhoodPhotograph || IsExpansionPassive(id);

        private static bool IsExpansionPassive(string id) => id is
            "sound_collapse" or "screaming_mirror" or "broken_frequency" or "nervous_system" or
            "dead_channel" or "inner_demons" or "pressure_point" or "damaged_eardrum" or
            "aftershock" or "uncontrolled_anger";

        internal bool TrySpendGift()
        {
            if (GiftSpent || !Has(SisterGift))
                return false;
            GiftSpent = true;
            return true;
        }

        internal PlayerStatValues Resolve(PlayerStatValues basis, StatModifiers temporary, RunItemContext context = default)
        {
            // Sum the item's rates within the permanent layer; multiply independent temporary rates.
            // Clamp exactly once after both layers, so a temporary effect cannot depend on equip order.
            float itemDamage = (Has(Microphone) ? .20f : 0f) + (Has(Silenced) ? .30f : 0f) +
                (Has(Distortion) ? .12f : 0f) + (Has(Fuzz) ? .15f : 0f) + (Has(Mute) ? .80f : 0f);
            if (context.LowHealth)
                itemDamage += .25f;
            int independent = Has(Independence) ? Math.Clamp(context.IndependentClears, 0, 4) : 0;
            bool family = Has(FamilyPortrait);
            bool gift = Has(HappyBirthday);
            itemDamage += .05f * independent + (family ? .14f : 0f) + (gift && context.Birthday == 1 ? .20f : 0f);
            float itemRadius = (Has(Microphone) ? .19f : 0f) + (Has(Distortion) ? .24f : 0f) +
                (Has(BrokenJaw) ? .50f : 0f) + (family ? .12f : 0f);
            var composed = temporary;
            bool solo = context.Solo && Has(EmptyChair);
            float moveRate = (Has(MothersSweater) ? .91f : 1f) * (family ? .92f : 1f) *
                (1f + .02f * independent + (solo ? .08f : 0f));
            float shotRate = (Has(Mute) ? .58f : 1f) * (context.LowHealth ? 1.12f : 1f) *
                (context.PerfectClear ? 1.20f : 1f) *
                (1f + (family ? .10f : 0f) + (solo ? .18f : 0f) + (gift && context.Birthday == 2 ? .18f : 0f));
            composed.MoveSpeedRatio = moveRate * (1f + temporary.MoveSpeedRatio) - 1f;
            composed.FireRateRatio = shotRate * (1f + temporary.FireRateRatio) - 1f;
            if (Has(BrokenGlasses))
                composed.AddedRange += 2f;
            if (Has(BrokenJaw))
                composed.AddedRange -= (basis.Range + composed.AddedRange) * .30f;
            if (Has(LastCookie))
                composed.BonusMaximumHealth += 1f;
            if (gift && context.Birthday == 0)
                composed.BonusMaximumHealth += 1f;
            composed.DamageRatio = (1f + itemDamage) * (1f + temporary.DamageRatio) - 1f;
            composed.RadiusRatio = (1f + itemRadius) * (1f + temporary.RadiusRatio) - 1f;
            if (Has(Chorus))
                composed.ExtraImpulses += 2;
            var result = composed.Apply(basis);
            if (Has(Mute))
                result.Knockback *= 1.26f;
            if (Has(Chorus))
                result.Spread = Math.Max(13f, result.Spread);
            if (Has(BrokenGlasses))
                result.Spread += 3.5f;
            return result;
        }

        internal int WallBounces => Has(Feedback) ? 2 : 0;
        internal bool Echo => Has(Delay);
        internal bool Fans => Has(Chorus);
        internal bool RearVoice => Has(SecondVoice);
    }
}
