using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Challenges;
using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.Video;

namespace FamilyPortrait.Progression
{
    internal static class ProfileAlbumEntries
    {
        internal readonly struct Entry
        {
            internal readonly string Id, Title, Body, Discovery, ImageResource, AudioResource;
            internal readonly Sprite Icon;
            internal readonly string StoryId;
            internal readonly VideoClip TransitionClip;
            internal readonly int TransitionWidth, TransitionHeight;
            internal Entry(string id, string title, string body, Sprite icon = null, string discovery = null,
                string imageResource = null, string audioResource = null, string storyId = null,
                VideoClip transitionClip = null, int transitionWidth = 0, int transitionHeight = 0)
            {
                Id = id; Title = title; Body = body; Icon = icon; Discovery = discovery;
                ImageResource = imageResource; AudioResource = audioResource; StoryId = storyId;
                TransitionClip = transitionClip;
                TransitionWidth = transitionWidth; TransitionHeight = transitionHeight;
            }
        }

        internal static List<Entry> Items()
        {
            var entries = new List<Entry>
            {
                new("broken_microphone", "Сломанный микрофон", "+20% к урону · +19% к радиусу"),
            };
            var catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            if (catalog != null)
                foreach (CatalogPickup item in catalog.Entries())
                    if (item != null)
                        entries.Add(new Entry(item.ItemId, item.ItemName, item.Effect, item.Icon));
            if (catalog != null)
                foreach (var active in catalog.ActiveItems)
                    if (active != null)
                        entries.Add(new Entry(active.Id, active.Title, active.Description, active.Icon));
            entries.Add(new Entry("silenced", "Тишина", "+30% к базовому урону крика"));
            entries.Add(new Entry(ProgressBook.HardClearTrophyId, "Жестяной знак",
                "Трофей за первое прохождение CHILDHOOD I на высокой сложности.",
                discovery: ProgressBook.HardTrophyCategory));
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            entries.Add(new Entry("puppet_master", "Сломанная крестовина", "Трофей за победу над Кукловодом.", discovery: "defeated"));
            entries.Add(new Entry("other_me", "Треснувшая чашка", "Трофей за победу над Другим Я.", discovery: "defeated"));
            entries.Add(new Entry("uninvited", "Дверная цепочка", "Трофей за победу над Незваным.", discovery: "defeated"));
#endif
            foreach (var challenge in ChallengeCatalog.All)
                entries.Add(new Entry(challenge.Id, challenge.RewardTitle, $"Трофей испытания «{challenge.Title}».",
                    discovery: ChallengeProgress.RewardFactCategory));
            entries.Add(new Entry("big_mouth", "Осколок зуба", "Трофей Hard: победа над Большим Ртом.",
                discovery: "hard_boss"));
            entries.Add(new Entry("no_signal", "Плата помех", "Трофей Hard: победа над Нет сигнала.",
                discovery: "hard_boss"));
            entries.Add(new Entry("mr_cuddles", "Медная пуговица", "Трофей Hard: победа над Мистером Обнимашкой.",
                discovery: "hard_boss"));
            entries.Add(new Entry("flawless", "Чистая страница", "Трофей Hard: этаж пройден без урона.",
                discovery: "hard_clear"));
            entries.Add(new Entry("low-health", "Последний пластырь", "Трофей Hard: этаж пройден с 1 ОЗ или меньше.",
                discovery: "hard_clear"));
            return entries;
        }

        internal static (int Items, int TotalItems, int Achievements, int TotalAchievements,
            int Challenges, int TotalChallenges) Completion()
        {
            int items = 0, totalItems = 0;
            var countedItems = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var item in Items())
            {
                if (item.Discovery == ChallengeProgress.RewardFactCategory || !countedItems.Add(item.Id))
                    continue;
                totalItems++;
                if (ProfileProgress.Has(item.Discovery ?? "item", item.Id))
                    items++;
            }

            int achievements = 0;
            foreach (var entry in Achievements)
                if (ProfileProgress.Awarded(entry.Id))
                    achievements++;

            int challenges = 0;
            foreach (var challenge in ChallengeCatalog.All)
                if (ChallengeProgress.Completed(challenge.Id))
                    challenges++;

