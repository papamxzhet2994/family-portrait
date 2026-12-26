# Бытовые детали CHILDHOOD I: происхождение и подготовка

- [Dusk House PSX — Free Kitchen, GameDevDeck](https://gamedevdeck.itch.io/dusk-house-psx-free-kitchen), CC0 1.0: 32 сетки (18 предметов, 6 декалей, 8 строительных модулей).
- [PSX Soviet Apartment Props 1.1, Flipperside / PSXgraphics](https://flipperside.itch.io/psx-soviet-apartment-props), CC0 1.0: 10 моделей. Тяжёлые здание, кровать и тележка доступны в библиотеке, но в игровые комнаты не добавлены.
- [PSX Everyday Clutter Free (официальное демо), heyheythere](https://heyheythere.itch.io/psx-everyday-clutter#demo), CC BY 4.0: 12 моделей. Полная платная версия не использована.
- [Food Kit 2.0, Kenney](https://kenney.nl/assets/food-kit), CC0 1.0: 200 моделей.

**Атрибуция для сборки:** PSX Everyday Clutter Free by heyheythere — https://heyheythere.itch.io/psx-everyday-clutter — [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Изменения: сведено к статическим FBX с единым масштабом и опорой на пол, удалены вырожденные треугольники, переназначены материалы URP и приглушена палитра, удалены сторонние демо и код. Исходные лицензионные файлы находятся рядом с этим README.

`prepare.py` принимает корневую папку распакованных официальных архивов и готовит FBX, нормализованные сетки, материалы, текстуры и каталог. Для Dusk House используется вложенный архив Models FBX/GLB. Unity не нужна для запуска скрипта. В обычной игре Blender и исходные архивы не нужны. Сторонние шейдеры, сцены, скрипты, плагины и другие экспортные дубликаты в Unity-проект не импортированы.

Готовая библиотека находится в `Assets/_Game/Art/Environment/Stage04/RoomClutter`. Реальная расстановка задана в `Placement.csv` и записана в существующие префабы; изменить её можно в Inspector или CSV. Команда `Family Portrait → Stage 04 → Build Interior and Gallery` использует тот же CSV. Библиотека из 254 моделей намеренно не добавлена целиком в старую демонстрационную сцену; префабы с размещёнными предметами работают независимо от галереи.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
