# Пайплайн персонажа

| Где | Что находится |
| --- | --- |
| `SourceAssets/Character/Hero.blend` | Редактируемые сетки, UV, материалы с упакованными текстурами, Generic-скелет, пять ключей формы, шесть Actions и кадр для просмотра. |
| `SourceAssets/Character/*.py` | Воспроизводимая сборка базовой геометрии, покраски и анимаций. |
| `SourceAssets/Character/References` | Референсы и происхождение материалов, используемых в разработке образа. |
| `SourceAssets/Licenses` | Учёт происхождения и лицензий новых художественных ассетов. |
| `Assets/_Game/Art/Models/Hero` | Экспортированный FBX в метрах. |
| `Assets/_Game/Art/Textures/Hero`, `Assets/_Game/Art/Materials/Hero` | Текстуры и материалы Unity. |
| `Assets/_Game/Art/Animations/Hero` | Редактируемые .anim, Animator Controller и маска верхней части корпуса. |
| `Assets/_Game/Prefabs/Characters/Hero.prefab` | Префаб со ссылкой на FBX, контроллером, мимикой и креплениями. |

## Художественная итерация

1. Откройте `Hero.blend` в Blender 5.2.1. Сетки можно править в Edit Mode, мимику — в **Object Data → Shape Keys**, движение — в **Dope Sheet → Action Editor**. Мимические ключи предполагают сохранение топологии вокруг глаз и рта.
2. Сбросьте веса ключей формы перед экспортом и перед сохранением .blend после экспорта. Выберите `Hero_Rig` и семь Mesh-объектов. Экспортируйте FBX со Scale 1, Apply Unit, Apply Scalings **FBX Units Scale**, Forward **−Z**, Up **Y**, All Actions и Bake Animation. Для сохранения ключей формы оставьте Apply Modifiers выключенным, для стабильной иерархии оставьте Add Leaf Bones выключенным. Сохраните имена костей, мешей, материалов и Actions.
3. Замените существующий `Hero.fbx` вместе с обновлёнными PNG, сохранив его `.meta`. Generic Avatar, Blend Shapes, привязки материалов и разметка клипов уже заданы в Unity. Шейдер персонажа — URP Lit, маска и точки крепления остаются редактируемыми.
4. При изменении Blender Actions перенесите обновлённые импортированные клипы в редактируемые .anim в `Art/Animations/Hero` или назначьте их в контроллере. Для просмотра откройте `CharacterShowcase.unity` и запустите Play Mode. После изменения иерархии проверьте пути верхней маски и десяти креплений.
5. Если сцена и префаб ещё отсутствуют, создайте их через **Family Portrait → Setup → Create Character Showcase**. Команда открывает уже существующую сцену и сохраняет ручные правки.

Режим первичной сборки, например в отдельном каталоге для сравнения с ручной версией

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
& $blender --background --python-exit-code 1 --python SourceAssets/Character/build_hero.py -- --root C:/Temp/FamilyPortrait-Hero
```

Команда сохраняет `.blend`, `.fbx` и PNG в указанном корне. Для правок в готовой модели используйте её исходный Blender-файл.

Описание параметров экспорта доступно в [руководстве Blender 5.2](https://docs.blender.org/manual/en/5.2/files/import_export/fbx_legacy.html).

## Игровая сборка героя

После правок исходника и реимпорта FBX выполните **Family Portrait → Setup → Build Gameplay Hero**. Команда берёт `Hero.prefab` как источник сеток и материалов и обновляет `HeroGameplay.prefab`, атлас и две запечённые сетки. Игровой префаб является результатом сборки. Материалы и геометрию редактируйте в источнике. После изменения анимаций обновите `.anim` перед сборкой игрового префаба.

- `Art/Materials/Hero/Gameplay` содержит атлас 2048×2048 с mip-уровнями и сжатием BC7 для Windows. Канал A хранит гладкость. UV0 исходных сеток должны лежать в 0…1.
- `Art/Models/Hero/Gameplay` содержит скинированное тело с мимикой и отдельные наушники. Сборка поддерживает до двух весов костей на вершину и проверяет согласованность bind pose.
- `HeroGameplay.prefab` готов для прямого использования со своим CharacterController. Для управления относительно камеры назначьте её Transform в поле View. При первом подключении в тестовой комнате команда назначает камеру и добавляет необходимые коллизии.

## Версия Young Man из GLB

В текущем игровом маршруте используется `YoungManGameplay.prefab`. Витрина использует анимируемый префаб `YoungMan.prefab`. Исходная игровая версия доступна через **Family Portrait → Setup → Use Original Hero**. Команда **Use Young Man Hero** подключает новую модель обратно в обе сцены.

| Где | Что находится |
| --- | --- |
| `SourceAssets/Character/YoungManHeadphones.blend` | Редактируемые тело, наушники, риг, ключи формы и Actions. Текстуры упакованы в файл. |
| `SourceAssets/Character/build_young_man.py` | Сборка из предоставленного GLB. Скрипты `young_man_mesh.py` и `young_man_rig.py` отвечают за геометрию, крепления, веса и лицо. |
| `Assets/_Game/Art/Models/YoungMan` | FBX с костями, мимикой и шестью клипами. Низ модели выровнен по полу. |
| `Assets/_Game/Art/Textures/YoungMan` | PNG 2048×2048 для цвета и 1024×1024 для металличности и гладкости. |
| `Assets/_Game/Art/Materials/YoungMan` | Общий URP Lit для тела и наушников. |
| `Assets/_Game/Art/Animations/YoungMan` | Редактируемые клипы, контроллер и маска верхней части корпуса. |

Пример воспроизводимой сборки во временный каталог

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
& $blender --background --python-exit-code 1 --python SourceAssets/Character/build_young_man.py -- --source 'C:/Users/papamxzhet/Downloads/young_man_headphones(1).glb' --root C:/Temp/FamilyPortrait-YoungMan
```

Сборка сваривает совпадающие позиции с сохранением UV по углам, упрощает сетку и переносит оригинальные карты на игровые разрешения. Ворот под гарнитурой и внутренность рта достраиваются на низкой сетке. Риг использует посадку костей под фигуру GLB и переэкспортирует шесть исходных постановок семейства Hero на этой посадке.

После ручной правки `.blend` экспортируйте новый FBX по настройкам из раздела выше. Сохраняйте его `.meta` и имена `Body`, `Neck_Headphones`, `YoungMan_Surface` и костей. При изменении Blender Actions перенесите обновлённые импортированные клипы в каталог `Art/Animations/YoungMan`.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