            return (items, totalItems, achievements, Achievements.Length, challenges, ChallengeCatalog.All.Count);
        }

        internal static IReadOnlyList<Entry> Statistics()
        {
            var totals = ProfileProgress.Statistics;
            return new[]
            {
                new Entry("runs_started", "Начато забегов", totals.started.ToString()),
                new Entry("runs_finished", "Завершено забегов", totals.finished.ToString()),
                new Entry("run_deaths", "Смерти Адама", totals.deaths.ToString()),
                new Entry("time", "Время в игре", FormatDuration(totals.activeSeconds)),
                new Entry("personal_best", "Лучшее прохождение", FormatDuration(totals.bestFloorSeconds, "Пока нет")),
                new Entry("enemies", "Побеждено противников", totals.enemies.ToString()),
                new Entry("bosses", "Побеждено боссов", totals.bosses.ToString()),
                new Entry("pickups", "Подобрано предметов", totals.items.ToString()),
                new Entry("secrets", "Обнаружено секретов", ProfileProgress.KnownSecrets.ToString()),
                new Entry("memories", "Найдено воспоминаний", ProfileProgress.KnownMemories.ToString())
            };
        }

        internal static string FormatDuration(double seconds, string empty = "0:00")
        {
            if (!(seconds > 0) || double.IsInfinity(seconds))
                return empty;
            long time = (long)seconds;
            return time >= 3600 ? $"{time / 3600}:{time / 60 % 60:00}:{time % 60:00}" :
                $"{time / 60}:{time % 60:00}";
        }

