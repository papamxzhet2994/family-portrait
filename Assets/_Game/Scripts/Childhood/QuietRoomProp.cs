using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class QuietRoomProp
    {
        private readonly RoomKind kind;
        private readonly Transform anchor;
        private readonly Func<int, int> optionalCoins;
        private bool used;

        internal QuietRoomProp(RoomKind kind, Transform anchor, Func<int, int> optionalCoins = null)
        {
            this.kind = kind;
            this.anchor = anchor;
            this.optionalCoins = optionalCoins;
        }

        internal bool CheckpointUsed => used;
        internal float DistanceSquared(Vector3 position) => anchor == null ? float.PositiveInfinity :
            Vector3.ProjectOnPlane(anchor.position - position, Vector3.up).sqrMagnitude;
        internal void RestoreCheckpointUsed() => used = true;

        internal string NearbyAction(PlayerCombat player)
        {
            if (used || anchor == null || !RunPickup.Within(player.transform, anchor.position, kind == RoomKind.Event ? 2.4f : 1.8f))
                return null;

            return kind switch
            {
                RoomKind.Event => "Посмотреть диапозитив",
                RoomKind.Sonya => player.Health.Current < player.Health.Max ? $"Взять пластырь: +{(player.TacticalBalance ? 1f : 2f):0.#} ОЗ" : "Пластырь можно оставить на потом",
                RoomKind.Shop when player.CanBuyBandage => $"Потратить {player.BandagePrice} монеты: +{player.BandageHealing:0.#} ОЗ",
                RoomKind.Shop => player.CanExchangeHealth ? "−1 макс. ОЗ → лечение на 3" : "Лечение сейчас невыгодно",
                RoomKind.Abandoned => "Заглянуть за коробки",
                RoomKind.Secret => "Открыть чемодан",
                _ => null
            };
        }

        internal bool Use(PlayerCombat player, out string title, out string body)
        {
            title = body = string.Empty;
            if (!player.CanControl || NearbyAction(player) == null)
                return false;

            switch (kind)
            {
                case RoomKind.Event:
                    title = "Не трогай рамку";
                    body = "На снимке двое детей. На обороте карандашом: «Адам опять влез в кадр. Оставим так».";
                    break;
                case RoomKind.Sonya:
                    if (player.Health.Current >= player.Health.Max)
                        return false;
                    player.Health.Heal(player.TacticalBalance ? 1f : 2f);
                    title = "Сонин пластырь";
                    body = "У подушки оставлена записка: «Этот большой. Не экономь».";
                    break;
                case RoomKind.Shop:
                    if (player.CanBuyBandage)
                    {
                        float recovered = player.BuyBandage();
                        if (recovered <= 0f)
                            return false;
                        title = "Аптечный свёрток";
                        body = $"+{recovered:0.##} ОЗ за {player.BandagePrice} монеты";
                        break;
                    }
                    if (!player.TryExchangeHealth())
                        return false;
                    title = "Обмен";
                    body = "3 ОЗ лечения, максимум уменьшен на 1 до конца забега.";
                    break;
                case RoomKind.Secret:
                    title = "Наше место";
                    body = "На помятом плане квартиры за стеной подписано: «наше место».";
                    int coins = player.AddCoins(optionalCoins?.Invoke(2) ?? 2);
                    if (coins > 0)
                        body += $"  ·  +{coins} мон.";
                    break;
                case RoomKind.Abandoned:
                    title = "За коробками";
                    body = "За шкафом остались две карандашные отметки роста. Третий штрих перечёркнут.";
                    break;
                default:
                    return false;
            }

            used = true;
            return true;
        }
    }
}
