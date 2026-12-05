using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class BrokenMicrophone : RunPickup
    {
        public override string ItemName => "СЛОМАННЫЙ МИКРОФОН";
        public override string Effect => "+20% к урону · +19% к радиусу";
        protected override bool Equip(PlayerCombat player) => player.EquipBrokenMicrophone();
    }
}
