# Адам: low-poly модель с нуля

`AdamRebuild.blend` — редактируемая новая сетка с оригинальным атласом, ручной развесовкой, раздельными наушниками и мимикой. Модель, материалы и атлас сделаны для FAMILY PORTRAIT без фотоскана и сторонних деталей. Существующий скелет (30 узлов), позы, крепления и клипы сохранены для общего префаба и вступления V4.

- `Body` — куртка, джинсы, кеды, лицо с полостью рта, зубами и языком. Кисти и колени плавно переходят между двумя соседними костями, лицо целиком привязано к Head. `Scream` раскрывает рот и двигает брови и веки; `Phone Smile` остаётся доступен Timeline. Мутации по-прежнему отдельны от выражений.
- `Neck_Headphones` — отдельная сетка с ободом, амбушюрами, шарнирами и кабелем. Чашки на шее держатся на груди, кабель переходит между грудью и позвоночником. `Adam_Headphones_Worn` — жёсткая версия для головы и рук; использует те же крепления, что и прежде. В Blender она отключена в обычном превью, чтобы не было двух пар одновременно.
- Unity импортирует обе скинированные сетки вместе с их скелетом из `Assets/_Game/Art/Models/YoungMan/YoungMan.fbx`. Второй скинированный FBX и пересадка весов во время запуска удалены. `YoungManGameplay` выбирает свой контроллер напрямую, V4 продолжает управлять своими актёрами через Timeline.

## Сборка

Генератор формы — `build_adam.py`; для ручной правки откройте .blend и экспортируйте `Hero_Rig`, `Body`, `Neck_Headphones` как FBX в режиме Selection Only, отключив Bake Animation, Add Leaf Bones и Apply Modifiers. Оси -Z Forward / Y Up, Apply Scalings: FBX Units Scale. `Adam_Headphones_Worn` экспортируется отдельно. Не меняйте имена сеток, костей или форм, на которые ссылаются префабы и Timeline.

Из корня проекта, Blender 4.3+:

```sh
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/build_adam.py -- \
  --rig-fbx Assets/_Game/Art/Models/YoungMan/YoungMan.fbx --output /tmp/adam
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/merge_geometry.py -- \
  Assets/_Game/Art/Models/YoungMan/YoungMan.fbx /tmp/adam/AdamMeshDonor.fbx /tmp/adam/YoungMan.fbx
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/verify_adam.py -- /tmp/adam/YoungMan.fbx
```

Перенесите проверенный `YoungMan.fbx` поверх игрового FBX, не меняя .meta. При изменении атласа и положения наушников обновите `Adam_Rebuild_Atlas.png` и `AdamHeadphonesWorn.fbx` в папке `Art/Models/AdamPlayable`. FBX-сборщик переносит геометрию, веса и формы, оставляя исходные матрицы привязки, внутренние идентификаторы, анимационные данные и иерархию нетронутыми. Это не переэкспорт кат-сцены.

В Unity: **Family Portrait → Validation → Check Playable Adam**. Для визуальной проверки: `CharacterShowcase` (бег, крик, поворот камеры), `Childhood` (бег с атакой, урон и падение) и V4 (снять и надеть наушники, речи и крик).

## Импорт нового взрослого Адама

Описанная выше low-poly сборка оставлена как архивный вариант, не перезаписывайте
ею текущий `YoungMan.fbx`. Для новой модели исходник — присланный
`Protagonist-Face-Rig.fbx` (SHA-256 `b1c65416e05bdceb32aabbcefde6e0c021bab4f5f7b27244f83e50dbe9c623b9`).
Кости из игрового FBX и кинематографическая система пальцев из прежнего портрета
остаются исходными; FBX с формами рта не содержал скелета тела.

Из корня проекта в Bash:

