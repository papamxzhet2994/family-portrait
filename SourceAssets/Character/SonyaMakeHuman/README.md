# Соня V5b

В `Sonya_MakeHuman_V5b.blend` упакованы текстуры, маски исходной модели, формы лица и две позы для осмотра. Модель можно открыть в Blender 5.2 без дополнительных расширений. [Авторы, лицензии и устройство анимации](../../../Docs/SonyaMakeHuman.md).

## Повторный экспорт

Из корня проекта скопируй содержимое этого каталога в подкаталог `Source` новой рабочей папки, например `Builds/SonyaExport/Source`. Скрипты ожидают папку проекта на два уровня выше `Builds/SonyaExport`. Результат появится в `Builds/SonyaExport/Integration`.

```powershell
blender -b -t 1 --python Builds/SonyaExport/Source/export_sonya.py -- Builds/SonyaExport
blender -b -t 1 --python Builds/SonyaExport/Source/verify_export.py -- Builds/SonyaExport
python Builds/SonyaExport/Source/generate_unity_assets.py Builds/SonyaExport
python Builds/SonyaExport/Source/verify_unity_assets.py Builds/SonyaExport
```

В `export_manifest.json` и `reimport_audit.json` сохранены результаты проверки экспорта V5b. Ранние скрипты построения V2–V5 используют пути старых рабочих каталогов. Для сборки параметрической сетки с нуля нужны MPFB 2.0.18 и наборы MakeHuman System Assets и shirts02.

## Движение

В `HallwayMotion` хранятся сцена прохода, отдельный FBX, параметры опоры, исходные отсчёты и редакторский скрипт переноса на скелет портрета. В Unity уже сохранены два клипа для столовой и коридора. При правке материалов достаточно повторного экспорта модели. Если меняются длины костей, сверяй `retarget_calibration.json`, позу в конце шага и положение рук в кадре с фотографией.
