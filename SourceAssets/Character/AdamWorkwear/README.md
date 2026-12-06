# Адам · рабочая куртка

3D-версия согласованного образа: узкое лицо с усталыми глазами, небрежные волосы, свободная рабочая куртка на пуговицах, серая толстовка с опущенным капюшоном, тёмный деним и красные наушники. Куртка, капюшон, ворот, карманы и амбушюры имеют реальную геометрию. Проработка крупного плана сохраняется в V4, а сверху читаются капюшон и красный обод. Это стилизованный игровой персонаж, а не фотореалистичный скан.

- `AdamWorkwear.blend`: редактируемый исходник с упакованным атласом 2048×2048. Тело, наушники на шее и запасная модель для головы/руки лежат отдельно.
- `build_workwear.py`, `portrait.py`, `workwear.py`: воспроизводимая сборка.
- Runtime продолжает импортировать `YoungMan.fbx` из прежнего пути. Общий префаб, контроллеры, исходные клипы, кости, матрицы привязки и крепления V4 не заменяются.

## Мутации

`Blink`, `Fear`, `Anger`, `Scream`, `Hurt` и `Phone Smile` остаются выражениями. `Mutation_ThroatTension`, `Mutation_JawDistention` и `Mutation_SunkenCheeks` являются независимыми, выключенными по умолчанию формами для будущих предметов. Их можно накладывать одновременно с выражением и убирать через `AdamMutationMounts.ClearMutationShapes()`, не сбрасывая мимику. `SetMutationShape(name, weight)` принимает значения от 0 до 100. Глаза, губы и зубы находятся в общей координатной системе; наушники на шее и постановочные экземпляры на голове/в руках не входят в деформации лица. Для пристёгиваемых деталей остаются десять универсальных креплений. Новые предметы и выпадение мутаций в этой задаче не включены.

## Источники и экспорт

Базовая непрерывная анатомия, базовая кожа, нейтральные мишени и мимика — MakeHuman System Assets, CC0 (Data Collection AB, Joel Palmius и Jonas Hauquier, на основе работы Manuel Bastioni). Волосы — Cortu Johnstone, **Short Messy Hair**, CC0, изменены посадка, силуэт и тон. Брови — MakeHuman System Assets, CC0. Одежда, кисти после подгонки, наушники и правки атласа подготовлены для FAMILY PORTRAIT. Лица и текстуры не проецируются из картинки концепта. Ссылки на исходники: [MakeHuman](https://github.com/makehumancommunity/makehuman), [системный CC0-пакет](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip), [CC0-пакет hair01](https://files.makehumancommunity.org/asset_packs/hair01/hair01_cc0.zip).

Для автоматической пересборки нужны Blender 4.3+, каталоги `makehuman/data`, `makehuman_system_assets` и CC0-каталог `cortu_short_messy_hair`. При ручной правке этих входных файлов не требуется: текстуры и готовые сетки упакованы в BLEND.

```sh
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamWorkwear/build_workwear.py -- \
  --rig Assets/_Game/Art/Models/YoungMan/YoungMan.fbx \
  --data /path/to/makehuman/data --system /path/to/makehuman_system_assets \
  --hair /path/to/cortu_short_messy_hair --output /tmp/adam
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/merge_geometry.py -- \
  Assets/_Game/Art/Models/YoungMan/YoungMan.fbx /tmp/adam/AdamMeshDonor.fbx /tmp/adam/YoungMan.fbx
blender -b --python-exit-code 1 -P SourceAssets/Character/AdamRebuild/verify_adam.py -- /tmp/adam/YoungMan.fbx
```

Перенесите проверенный FBX поверх игрового с сохранением .meta. Наушники для головы и атлас, если менялись, заменяются в `Art/Models/AdamPlayable`. **Family Portrait → Validation → Check Playable Adam** в Unity проверяет совместимость импорта и мутаций. Для просмотра откройте `CharacterShowcase`.
