# Адам · рабочая куртка

3D-версия согласованного образа: узкое лицо с усталыми глазами, небрежные волосы, свободная рабочая куртка на пуговицах, серая толстовка с опущенным капюшоном, тёмный деним и красные наушники. Куртка, капюшон, карманы и амбушюры имеют реальную геометрию. Рукава встроены в выкройку, а обе штанины соединены в пояс и посадку брюк. Проработка крупного плана сохраняется в V4, а сверху читаются капюшон и красный обод. Это стилизованный игровой персонаж, а не фотореалистичный скан.

- `AdamWorkwear.blend`: редактируемый исходник с упакованным атласом 2048×2048. Тело, наушники на шее и запасная модель для головы/руки лежат отдельно. Коллекция `03 · Blender review` содержит камеры общего, крупного и игрового планов. В `Body → Object Data → Vertex Groups` группы с префиксом `EDIT` выбирают волосы, одежду, кожу либо внутренние детали лица. В Unity эти группы не экспортируются.
- `build_workwear.py`, `portrait.py`, `tailored_body.py`: воспроизводимая сборка.
- Runtime продолжает импортировать `YoungMan.fbx` из прежнего пути. Общий префаб, контроллеры, исходные клипы, кости, матрицы привязки и крепления V4 не заменяются.

## Мутации

`Blink`, `Fear`, `Anger`, `Scream`, `Hurt` и `Phone Smile` остаются выражениями. `Mutation_ThroatTension`, `Mutation_JawDistention` и `Mutation_SunkenCheeks` являются независимыми, выключенными по умолчанию формами для будущих предметов. Их можно накладывать одновременно с выражением и убирать через `AdamMutationMounts.ClearMutationShapes()`, не сбрасывая мимику. `SetMutationShape(name, weight)` принимает значения от 0 до 100. Глаза, губы и зубы находятся в общей координатной системе; наушники на шее и постановочные экземпляры на голове/в руках не входят в деформации лица. Для пристёгиваемых деталей остаются десять универсальных креплений. Новые предметы и выпадение мутаций в этой задаче не включены.

## Источники и экспорт

Базовая непрерывная анатомия, базовая кожа, брови и мимика — MakeHuman System Assets, CC0 (Data Collection AB, Joel Palmius и Jonas Hauquier, на основе работы Manuel Bastioni). Волосы смоделированы как объёмные пряди, с рисованной фактурой вдоль прядей и общей подложкой. Под выцветшую рабочую куртку, деним и кеды адаптированы CC0-ассеты `male_casualsuit05` и `shoes05` из того же системного пакета. Переделаны посадка, материал, растяжение рукавов и коленей. Толстовка, капюшон, кисти после подгонки, наушники и правки атласа подготовлены для FAMILY PORTRAIT. Лицо и фактура не проецируются из картинки концепта. Ссылки: [MakeHuman](https://github.com/makehumancommunity/makehuman), [системный CC0-пакет](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip).

Для автоматической пересборки нужны Blender 4.3+, каталоги `makehuman/data` и `makehuman_system_assets`. При ручной правке этих входных файлов не требуется: текстуры и готовые сетки упакованы в BLEND.

```sh
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamWorkwear/build_workwear.py -- \
  --rig Assets/_Game/Art/Models/YoungMan/YoungMan.fbx \
  --data /path/to/makehuman/data --system /path/to/makehuman_system_assets \
  --output /tmp/adam
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/merge_geometry.py -- \
  Assets/_Game/Art/Models/YoungMan/YoungMan.fbx /tmp/adam/AdamMeshDonor.fbx /tmp/adam/YoungMan.fbx
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/verify_adam.py -- /tmp/adam/YoungMan.fbx
```

Перенесите проверенный FBX поверх игрового с сохранением .meta. Наушники для головы и атлас, если менялись, заменяются в `Art/Models/AdamPlayable`. **Family Portrait → Validation → Check Playable Adam** в Unity проверяет совместимость импорта и мутаций. Для просмотра откройте `CharacterShowcase`.

Отдельная проверка внешности: `verify_portrait.py -- prior.fbx current.fbx` сравнивает координаты портрета выше линии шеи и девять форм между версиями. Для одежды проверяются 186 поз из шести исходных клипов; FBX ограничен четырьмя нормализованными весами кости на вершину.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