        internal static readonly Entry[] Enemies =
        {
            new("mite", "THE MITE · Клещ", "Тёмный блеск на полу. Один слаб, но несколько быстро сближаются с разных сторон.", imageResource: "ChildhoodIMinor/Bestiary/Mite"),
            new("fly", "THE FLY · Муха", "Срывается вбок и перелетает через низкую мебель. Перед выпадом опускается.", imageResource: "ChildhoodIMinor/Bestiary/Fly"),
            new("dustling", "THE DUSTLING · Пыльник", "Комок пыли с глазами-бусинами. Медленный, но нельзя просто пройти сквозь него.", imageResource: "ChildhoodIMinor/Bestiary/Dustling"),
            new("wind_up", "THE WIND-UP · Заводная игрушка", "Ключ трещит перед каждым рывком. Пока игрушка едет, она не может свернуть.", imageResource: "ChildhoodIMinor/Bestiary/WindUp"),
            new("tick", "THE TICK · Клещ-прыгун", "Замирает и складывает ноги. Опасен в точке приземления, но уже не может изменить направление.", imageResource: "ChildhoodIMinor/Bestiary/Tick"),
            new("spitter", "THE SPITTER · Плевун", "Держится в стороне и раздувает щёки перед одиночным плевком.", imageResource: "ChildhoodIMinor/Bestiary/Spitter"),
            new("popper", "THE POPPER · Взрывник", "Раздувается рядом с Адамом. Отбеги или успей сбить его до взрыва.", imageResource: "ChildhoodIMinor/Bestiary/Popper"),
            new("splitter", "THE SPLITTER · Расщепитель", "Под бесформенной оболочкой прячутся два детёныша. Они слабее и больше не делятся.", imageResource: "ChildhoodIMinor/Bestiary/Splitter"),
            new("whisper", "Шептун", "Подкрадывается по дуге. Когда откинет голову и поднесёт руки ко рту, шагни в сторону."),
            new("watcher", "Наблюдатель", "Держит дистанцию, затем фиксирует направление выстрела."),
            new("toy", "Игрушка", "Скручивается и прыгает. В воздухе уже не свернёт. Отойди до приземления."),
            new("crawler", "Ползун", "Подрезает сбоку. Перед рывком припадает к полу и отводит лапу."),
            new("mockery", "Насмешник", "Запрокидывает голову и хохочет. Между летящими улыбками можно проскочить."),
            new("tantrum", "Истерик", "После ранения меняет ритм и чаще бросается в атаку."),
            new("big_mouth", "Большой Рот", "Сторожит выход из Опустевшей гостиной. После связки выжидает."),
            new("no_signal", "Нет сигнала", "Треск и помехи отмечают разряды. Перед ударом кабелей видны две линии."),
            new("mr_cuddles", "Мистер Обнимашка", "Раскрывает руки перед рывком. По кругу на полу видно место приземления."),
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            new("puppet_master", "Кукловод", "Руки бьют по дуге. Две струны режут зал по очереди: после первой смотри, где натянулась вторая.", imageResource: "ChildhoodII/Bestiary/PuppetMaster"),
            new("other_me", "Другой я", "Возвращает крик с задержкой. Только у настоящего двойника видны дуга наушников и свисающий провод.", imageResource: "ChildhoodII/Bestiary/OtherMe"),
            new("uninvited", "Незваный", "Перед рывком наваливается всем телом. Стрелки у ног показывают, в какую сторону раскроется разрыв в кольце волн.", imageResource: "ChildhoodII/Bestiary/Uninvited"),
            new("button_eye", "BUTTON EYE · Пуговичный глаз", "Обходит сбоку на шести ножках. Приподнимается перед коротким выпадом."),
            new("jack_spring", "JACK SPRING · Чёртик на пружине", "Сжимает пружину и прыгает в отмеченную точку. Удар приходится на приземление."),
            new("tin_skate", "TIN SKATE · Жестянка", "Раскачивает колёса, потом катится по отмеченной полосе. После рывка долго тормозит."),
            new("viewfinder", "VIEWFINDER · Диаскоп", "Наводит линзу и выпускает узкий осколок в зафиксированном направлении."),
            new("seam_doll", "SEAM DOLL · Кукла по шву", "Распарывается после гибели. Выпавшие лоскуты слабее и больше не делятся."),
            new("pull_cord", "PULL CORD · Дёрни за шнур", "Тянет кольцо, чтобы ненадолго ускорить одну мелкую игрушку рядом. В одиночку нападает сам."),
            new("puppet", "Марионетка", "За деревянным щелчком следует длинный замах. Иногда отмечает сразу две полосы.", imageResource: "ChildhoodII/Bestiary/Puppet"),
            new("hollow", "Пустая оболочка", "Замирает перед выстрелом. Три линии выдают веер; от него укрывает мебель.", imageResource: "ChildhoodII/Bestiary/Hollow"),
            new("twins", "Близнецы", "Один бросается вперёд, второй стреляет издали. Когда нить рвётся, оставшийся меняет атаки.", imageResource: "ChildhoodII/Bestiary/Twins"),
            new("grudge", "Злопамятный", "Запоминает попадания. Длинная широкая полоса предупреждает об усиленном выпаде.", imageResource: "ChildhoodII/Bestiary/Grudge"),
            new("reflection", "Отражение", "Повторяет шаги и иногда запоминает направление последнего крика, но выстрел всё равно предупреждает.", imageResource: "ChildhoodII/Bestiary/Reflection"),
            new("broken_doll", "Сломанная кукла", "После прыжка оставляет фарфоровые пятна. Пунктирная отметка становится опасной не сразу.", imageResource: "ChildhoodII/Bestiary/BrokenDoll"),
#endif
            new("aggressive", "Агрессивный", "Рыжие шевроны выдают вариант с быстрыми выпадами.", discovery: "variant"),
            new("unstable", "Нестабильный", "После гибели выпускает волну. Круг предупреждает, куда она дойдёт.", discovery: "variant"),
            new("resonant", "Резонантный", "Может ответить звуковой волной на крик Адама.", discovery: "variant"),
            new("armored", "Бронированный", "Щит ослабляет прямые попадания, а сбоку защита слабее.", discovery: "variant"),
            new("infected", "Заражённый", "Оставляет временные опасные пятна после выпада.", discovery: "variant"),
            new("elite", "Элитный", "Больше здоровья, более быстрые атаки и ответный импульс.", discovery: "variant"),
        };

