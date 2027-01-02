using System;
using System.Collections.Generic;
using FamilyPortrait.Childhood;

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
        internal const string DeepBreath = "deep_breath";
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

        // Permanent stat composition stays commutative. Only the pedal routing is ordered.
        internal readonly PedalBoard Board = new();
        private readonly SortedSet<string> equipped = new(StringComparer.Ordinal);
        private int voiceUpgrades;
        private ItemRewardCatalog statsCatalog;
        internal void Configure(ItemRewardCatalog catalog) => statsCatalog = catalog;
        internal bool HasStockVoice => voiceUpgrades == 0;
        internal float TacticalVolleyPenalty => Math.Max(statsCatalog != null ? .50f : 0f, 1f - .25f * voiceUpgrades);

        private static bool ChangesScream(string id) => id is DeepBreath or Microphone or Silenced or Feedback or Delay or
            Chorus or SecondVoice or Distortion or Overdrive or Octaver or Resonance or BrokenSpeaker or
            LooseTooth or Fuzz or Mute or BrokenJaw or UnstableFrequency or UnsentMessage or WhiteNoise or
            ScreamingInside or BrokenGlasses or "sound_collapse" or "screaming_mirror" or "broken_frequency" or
            "nervous_system" or "dead_channel" or "pressure_point" or "damaged_eardrum" or "aftershock";

        internal string[] ItemIds()
        {
            var result = new string[equipped.Count];
            equipped.CopyTo(result);
            Board.WriteOrder(result);
            return result;
        }

        internal void ClearForCheckpoint()
        {
            equipped.Clear();
            Board.Clear();
            voiceUpgrades = 0;
            GiftSpent = false;
            Revision++;
        }

        internal bool Has(string id) => equipped.Contains(id);
        private int traitRevision = -1;
        private ItemRewardCatalog traitCatalog;
        private BuildAttackTrait traits;
        internal bool HasTrait(ItemRewardCatalog catalog, BuildAttackTrait trait)
        {
            if (traitRevision != Revision || traitCatalog != catalog)
            {
                traits = 0;
                traitCatalog = catalog;
                traitRevision = Revision;
                foreach (string id in equipped) traits |= catalog.Rule(id)?.attackTraits ?? BuildAttackTrait.None;
            }
            return (traits & trait) != 0;
        }
        internal bool TryEquip(string id)
        {
            if (!IsKnownPassive(id) || !equipped.Add(id))
                return false;
            Board.Add(id);
            if (ChangesScream(id))
                voiceUpgrades++;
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
            Board.Remove(from);
            if (ChangesScream(from))
                voiceUpgrades--;
            return true;
        }

        internal static bool IsKnownPassive(string id) => ChangesScream(id) || id is
            SisterGift or LastCookie or MothersSweater or OldBackpack or NotGoodEnough or Tinnitus or
            FamilyPortrait or PerfectChild or EmptyChair or Independence or HappyBirthday or
            ChildhoodPhotograph or "inner_demons" or "uncontrolled_anger";

        internal bool TrySpendGift()
        {
            if (GiftSpent || !Has(SisterGift))
                return false;
            GiftSpent = true;
            return true;
        }

        internal PlayerStatValues Resolve(PlayerStatValues basis, StatModifiers temporary, RunItemContext context = default)
        {
            // Phase out the starter reduction as voice effects stack. Keep the original
            // four-effect output, including challenge scaling, before applying item ratios.
            if (statsCatalog == null && voiceUpgrades >= 3)
            {
                float weight = voiceUpgrades == 3 ? .5f : 1f;
                var stock = PlayerStatValues.Defaults;
                basis.Damage *= 1f + weight * (3.5f / stock.Damage - 1f);
                basis.FireRate *= 1f + weight * (2.2f / stock.FireRate - 1f);
                basis.Radius *= 1f + weight * (.33f / stock.Radius - 1f);
                basis.Knockback *= 1f + weight * (3.1f / stock.Knockback - 1f);
            }

            if (statsCatalog != null) return ResolveConfigured(basis, temporary, context);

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

        // Permanent additive values, independent multipliers, then run conditions and temporary
        // effects. Sorted equipped IDs keep floating-point accumulation deterministic.
        private PlayerStatValues ResolveConfigured(PlayerStatValues basis, StatModifiers temporary, RunItemContext context)
        {
            float damage = 0, radius = 0, rateAdd = 0, range = 0, health = 0, spread = 0, minSpread = 0, proc = 0;
            float move = 1, rate = 1, rangeRatio = 1, knockback = 1, velocity = 1;
            int impulses = 0;
            foreach (string id in equipped)
            {
                var rule = statsCatalog.Rule(id);
                if (rule == null) continue;
                var s = rule.stats;
                damage += s.damage; radius += s.radius; rateAdd += s.rateAdd; range += s.range;
                health += s.health; spread += s.spread; minSpread = Math.Max(minSpread, s.minSpread);
                impulses += s.impulses; proc += s.procChance;
                move *= 1f + s.move; rate *= 1f + s.rate; rangeRatio *= 1f + s.rangeRatio;
                knockback *= 1f + s.knockback; velocity *= 1f + s.velocity;
            }
            int clears = Has(Independence) ? Math.Clamp(context.IndependentClears, 0, 4) : 0;
            bool solo = context.Solo && Has(EmptyChair), birthday = Has(HappyBirthday);
            damage += .025f * clears + (context.LowHealth ? .18f : 0f) + (birthday && context.Birthday == 1 ? .12f : 0f);
            move *= 1f + .015f * clears + (solo ? .05f : 0f);
            rate *= (context.LowHealth ? 1.08f : 1f) * (context.PerfectClear ? 1.12f : 1f) *
                (1f + rateAdd + (solo ? .10f : 0f) + (birthday && context.Birthday == 2 ? .12f : 0f));
            temporary.BonusMaximumHealth += health + (birthday && context.Birthday == 0 ? 1f : 0f);
            temporary.AddedRange = (basis.Range + temporary.AddedRange + range) * rangeRatio - basis.Range;
            temporary.DamageRatio = (1f + damage) * (1f + temporary.DamageRatio) - 1f;
            temporary.RadiusRatio = (1f + radius) * (1f + temporary.RadiusRatio) - 1f;
            temporary.MoveSpeedRatio = move * (1f + temporary.MoveSpeedRatio) - 1f;
            temporary.FireRateRatio = rate * (1f + temporary.FireRateRatio) - 1f;
            temporary.KnockbackRatio = knockback * (1f + temporary.KnockbackRatio) - 1f;
            temporary.ProjectileSpeedRatio = velocity * (1f + temporary.ProjectileSpeedRatio) - 1f;
            temporary.EffectChanceBonus += proc;
            temporary.ExtraImpulses += impulses;
            var result = temporary.Apply(basis);
            result.Spread = Math.Max(minSpread, result.Spread) + spread;
            return result;
        }

        internal int WallBounces => Has(Feedback) ? 2 : 0;
        internal bool Echo => Has(Delay);
        internal bool Fans => Has(Chorus);
        internal bool RearVoice => Has(SecondVoice);
    }
}
