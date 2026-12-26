# Second Voice
Оригинальный вымышленный старый настенный переговорник: зелёно-серый крашеный корпус, металлическая решётка с шестью сквозными прорезями, отдельная изогнутая телефонная трубка со сквозными отверстиями чашечек, кнопка разговора и непрерывный витой провод. Два собственных атласа материалов и надписей, без сторонних моделей.

Повторная сборка (Python 3 с Pillow / Blender 4.3):
```sh
python SourceAssets/RewardModels/second_voice/paint_labels.py
blender -b -P SourceAssets/RewardModels/second_voice/build_intercom.py
```
FBX в `Resources/RewardModels/second_voice/Model.fbx`, игровые единицы — метры, фронт Unity +Z. Unity импортирует с явным сопоставлением шести материалов URP. Штатный pivot, маркер, значок, описание и свойства предмета остаются прежними.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
