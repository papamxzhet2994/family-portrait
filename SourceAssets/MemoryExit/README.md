# Проектор воспоминаний

Скрипты создают исходную геометрию, собственные текстуры и неподвижные кадры из существующих переходов проекта. Все игровые ресурсы размещены в `Assets/_Game/Resources/MemoryExit`. Новых аудиодорожек нет.

Воспроизведение из корня полного репозитория (Blender 4.3.2, Python с Pillow/NumPy, FFmpeg; исходные MP4 должны быть загружены):

```sh
DEST="$PWD/Assets/_Game/Resources/MemoryExit"
mkdir -p "$DEST" /tmp/memory-exit-preview
python SourceAssets/MemoryExit/paint.py "$DEST"
python SourceAssets/MemoryExit/frames.py
blender -b -t 4 --python SourceAssets/MemoryExit/build.py -- "$DEST" "$DEST/Frames/floor-transition-family-portrait.png" /tmp/memory-exit-preview --no-preview
python SourceAssets/MemoryExit/metadata.py
blender -b --python SourceAssets/MemoryExit/verify_fbx.py -- "$DEST/ProjectorAssembly.fbx"
```

Без `--no-preview` Blender дополнительно строит два модельных рендера. Модельный рендер не заменяет проверку с камерой Unity. Для оригинальной сборки сохранены шесть отдельных мешей, два локальных центра катушек и общий UV-атлас. Контрольный FBX содержит 28 588 треугольников.

В Unity новый внешний вид устанавливается на существующий маркер при запуске арены; старый визуал остаётся отключённым резервом, а логика взаимодействия, сохранений и переходов общая. EditMode-тесты: `MemoryExitTests`.
