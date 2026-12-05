using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class SilencedPickup : RunPickup
    {
        public override string ItemName => "ТИШИНА";
        public override string Effect => "+30% к базовому урону крика";
        protected override bool Equip(PlayerCombat player) => player.EquipSilenced();
    }
}
