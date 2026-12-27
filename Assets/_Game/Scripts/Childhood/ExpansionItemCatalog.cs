using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    /// <summary>Definitions for the regular campaign; the base catalogue remains usable by challenges.</summary>
    internal static class ExpansionItemCatalog
    {
        private readonly struct Passive
        {
            internal readonly string Id, Title, Body;
            internal readonly int Tier;
            internal readonly bool Rare;

            internal Passive(string id, string title, string body, int tier, bool rare = false)
            {
                Id = id;
                Title = title;
                Body = body;
                Tier = tier;
                Rare = rare;
            }
        }

        private static readonly Passive[] Passives =
        {
            new("sound_collapse", "Звуковой коллапс", "Стягивает обычных врагов в радиусе 2 м к месту удара. С «Мёртвым каналом» передаёт замедление.", 2, true),
            new("screaming_mirror", "Кричащее зеркало", "Отражение повторяет крик сбоку с задержкой 0,19 с. Перехватывает развилку «Сломанной частоты».", 2, true),
            new("broken_frequency", "Сломанная частота", "Каждый третий крик выпускает ещё две боковые волны по 36% урона.", 1),
            new("nervous_system", "Нервная система", "За 8 криков темп растёт до +42%, дальность падает на 30%. Передышка снимает оба эффекта.", 1, true),
            new("dead_channel", "Мёртвый канал", "Первое попадание и каждое третье после него замедляют цель примерно на секунду. Босс I невосприимчив.", 1),
            new("inner_demons", "Внутренние демоны", "Убийство основной волной с шансом 40% даёт духа на 6,8 с. Одновременно до двух духов.", 2, true),
            new("pressure_point", "Точка давления", "Бей одну цель с паузой до 1,55 с. До трёх прибавок по 11,5% урона, по 7,5% против босса.", 1),
            new("damaged_eardrum", "Повреждённая перепонка", "Основная волна наносит до +62% урона в упор и до −25% после 7,7 м полёта.", 1),
            new("aftershock", "Отголосок удара", "Через 0,39 с после попадания взрывается область радиусом 1,34 м. Стены защищают от взрыва.", 1, true),
            new("uncontrolled_anger", "Неконтролируемый гнев", "После ранения на 3,4 с получаешь +23% урона, +16% к темпу и короткие боковые волны.", 2),
            new(RunItemLoadout.DeepBreath, "Глубокий вдох", "Удерживай атаку для вдоха. Отпусти, чтобы выпустить поток сквозь врагов до первой стены.", 1, true),
        };

        // New actives unlock alongside the campaign's chapters, not the profile's mutable state.
        internal static readonly ActiveItemDefinition[] Actives =
        {
            ActiveItemDefinition.Expansion("dead_pixels", "Мёртвые пиксели",
                "На 1,25 с останавливают летящие снаряды врагов, затем уничтожают их. Новые летят как обычно.",
                ActiveItemKind.DeadPixels, 4, 2, 4, 1.25f, 4f, ActiveItemSource.All),
            ActiveItemDefinition.Expansion("memory_loss", "Потеря памяти",
                "Один раз в комнате меняет ближайшую видимую пассивную награду на другую.",
                ActiveItemKind.MemoryLoss, 3, 3, 5, 0f, 0f, ActiveItemSource.All),
        };

        private static Transform root;
        private static readonly Dictionary<string, CatalogPickup> templates = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, GameObject> modelTemplates = new(StringComparer.Ordinal);

        internal static IEnumerable<CatalogPickup> Entries()
        {
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            foreach (Passive entry in Passives)
                yield return Template(entry);
#else
            yield break;
#endif
        }

        internal static bool IsExpansion(string id)
        {
            foreach (Passive item in Passives)
                if (item.Id == id)
                    return true;
            return id is "dead_pixels" or "memory_loss";
        }

        internal static bool IsRarePassive(string id)
        {
            foreach (Passive item in Passives)
                if (item.Id == id)
                    return item.Rare;
            return false;
        }

        internal static bool Available(string id, int tier)
        {
            foreach (Passive item in Passives)
                if (item.Id == id)
                    return tier >= item.Tier;
            return id switch { "dead_pixels" => tier >= 1, "memory_loss" => tier >= 2, _ => true };
        }

        internal static CatalogPickup Pick(int seed, int contentSeed, int tier, bool rare, bool treasure, PlayerCombat hero)
        {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            return null;
#else
            Passive best = default;
            uint score = 0;
            uint salt = treasure ? 0x156F8FB1u : 0x94CD0D39u;
            for (int i = 0; i < Passives.Length; i++)
            {
                var item = Passives[i];
                if (tier < item.Tier || item.Rare != rare || hero?.OwnsItem(item.Id) == true)
                    continue;
                uint rank = Roll(seed, contentSeed, unchecked(salt + (uint)(i + 1) * 0x9E3779B9u));
                if (best.Id == null || rank > score)
                {
                    best = item;
                    score = rank;
                }
            }
            return best.Id == null ? null : Template(best);
#endif
        }

        internal static uint Roll(int seed, int contentSeed, uint salt) =>
            Floors.CampaignRewardPolicy.Roll(seed, contentSeed, salt);

        internal static GameObject ActiveModel(string id)
        {
            Transform holder = Holder();
            if (modelTemplates.TryGetValue(id, out GameObject existing) && existing != null)
                return existing;
            var model = ExpansionItemArt.Model(id, holder);
            if (model == null)
                return null;
            modelTemplates[id] = model.gameObject;
            return model.gameObject;
        }

        private static CatalogPickup Template(Passive item)
        {
            Transform holder = Holder();
            if (templates.TryGetValue(item.Id, out CatalogPickup existing) && existing != null)
                return existing;
            var host = new GameObject("Reward template · " + item.Id);
            host.transform.SetParent(holder, false);
            var pickup = host.AddComponent<CatalogPickup>();
            pickup.ConfigureExpansion(item.Id, item.Title, item.Body);
            templates[item.Id] = pickup;
            return pickup;
        }

        private static Transform Holder()
        {
            if (root != null)
                return root;
            templates.Clear();
            modelTemplates.Clear();
            var host = new GameObject("Campaign reward catalogue prototypes") { hideFlags = HideFlags.HideAndDontSave };
            host.SetActive(false);
            if (Application.isPlaying)
                UnityEngine.Object.DontDestroyOnLoad(host);
            root = host.transform;
            return root;
        }
    }
}
