# Взрослая Соня в семейном альбоме

В столовой и в коридоре используется рабочая модель V5b из локального варианта проекта `FP_DotIntroLatestApproved_20261230`. У неё сохранены пропорции версии V5b, пробор, тёмные волосы до плеч и куртка цвета пыльной розы. Образ Сони в детских воспоминаниях хранится отдельно.

## Авторы и материалы

- **MakeHuman Community**, системный набор MPFB 2.0.18 под [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). В него входят базовая сетка человека, параметры формы, скелет с именами костей Mixamo Unity, кожа, глаза, брови, ресницы, зубы, язык, волосы, джинсы, футболка и кроссовки. [Описание набора](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) и [исходный архив](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip).
- **Elvaerwyn** создал [Hooded Sweat Jacket 1](http://www.makehumancommunity.org/node/1450) 17 апреля 2018 года. Имена в [наборе shirts02](https://files.makehumancommunity.org/asset_packs/shirts02/shirts02_ccby.zip) — `elvs_hooded_sweat_jacket1` и `ladieshoodiedown1`. Лицензия [Creative Commons Attribution 2.5 Sweden](https://creativecommons.org/licenses/by/2.5/se/). В FAMILY PORTRAIT куртку перекрасили, подогнали по фигуре взрослой Сони и привязали к скелету. Автор и лицензия указаны в титрах главного меню. [Условия использования наборов MakeHuman](https://static.makehumancommunity.org/assets/assetpacks/faq.html).

Для создания исходника использованы Blender 5.2 и расширение [MPFB](https://extensions.blender.org/) 2.0.18. Код расширения в игру не входит. [Упакованная сцена и порядок экспорта](../SourceAssets/Character/SonyaMakeHuman/README.md) позволяют редактировать модель без установки расширения.

## Модель, мимика и движение

- В `Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx` сохранена прежняя ссылка Unity на взрослую Соню. Скелет Generic содержит 64 кости. Экспорт использует метры, ось Y вверх и направление −Z вперёд. Высота корня учитывает подошву кроссовок.
- Материалы и карты хранятся в `Assets/_Game/Art/Materials/SonyaMakeHuman`. У материала глаз включено отсечение по альфа-каналу. В FBX остаются исходные формы `Blink` и `MouthOpen`. В Unity `AlbumExpressionImporter` добавляет мимику, подстраивает движение нижних зубов и языка по весам челюсти и убирает задние пряди под капюшон.
- В `Cinematics/Intro/Opening.playable` используется `Sonya Dining Performance MPFB retarget.anim`. Положение рук и перенос веса для фотографии настраиваются в `IntroAlbumPresentActing.Photo.cs`. Контакт левой ладони с предплечьем Адама рассчитывается по деформированной сетке его руки.
- Для подхода к брату используется `SonyaHallwayWalk.anim` из [сцены прохода](../SourceAssets/Character/SonyaMakeHuman/HallwayMotion/SonyaHallwayMotion.blend). В ней 104 отсчёта при 30 кадрах/с. `IntroAlbumPresentActing.HallRetarget.cs` сводит последнюю опору с позой разговора за 0,38 с и привязывает ручку сумки к правой кисти. При изменении скелета нужно заново сверить калибровку стоп, клипы и хват.
