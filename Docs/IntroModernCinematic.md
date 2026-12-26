# Вступление FAMILY PORTRAIT: новая постановка

Этот проход затрагивает только `Intro.unity` и её Timeline. Сценарий V4, 21 реплика, 100,20 секунды, музыка, переход в CHILDHOOD I и пропуск удержанием кнопки остались прежними. Игровая камера, проходы, этажи и основной игровой облик Адама не менялись.

| Время | Задача кадра и игры актёров |
| --- | --- |
| 0,00–32,80 | Начать на уровне стола. Контраст тёплого стола и холодного окна. После резкого вопроса Адама кадр задерживается на нём, затем переходит к ответной реакции Сони. |
| 32,80–50,30 | Общий кадр собирает семью для снимка. Ось сохраняется через затвор и отпечаток. Не направлять всех в одну «улыбку для камеры»: у каждого своя задержка и степень участия. |
| 50,30–69,20 | Уйти вслед за Адамом в коридор. После щелчка двери домашние звуки остаются за стеной. Экран телефона остаётся резким; взгляд и руки важнее движения камеры. |
| 69,20–89,18 | Тихий холодный свет спальни, остатки домашнего тепла от отражённой лампы. Фокус медленно сближается на лице, но положение двери и расстояние до Адама остаются понятными. |
| 89,18–100,20 | После крика дать прочитать последствия. Титр FAMILY PORTRAIT появляется в паузе у двери и исчезает до ухода в неизменённый верхний игровой ракурс. |

## Редактирование

- Открыть `Assets/_Game/Scenes/Intro.unity` и выбрать `Opening · Timeline`. Положение кадра и фокус редактируются в собственном треке кадров; свет, экспозиция и тени существуют отдельно от постоянных настроек URP игры.
- `IntroModernActing` запекает реакции, взгляды, веки, мимику и жесты в исходные треки, сохраняя точные связи с объектами. Отдельные клипы из библиотеки рассчитаны на исходные риги. Кривые речи используют запись и фонетические классы русского текста; это не автоматическое точное распознавание каждой фонемы.
- Одежда и поверхности персонажей работают на отдельных киношных копиях материалов и мешей. Материалы и формы реквизита запекаются из исходников; в Player эти инструменты не запускаются.
- Звуки квартиры, часов, ткани, шагов и предметов размещены на Timeline. Оригинальные музыкальные файлы и актёрская озвучка не перезаписывались.
- Команда `Family Portrait → Cinematics → Author modern opening` предназначена для сборки поверх исходных Intro/Opening V4 из истории Git. На готовой сцене от повторной запеканки защищает маркер.

## Проверки

`IntroCinematicPlayModeTests` проверяет естественное окончание и передачу управления, повторный запуск и пропуск, а также кадры с камеры при заданном `FP_INTRO_CAPTURE_DIR`. Установка `FP_INTRO_FULL_PLAYBACK=1` проигрывает все 100,20 секунды без перемотки и записывает диагностические времена кадров редактора. Они не равны производительности отдельной Windows-сборки.

Windows, Unity 6000.3.19f1, D3D11: 11 Edit Mode и 3 Play Mode проверки прошли. Прогон включал все 100,20 с без перемотки, повторное открытие, пропуск, передачу управления и 12 кадров с камеры. Отдельная Windows-сборка для замера 60 FPS не тестировалась. Риги взрослых сохраняют прежние кисти без самостоятельной анимации пальцев.

## Второй визуальный проход

Холодный вечер за окном противопоставлен тёплой настольной лампе. Свет выставлен отдельно для стола, коридора и спальни. Крупный план Адама и ответный кадр Сони перенастроены под взгляды и мимику. У окна появился рисунок вечернего города, у субтитров — нейтральная тёмная подложка. Основа стиля и общий рендерер игры не менялись.

