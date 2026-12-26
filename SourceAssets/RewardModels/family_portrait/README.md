# Семейный портрет
Оригинальная модель деревянной фигурной рамки с бумажным отпечатком и отдельной прозрачной пластиной стекла. Фотография основана на **первом кадре** существующей сюжетной заставки `Assets/_Game/Floors/ChildhoodII/Resources/FloorTransitions/family-portrait.mp4`: снято перспективное искажение и подготовлен бумажный отпечаток с полями. Все четыре персонажа — из утверждённого образа заставки, а не новые лица. Деревянная рама и текстура волокон созданы специально для этого предмета.

Повторная сборка из корня репозитория (Python 3 с Pillow / ffmpeg и Blender 4.3):
```sh
python SourceAssets/RewardModels/family_portrait/extract_family_photo.py
blender -b -P SourceAssets/RewardModels/family_portrait/build_frame.py
```
FBX в `Resources/RewardModels/family_portrait/Model.fbx`, единицы — метры, фронт Unity +Z. Unity импортирует с явным сопоставлением четырёх материалов URP. Штатный визуальный pivot/маркер предмета, иконка и характеристики не меняются.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