        internal static readonly Entry[] Rooms =
        {
            new("start", "Спальня Адама", "Место, где начинается забег."),
            new("combat", "Боевая комната", "Двери открываются, когда все противники побеждены."),
            new("treasure", "Сокровищница", "Комната с находками, которые можно взять с собой."),
            new("shop", "Обменная", "Тихая комната особого назначения."),
            new("event", "Комната события", "Здесь можно остановиться и осмотреться."),
            new("boss", "Опустевшая гостиная", "Арена Большого Рта."),
            new("challenge", "Испытание", "Ударь по барабану, чтобы начать две волны боя."),
            new("curse", "Потускневшее зеркало", "Предлагает предмет за часть текущего здоровья. Сделка добровольная."),
            new("choice", "Комната выбора", "Один выбор на забег."),
            new("sonya", "Комната Сони", "Личные вещи и семейные следы."),
            new("abandoned", "Заброшенная комната", "Тихое место в стороне от основного маршрута."),
            new("secret", "За простенком", "Проход скрывался под потрескавшейся панелью."),
        };

        private static readonly Entry[] ChildhoodMemories =
        {
            new("photo-event", "Не трогай рамку", "На снимке двое детей. На обороте: «Адам опять влез в кадр. Оставим так»."),
            new("sonya-note", "У подушки", "У подушки Сони лежит пластырь. Рядом обрывок бумаги: «Этот большой. Не экономь»."),
            new("height-marks", "За коробками", "За шкафом остались две карандашные отметки роста. Третий штрих перечёркнут."),
            new(ChildhoodTelephone.MemoryId, ChildhoodTelephone.Title, ChildhoodTelephone.Line,
                audioResource: ChildhoodTelephone.AudioResource),
            new(OldPhotoAlbum.MemoryId, OldPhotoAlbum.Title, OldPhotoAlbum.Body,
                imageResource: OldPhotoAlbum.ImageResource),
            new("plaster-note", "Наше место", "На помятом плане квартиры за стеной подписано: «наше место»."),
            new("childhood-photograph", "За краем кадра",
                "На обороте детского снимка Соня карандашом дорисовала Адама, который не поместился в кадр."),
            new(CassetteAmplifier.MemoryId, CassetteAmplifier.MemoryTitle, CassetteAmplifier.MemoryBody,
                audioResource: CassetteAmplifier.MemoryAudio),
        };

        internal static IReadOnlyList<Entry> Memories()
        {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            return ChildhoodMemories;
#else
            var entries = new List<Entry>(ChildhoodMemories);
            foreach (var story in ChildhoodIIStory.Entries)
            {
                string description = story.Id == ChildhoodIIStory.Threshold ? "Переход между этажами."
                    : story.Id == ChildhoodIIStory.Epilogue ? "После победы на втором этаже." : story.Body;
                entries.Add(new Entry(story.Id, story.Title, description, storyId: story.Id));
            }
            foreach (var transition in FloorTransitionCatalog.Entries)
            {
                if (FloorTransitionCatalog.Discovered(transition.Id) && transition.Clip != null)
                    entries.Add(new Entry(transition.Id, transition.Title, "Заставка между этажами.",
                        transitionClip: transition.Clip, transitionWidth: transition.Width,
                        transitionHeight: transition.Height));
            }
            return entries;
#endif
        }

