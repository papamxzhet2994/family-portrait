# Артикуляция семьи

`MouthOpen` — геометрическая форма размыкания губ на лицах Сони, Елены и Виктора. Нейтральная сетка, позы скелета, UV, нормали, материалы, зубы, язык, причёски и очки Виктора сохранены. Форма двигает губы, подбородок и внутренние петли рта; на зубах и языке одноимённая форма слегка открывает резцы и отводит кончик языка. Кость Jaw отдельно ведёт нижние зубы и язык и больше не деформирует наружную сетку второй раз.

Форма получена из исходной анатомической сетки и CC0-таргета `mouth-open.target` MakeHuman System Assets (Data Collection AB, Joel Palmius, Jonas Hauquier, на основе работы Manuel Bastioni). [Исходники MakeHuman и лицензия](https://github.com/makehumancommunity/makehuman). Таргет ослаблен до 65%, верх лица и затылок защищены плавной маской. UV исходной сетки определяют соответствия, не меняя исходные координаты.

Исходником экспорта остаётся `Family_Portrait_Characters_V4_2.blend` из полного архива персонажей. Скрипту также необходим каталог `makehuman/data` с сеткой `3dobjs/base.obj` и таргетом `targets/expression/units/caucasian/mouth-open.target`. Из корня репозитория:

```sh
blender -b --python SourceAssets/Character/FamilyMouth/build_family_mouth.py -- \
  --blend /path/Family_Portrait_Characters_V4_2.blend \
  --makehuman-data /path/makehuman/data --out /path/new-fbx --preview /path/frames
blender -b --python SourceAssets/Character/FamilyMouth/verify_family_mouth.py -- \
  /path/unchanged-fbx /path/new-fbx
```

Команда проверки сравнивает базовую сетку и нормали, UV, материалы, позы костей и веса несвязанных с ртом частей, затем проверяет рабочую форму. На трёх новых FBX пройден повторный импорт Blender 4.3.2. Во внешнем редакторе и Unity Play Mode эта проверка не выполнялась.