Для повторного запекания после сборки сцены V4 использовать `Family Portrait → Cinematics → Refine cinematic look`. Повторный нативный прогон без перемотки, повторное открытие, пропуск, переход и 12 кадров прошли. Четыре предупреждения URP о бюджете теней пришлись на принудительный съём кадров; профиль standalone по-прежнему не замерялся.

## Второй проход актёрской анимации

- Напряжение за столом теперь читается и по тем, кто молчит. Адам подаётся вперёд перед первой репликой и закрывается после сравнения. Соня сначала смотрит на брата, потом поворачивается к Елене и делает короткий незаконченный жест. Елена и Виктор реагируют в разном темпе, а перед фотографией не одновременно переводят взгляд.
- В спальне первый стук обрывает движение Адама. Смена позы продолжается от головы к плечам, а перед ответом он замирает. Анимации крика, шагов и передачи наушников не переписаны.
- `Family Portrait → Cinematics → Refine listening and reactions` запекает реакции на пяти существующих треках. Повторный запуск на готовых клипах ничего не меняет. Монтаж, свет, диалог и музыка остаются в исходных треках. Пальцы на ригах взрослых по-прежнему не анимируются отдельно.


Windows, Unity 6000.3.19f1, D3D11: 4 Play Mode и 1 Edit Mode проверка прошли. Проверены полный проход 100,20 с, пропуск, повторный вход, плавность и перемотка реакций. Получено 17 кадров из камеры Unity. При сравнении YAML изменились только пять объектов AnimationClip, остальные 270 объектов Timeline совпадают. Отдельная Windows-сборка не тестировалась.

## Режиссёрский монтаж

Новая версия целиком переставляет съёмку вступления (36 планов, 100,20 секунды). Озвучка, музыка, сюжет, фотовспышка в 46,22 с и финальная передача управления не перемещены.

- **Застолье.** Сначала свечи на уровне стола, затем читаемый общий план. На реплике-сравнении камера возвращается к Адаму до конца фразы, чтобы показать, как она на него действует. После вопроса меняются точки внимания: попытка Сони поддержать Адама и её ответная тишина.
- **Снимок.** Телефон, отказ и ожидание затвора образуют отдельную серию планов; взгляд меняется, положение семьи перед камерой сохраняется. Фотовспышка подчиняется настройке доступности.
- **Коридор и спальня.** Тёплая гостиная остаётся позади. Путь до двери, движение руки к колену, недописанное сообщение и ожидание перед криком показаны с разной дистанции. Температура света у кровати отличается от гостиной; игра по-прежнему принимает тот же финальный верхний ракурс.
- Жесты Елены и Сони и опора ладони Адама дополняют исходные позы. Ноги, маршруты, контакты с дверью, телефоном и наушниками не запекаются заново. Движение свечей запекается отдельным треком.

Для воспроизведения поверх версии до этого монтажа: `Family Portrait → Cinematics → Author director's cut`, затем `FamilyPortrait.Editor.IntroDirectorBlocking.Apply`. После авторинга полезно запускать обычную «Новую игру», а не открывать сцену отдельно: это проверяет загрузку первой комнаты и пропуск.


Проверка смены планов: DirectorCutStartsOnMovingCandlesAndOpensOutToTheFamily.

Финальный нативный прогон: Unity 6000.3.19f1, Windows D3D11, 5 Play Mode и 1 Edit Mode проверка. Полное проигрывание без перемотки, повтор, удержание для пропуска, новый план свечей и захват кадров. Эффект крика использует преломление кадра на отдельном материале только в интро. Боевая волна неизменна. Производительность standalone не измерялась.

## Dinner blocking: the conversation changes where people are

At the comparison, Sonya pushes her chair back, gets up during her reply,
goes around the table, and stops before offering Adam a way out. She holds
at the side of the table, leaving Viktor a clear path to the portrait marks.
Elena makes a separate rise and crosses towards Adam before the picture.
Adam stays seated after his refusal; the widened shot then keeps his and
Viktor's staggered rise in frame. The camera follows those actions rather
than cutting to another seated speaker.