```sh
mkdir -p /tmp/adam-owner
git show 9a0b3bc:Assets/_Game/Art/Models/YoungMan/YoungMan.fbx >/tmp/adam-owner/OriginalYoungMan.fbx
blender -b --disable-autoexec --python-exit-code 1 \
  -P SourceAssets/Character/AdamRebuild/import_supplied_adam.py -- \
  --source /path/to/Protagonist-Face-Rig.fbx --game /tmp/adam-owner/OriginalYoungMan.fbx \
  --portrait Assets/_Game/Resources/FamilyAlbumCut/Portrait/AdamPortrait.fbx \
  --work /tmp/adam-owner --atlas /tmp/adam-owner
blender -b --disable-autoexec --python-exit-code 1 \
  -P SourceAssets/Character/AdamRebuild/verify_adam.py -- /tmp/adam-owner/YoungMan.fbx
```

Перенесите `YoungMan.fbx` в папку `Art/Models/YoungMan`, `AdamCinematic.fbx` в
`Resources/FamilyAlbumCut/Portrait/AdultAdam.fbx`. Не меняйте Unity `.meta`.
Текстуру цвета сохраните в `Art/Models/AdamPlayable/Adam_Color.jpg` (2048², JPEG 92);
карту нормалей уменьшите до 1024² и сохраните рядом как `Adam_Normal.png`.
Выходной `AdamRigged.blend` предназначен для ручной правки кинематографической
сетки; исходные сырые выгрузки не нужны в Unity.

### Кисти и предплечья в интро

При сборке `AdamCinematic.fbx` модуль `portrait_hands.py` переносит обе кисти
с весами фаланг из объекта `Adam articulated palms` в `AdamPortrait.fbx`.
Он закрывает открытые кончики пальцев, соединяет запястья с локтями рядами
поперечных сечений и использует участок кожи из существующего атласа Адама.
Для исходной сетки из 5 924 вершин результат до импорта в Unity содержит
10 048 вершин и 20 064 треугольника. Операцию выполняют один раз при сборке.

Дочерние кости `Forearm_LBase`, `Forearm_LMid`, `Forearm_RBase` и `Forearm_RMid`
влияют только на поверхность предплечий. Кости `Forearm_LHinge` и `Forearm_RHinge`
получают половину угла сгиба, чтобы сохранить объём локтей при подъёме рук
к наушникам. Кисти остаются дочерними узлами
`Forearm_L` и `Forearm_R`. В Unity их поворот распределяет `AlbumRig.Limb.RelaxWrist`.
Для правок хвата служат `AlbumFingers.cs` и `IntroAlbumPresentActing.Props.cs`.
Игровой `YoungMan.fbx` этот проход пропускает.

## Подготовка к игровым движениям

У готового `YoungMan.fbx` уже сглажены веса на бёдрах, рукавах и у щиколоток. После **новой** сборки исходной модели примените этот проход один раз к результату объединения сеток. Для исходного и итогового FBX нужны разные пути. Повторный запуск на уже сглаженной модели меняет развесовку.

```sh
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/refine_motion_weights.py -- /tmp/adam/merged.fbx /tmp/adam/weighted.fbx
```

Скрипт меняет только веса сетки Body. Исходные вершины, скелет, точки крепления, формы лица и встроенные клипы сохраняются. После импорта проверьте оба префаба командой `Family Portrait/Validation/Check Playable Adam`.

Отдельные анимации игрового контроллера генерируются из корня проекта командой `python SourceAssets/Stage02/AdamPlayable/build_playable_clips.py`. В `adam_motion.py` задаются позы, траектории стоп и моменты контакта с полом. За основу взята исходная поза в первом кадре общего клипа `YoungMan/Death`. Её изменение требует повторной проверки движений.

В контроллере `AdamPlayable` длительное ожидание живёт в отдельном состоянии `Idle`, а короткая нейтральная поза в дереве `Locomotion` сохраняет прежний темп шага. Слой `Impact` использует маску верхней части тела и клипы `HurtFront`, `HurtBack`, `HurtLeft` и `HurtRight`. Сторона в названии указывает, откуда пришёл удар относительно Адама.

Генератор клипов сохраняет правки графа в Unity. Ему нужны существующие `AdamPlayable.controller` и файлы `.anim.meta`. При изменении фазы жеста в `idle()` проверьте границы прерывания жеста и мимику в `HeroRig`. Независимую проверку неподвижности ступней и направлений удара можно запустить через `AdamMotionTests` в Play Mode.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
