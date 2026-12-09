using System;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal enum ActiveItemKind
    {
        PanicButton, BrokenMegaphone, CassetteRewind, DeadSilence, ComfortBlanket,
        EmergencyBattery, OldPhotograph, FaultySpeaker, DeadPixels, MemoryLoss
    }

    [Flags]
    internal enum ActiveItemSource { Treasure = 1, Shop = 2, Combat = 4, All = 7 }

    internal enum ActiveItemRecharge { RegularBattle, AnyBattle, FlawlessBonus }

    [Serializable]
    internal sealed class ActiveItemDefinition
    {
        [SerializeField] private string id, title, description;
        [SerializeField] private ActiveItemKind kind;
        [SerializeField, Min(1)] private int capacity = 3;
        [SerializeField, Min(1)] private int cost = 3;
        [SerializeField, Range(1, 12)] private int price = 3;
        [SerializeField] private ActiveItemRecharge recharge;
        [SerializeField] private ActiveItemSource sources = ActiveItemSource.All;
        [SerializeField, Min(0)] private float duration, power, radius;
        [SerializeField] private GameObject model;
        [SerializeField] private Sprite icon;
        [SerializeField] private AudioClip cue;

        internal static ActiveItemDefinition Expansion(string id, string title, string description, ActiveItemKind kind,
            int capacity, int cost, int price, float duration, float radius, ActiveItemSource sources) =>
            new()
            {
                id = id, title = title, description = description, kind = kind, capacity = capacity,
                cost = cost, price = price, duration = duration, radius = radius, sources = sources,
                recharge = ActiveItemRecharge.RegularBattle
            };

        internal bool IsExpansion => kind is ActiveItemKind.DeadPixels or ActiveItemKind.MemoryLoss;
        public string Id => id;
        public string Title => title;
        public string Description => description;
        public ActiveItemKind Kind => kind;
        public ActiveItemRecharge Recharge => recharge;
        public int Capacity => Mathf.Clamp(capacity, 1, 16);
        public int UseCost => Mathf.Clamp(cost, 1, Capacity);
        public int StartingCharges => Capacity;
        internal bool AvailableFrom(ActiveItemSource source) => (sources & source) != 0;
        public int Price => Mathf.Clamp(price, 1, 12);
        public float Duration => duration;
        public float Power => power;
        public float Radius => radius;
        public GameObject Model => model != null ? model :
            model = IsExpansion ? ExpansionItemCatalog.ActiveModel(id) : Resources.Load<GameObject>("ActiveItems/Models/" + id);
        public Sprite Icon => icon != null ? icon :
            icon = IsExpansion ? ExpansionItemArt.Icon(id) : Resources.Load<Sprite>("ActiveItems/Icons/" + id);
        public AudioClip Cue => cue != null ? cue :
            cue = IsExpansion ? ExpansionItemArt.Cue(id) : Resources.Load<AudioClip>("ActiveItems/Audio/" + id);
    }
}
