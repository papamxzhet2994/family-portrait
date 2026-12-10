using System;
using System.Linq;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;

namespace FamilyPortrait.Childhood
{
    internal static class RunReportPresentation
    {
        internal static string Chapter(RunReport run) => run.floorIndex switch
        {
            2 => "SCHOOL I",
            1 => "CHILDHOOD II",
            _ => "CHILDHOOD I"
        };

        internal static string ClearedChapters(RunReport run)
        {
            string[] floors = run.completedFloorIds;
            if (floors == null || !floors.Contains(RunSnapshot.ChildhoodFirstFloor, StringComparer.Ordinal))
                return string.Empty;
            if (floors.Contains(RunSnapshot.SchoolFirstFloor, StringComparer.Ordinal))
                return "CHILDHOOD I и II · SCHOOL I";
            return floors.Contains(RunSnapshot.ChildhoodSecondFloor, StringComparer.Ordinal)
                ? "CHILDHOOD I и II" : "CHILDHOOD I";
        }

        internal static string Summary(RunReport run, string trophy)
        {
            string headline = $"Сид {run.seed}   ·   {ProfileAlbumEntries.FormatDuration(run.seconds)}";
            if (run.HasDailyRecipe)
                headline = $"Забег дня · {DailyRunRules.Date(run.dailyRecipe.day):dd.MM.yyyy} UTC · {run.dailyScore} очков" +
                    (run.practice ? " · вне зачёта" : "");
            else if (run.practice)
                headline = "Тренировка · " + headline;
            if (run.floorIndex > 0)
                headline = Chapter(run) + "   ·   " + headline;
            string ending = run.outcome == RunOutcome.Defeat
                ? Death(run) : string.IsNullOrEmpty(run.bossId) ? null : Opponent(run.bossId);
            string damage = $"Урон {run.damageDealt:0.#} / {run.damageTaken:0.#} ОЗ   ·   Побеждено {run.kills}";
            string rooms = $"Комнаты {run.visited} / {run.cleared} зачищ.   ·   Секреты {run.secretIds.Length}";
            string build = $"Предметы {run.itemIds.Length}   ·   Мутации {run.mutationIds.Length}   ·   Спутники {run.companionIds.Length}";
            if (!string.IsNullOrEmpty(run.activeItemId))
                build += "   ·   Активный предмет";
            string extra = string.IsNullOrEmpty(trophy) ? null : "Трофей: " + trophy;
            return string.Join("\n", new[] { headline, ending, damage, rooms, build, extra }.Where(s => !string.IsNullOrEmpty(s)));
        }

        internal static string Death(RunReport run) => run.deathReason switch
        {
            "time-limit" => "Закончилось время",
            "damage-rule" => "Условие без урона нарушено" +
                (string.IsNullOrEmpty(run.lastAttackerId) ? "" : " · " + Opponent(run.lastAttackerId)),
            "unplayable" => "Этот этаж не удалось загрузить",
            "enemy" or "boss" or "hazard" or "self" => "Последний удар: " + Opponent(run.lastAttackerId),
            _ => "Причина смерти неизвестна"
        };

        internal static string Opponent(string id)
        {
            if (string.IsNullOrEmpty(id))
                return "Неизвестный источник";
            foreach (var actor in ProfileAlbumEntries.Enemies)
                if (string.Equals(actor.Id, id, StringComparison.Ordinal))
                    return actor.Title;
            return id switch
            {
                "electrical_fault" => "Повреждённый удлинитель",
                "toy_chest" => "Пружина в сундуке",
                "ii_wire" => "Повреждённые провода",
                "ii_television" => "Нестабильный телевизор",
                "ii_furniture" => "Падающая мебель",
                "ii_mirror" => "Осколки зеркала",
                "ii_floor" => "Нестабильный пол",
                "ii_toy" => "Сломанная игрушка",
                "ii_explosive" => "Взрыв предмета",
                "adam" => "Собственная атака",
                _ => "Неизвестный источник"
            };
        }
    }
}