`IntroFamilyBlockingCut.Apply` (Family Portrait → Cinematics → Author dinner
blocking) is an authoring pass for the prior director's cut. It creates
three external AnimationClips for the two actors and moved chairs. Body and
chair curves share the same time map. The original IK contacts and portrait
positions are retained; face and speech channels keep their original clock.
The final film is still 100.20 s; no new dialogue, music, or gameplay camera.
The nine new sound cues reuse the bundled wood and chair foley.

Native Play Mode coverage includes the two rises, successive steps, chair
travel, repeatable Timeline seeks, and the original full playback and skip
routes into gameplay. Captured frames show the crossing and the room from
the revised camera. See also `IntroCinematicSoundTests` for the unchanged
music sources.

## Film finish: lighting and material geometry

The opening camera uses a private URP renderer with more defined contact
shadows. It occupies the second slot on both quality levels; existing
gameplay cameras retain each quality level's original default renderer.
Dining light now separates the warm practicals from cool evening fill;
a small local light shapes faces near the sideboard without flooding the
back wall. The opening profile uses ACES highlight rolloff. Bedroom and hall key shadows are refined independently. A final
readability pass gives Sonya and Adam local facial fill and rounds door,
latch, mirror and bed trim without moving contact points.

`IntroFilmFinish.Apply` rounds the actual furniture geometry in place,
including wood edges, chair pads, rails, picture frames, and the CRT
housing. `IntroFilmSetDetail.Apply` adds a sewn lampshade, convex screen,
folded party pennants on a cord, and pressed cutlery. Mesh replacements
use the original prop transforms; acting and furniture animation are
unchanged. Four original tileable materials have separate 768×768
color/normal plates: satin walnut, woven cotton, botanical wallpaper,
and aged linoleum. All material overrides are on the Intro set, not
on the gameplay prefabs.

`IntroFilmSetTests` checks the two default renderer slots, selected set
meshes, and their imported PBR textures. The runtime camera capture test
uses the ordinary New Game route and records matching cuts for visual
comparison. There is no standalone performance benchmark in this pass.

## Крупный план праздничного стола

В первой сцене исходный цилиндр и полусферы заменены оригинальной моделью домашнего шоколадного торта: неровные коржи и прослойки крема, глазурь с отдельными потёками, насадки крема со звёздчатым сечением, смородина и завитки шоколада. У торта свои карты цвета и рельефа. Под ним и у каждого прибора новая фестончатая посуда с цветной каймой; у салфеток смоделированы сгибы.

`IntroBirthdayTable.Apply` запекает ассеты для `Intro.unity` и не меняет общий префаб столовой. Пять свечей, их анимированные узлы, свет и исходные кадры Timeline остаются на прежних местах. `BirthdayTableUsesNewSculptedModelsWithoutMovingAnimatedCandles` проверяет привязки, габариты, посуду и свечи.
## Финальная модель медовика из Blender

- Редактируемый источник: **SourceAssets/Environment/Intro/BirthdayCake/AdamBirthdayCake.blend**. В сцене Blender есть исходные слои, крошка, шоколад, ягоды и неразрушающие модификаторы. **adam_cake.py** воспроизводит модель, карты и студийный рендер в Blender 5.2.
- Unity импортирует **AdamBirthdayCake.fbx** шестью группами материалов. Карты цвета и рельефа входят в проект; игровым эффектам и камерам материал не назначается. Модели посуды и салфеток из предыдущего прохода остаются.
- **IntroBlenderBirthday.Apply** устанавливает обновлённый экспорт для сцены Intro. Старый торт удалён из кадра. Пять привязок свечей, их анимация, музыка, актёрские треки и монтаж сохраняются.

## Dining-room and bedroom lighting review

