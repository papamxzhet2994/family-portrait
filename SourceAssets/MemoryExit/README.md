# Проектор воспоминаний

Скрипты создают исходную геометрию, собственные текстуры и неподвижные кадры из существующих переходов проекта. Все игровые ресурсы размещены в `Assets/_Game/Resources/MemoryExit`. Новых аудиодорожек нет.

Модель и материалы созданы для проекта и остаются рабочей версией. Основной визуальный ориентир — Little Nightmares. Экран наклонён к игровой камере, на корпусе видны две катушки, а на паркет ложится янтарный свет. Изменения 26 декабря проверены в Blender 5.2.1.

Для повторной сборки геометрии достаточно Blender и готовых PNG в репозитории. Для полной пересборки нужны также Python с Pillow/NumPy, FFmpeg и исходные MP4. Команды запускаются из корня проекта.

```sh
DEST="$PWD/Assets/_Game/Resources/MemoryExit"
mkdir -p "$DEST" /tmp/memory-exit-preview
python SourceAssets/MemoryExit/paint.py "$DEST"
python SourceAssets/MemoryExit/frames.py
blender -b --factory-startup -t 4 --python SourceAssets/MemoryExit/build.py -- "$DEST" "$DEST/Frames/floor-transition-family-portrait.png" /tmp/memory-exit-preview --no-preview
python SourceAssets/MemoryExit/metadata.py
blender -b --python SourceAssets/MemoryExit/verify_fbx.py -- "$DEST/ProjectorAssembly.fbx"
```

Без `--no-preview` Blender дополнительно строит два модельных рендера. Модельный рендер не заменяет проверку с камерой Unity. Контрольный FBX содержит 26 366 треугольников, шесть мешей и общий атлас. Катушки вращаются вокруг короткой локальной оси. В UV меша ProjectorBeam разнесены луч, два ореола, 38 пылинок и контактные тени. При изменении наклона и размеров экрана нужно синхронизировать базис луча в MemoryExitPresentation.MakeLights.

В Unity проектор устанавливается на существующий маркер при запуске арены. Старый визуал остаётся отключённым резервом. Для взаимодействия достаточно попасть в исходный радиус маркера или подойти на 0,92 м к столику. Расстояние измеряется по полу от середины между катушками. На переход по-прежнему требуется нажатие. Проверки находятся в MemoryExitTests, AlternateBossPlayModeTests и CheckpointTransactionsPlayModeTests.
