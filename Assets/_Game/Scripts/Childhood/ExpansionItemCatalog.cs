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
            new("sound_collapse", "Звуковой коллапс", "Попадание крика стягивает ближайших врагов к месту удара.", 2, true),
            new("screaming_mirror", "Кричащее зеркало", "Периодически эхо Адама повторяет его крик.", 2, true),
            new("broken_frequency", "Сломанная частота", "Некоторые крики распадаются на несколько более слабых волн.", 1),
            new("nervous_system", "Нервная система", "Темп крика растёт, пока атака не прерывается.", 1),
            new("dead_channel", "Мёртвый канал", "Некоторые попадания ненадолго замедляют врагов.", 1),
            new("inner_demons", "Внутренние демоны", "Некоторые поверженные враги ненадолго сражаются на твоей стороне.", 2, true),
            new("pressure_point", "Точка давления", "Попадания подряд по одной цели усиливают следующий удар по ней.", 1),
            new("damaged_eardrum", "Повреждённая перепонка", "Крик сильнее вблизи и теряет силу по мере полёта.", 1),
            new("aftershock", "Отголосок удара", "После некоторых попаданий возникает запаздывающая ударная волна.", 1, true),
            new("uncontrolled_anger", "Неконтролируемый гнев", "Полученный урон ненадолго меняет параметры Адама и характер его крика.", 2),
        };

        // New actives unlock alongside the campaign's chapters, not the profile's mutable state.
        internal static readonly ActiveItemDefinition[] Actives =
        {
            ActiveItemDefinition.Expansion("dead_pixels", "Мёртвые пиксели",
                "Ненадолго останавливают уже выпущенные вражеские снаряды, затем уничтожают их.",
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

        internal static uint Roll(int seed, int contentSeed, uint salt)
        {
            unchecked
            {
                uint value = (uint)seed ^ ((uint)contentSeed * 0x9E3779B9u) ^ salt;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                return value ^ (value >> 16);
            }
        }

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