The opening now uses a softer dining key, a cool separation light by the window, and a warm, local bounce on the family photo wall. Foreground furniture is readable without bringing the whole room up to the brightness of the table. The bedside lamp gives Adam a warm edge against the window. The CRT glass keeps its baked room reflection; only its punctual-light specular is disabled. The bedroom trip signal is unchanged.

This pass preserves the new Elena, Viktor and Sonya performance tracks. It does not change the cut, camera path, geometry, gameplay lighting or release tag. The opening camera was captured at 35 authored beats in Unity 6000.3.19f1 on Windows/D3D11, either side of the change. Four targeted PlayMode checks passed: camera capture, candle-to-family reveal, replay plus skip into Childhood, and visible actors' hand clearance.

## Small personal props

Three original Blender props are installed at real-world scale: an open matchbox and spent matches by the birthday cake, a bakelite corridor switch with slotted screws, and Adam's marked cassette with a loose leader on the bedroom notebook. The switch's old visual is hidden; the new meshes are decorative and add no colliders, interactions or Timeline tracks. Source and regeneration script are in SourceAssets/Environment/Intro/PersonalProps. The Unity menu item **Family Portrait → Cinematics → Place personal props** can reapply the placement.

Unity 6000.3.19f1 on Windows: six EditMode checks cover asset placement, scale and existing art; three PlayMode checks cover authored camera beats, the candle reveal, and replay/skip into Childhood.

## Family photograph finish

The camera sensor still supplies both the live phone preview and the one captured 960×540 image. Only the cinematic replay of the captured image uses photographic paper: warm matte stock with fine stable grain, a slightly heavier bottom margin, and softly printed blacks. The shader insets both axes uniformly, so it does not distort or crop the actors. The outcome of the shutter, its timing, its accessibility control, and the original photo RenderTexture are unchanged. Rewinding behind the shutter hides the old print.

This branch includes the family gaze, blink and weight-shift work from main commit 5629fad. Unity 6000.3.19f1 on Windows passed nine intro PlayMode checks (including continuous playback, the visible actors, and skip/restore) and six art and prop EditMode checks.

## Family portrait blocking

The visible family now settles into the portrait during 44.66–48.16 s. Elena inclines toward Adam; Sonya leans in with her shoulders and elbow relaxed; Viktor finishes the jacket adjustment before the shutter and lowers his hand. Adam's posture remains deliberately guarded. The three baked clips change only upper-body rotations near the shutter, leaving their existing floor marks, facial reactions, the lens, timing, audio and later shots intact.

Four Windows Unity PlayMode checks cover the camera frames, the portrait and lowered wrists, visible hands against face and clothing surfaces, and replay/skip into Childhood.

## Family portrait: hands and foot placement

The correction focuses on Viktor and Sonya between 44.36 and 48.36 s. Viktor now lets both wrists settle by his sides, with the three phalanges of each long finger individually curled; bone lengths and mesh scale are unchanged. Sonya gathers her left foot inward with a short lift, keeps her right foot as the support, and tucks both elbows closer. Elena, Adam, the sensor and shutter timing are unchanged.

Four Windows Unity PlayMode checks cover the camera frames, both actors' final wrist and shoe placement, the visible hands against face and clothing surfaces, and replay/skip into Childhood.

## Family portrait: candid gestures

Viktor's right hand settles near the bottom corner of his jacket while the left stays loose. Sonya leans toward Adam and glances at him while one hand finds the cuff of the other sleeve. Their gestures are asymmetric, with a small approach and release arc to avoid pulling the forearms or fingers through the clothing. The previously planted foot positions are carried over, and only the active clips' upper-body rotations are changed near the photograph. Adam, Elena, the real phone sensor, and the timing of the cut and shutter are unchanged.

## Quiet motion throughout the intro

Elena, Viktor and Sonya have staggered breathing and attention shifts during dinner, the photo and the pauses after it. Adam has separate held-pose beats at the table and in the bedroom. Existing foot marks, prop contacts, dialogue timing, phone photograph and cinematography remain as authored. No camera shake is added.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