        internal static readonly Entry[] Achievements =
        {
            new("first_pickup", "Взял с собой", "Подбери первый предмет."),
            new("first_defeat", "Дал отпор", "Победи первого противника."),
            new("trial", "На звонок", "Выдержи обе волны испытания."),
            new("a_price", "У всего есть цена", "Заключи сделку с потускневшим зеркалом."),
            new("remembered", "Не забыто", "Найди первое воспоминание."),
            new("big_mouth", "Утих", "Победи Большого Рта."),
            new("no_signal", "Эфир закончен", "Победи Нет сигнала."),
            new("mr_cuddles", "Швы разошлись", "Победи Мистера Обнимашку."),
            new("childhood_done", "За порогом", "Пройди CHILDHOOD I и выйди через люк."),
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            new("puppet_master", "Нити перерезаны", "Победи THE PUPPET MASTER."),
            new("other_me", "Не моё отражение", "Победи THE OTHER ME."),
            new("uninvited", "Выйди из моей комнаты", "Победи THE UNINVITED."),
            new("childhood_ii_all_bosses", "Никого за дверью", "Победи всех трёх новых боссов CHILDHOOD II."),
            new(ProgressBook.ChildhoodSecondReached, "Этажом ниже", "Спустись на CHILDHOOD II в обычном забеге."),
            new(ProgressBook.ChildhoodSecondCompleted, "До самого низа", "Пройди CHILDHOOD II в обычном забеге."),
            new(ProgressBook.SchoolFirstReached, "После звонка", "Доберись до SCHOOL I в обычном забеге."),
            new(ProgressBook.SchoolFirstCompleted, "Здесь больше не учусь", "Пройди SCHOOL I и выйди с этажа."),
            new("ii_unmarked", "Не на плане", "Открой один из скрытых проходов CHILDHOOD II."),
            new("ii_wrong_turn", "Не туда свернул", "Выйди из Wrong Door победителем."),
            new("ii_two_on_one", "Двое на одного", "Выиграй испытание Double Trouble."),
            new("ii_spare_corner", "По закоулкам", "Воспользуйся тремя разными особыми комнатами CHILDHOOD II."),
#endif
            new("trinkets", "Полные карманы", "Найди три разных предмета."),
            new("collection", "Коллекционер", "Найди шесть разных предметов."),
            new("two_echoes", "Два эха", "Найди «Обратную связь» и «Эхо»."),
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            new(ExpansionItemProgress.First, "Чужая частота", "Найди первый предмет из набора искажённого сигнала."),
            new(ExpansionItemProgress.Six, "Шесть голосов", "Найди шесть разных предметов из набора искажённого сигнала."),
            new(ExpansionItemProgress.Complete, "Эфир собран", "Найди все двенадцать предметов из набора искажённого сигнала."),
#endif
            new("three_faces", "Знакомые лица", "Встреть три разных вида противников."),
            new("three_defeats", "Уже не страшно", "Победи противников трёх разных видов."),
            new("six_originals", "Вся шестёрка", "Победи Шептуна, Наблюдателя, Игрушку, Ползуна, Насмешника и Истерика."),
            new("the_choice", "У распутья", "Посети Комнату выбора."),
            new("sonyas_room", "На её стороне", "Посети Комнату Сони."),
            new("still_here", "Всё ещё здесь", "Посети Заброшенную комнату."),
            new("exchange", "Из рук в руки", "Соверши первый обмен."),
            new("without_a_scratch", "Без царапины", "Выйди из CHILDHOOD I, не получив урона за забег."),
            new("other_way", "Другой дорогой", "Зачистил опасную комнату на обходном маршруте."),
            new("held_steady", "Не дрогнул", "Выполнил необязательное условие боя."),
            new("unwritten", "За краем страницы", "В альбоме осталось ещё немного места."),
            new("first_challenge_win", "Другое правило", "Впервые выйди из отдельного испытания победителем."),
            new("ten_challenge_wins", "Десять правил", "Собери трофеи десяти разных испытаний."),
            new("hard_childhood_done", "Ничего лёгкого", "Пройди CHILDHOOD I на высокой сложности."),
            new("hard_big_mouth", "Не перекричишь", "Победи Большого Рта на высокой сложности."),
            new("hard_no_signal", "Тишина в эфире", "Победи Нет сигнала на высокой сложности."),
            new("hard_mr_cuddles", "Последняя нитка", "Победи Мистера Обнимашку на высокой сложности."),
            new("hard_all_bosses", "Трое за дверью", "Победи всех трёх боссов CHILDHOOD I на высокой сложности."),
            new("hard_flawless", "Ни одной царапины", "Пройди CHILDHOOD I на высокой сложности без урона."),
            new("hard_low_health", "На последнем дыхании", "Пройди CHILDHOOD I на высокой сложности с 1 ОЗ или меньше."),
            new("first_daily_win", "Первый листок", "Впервые победи в зачётном ежедневном забеге."),
            new("daily_win_streak", "Три дня подряд", "Выиграй зачётные забеги трёх дат UTC подряд."),
            new("daily_score", "Поля в тетради", $"Набери {DailyRunLedger.ScoreMilestone} очков за зачётную ежедневку."),
            new("daily_high_score", "Страница на память", $"Набери {DailyRunLedger.HighScoreMilestone} очков за зачётную ежедневку."),
        };
    }
}
