# Unsent Message
Оригинальный вымышленный кнопочный телефон начала 2000-х: плавный профиль корпуса, отдельная крышка батареи, выпуклые клавиши и монохромный ЖК-дисплей с пиктограммой ожидающего отправки конверта. Волосовидная трещина на экране, реальные прорези повреждённой решётки, отдельная линза и объёмная петля ремешка. Текст сообщения не добавляется, фирменные знаки отсутствуют.

Повторная сборка (Python 3 с Pillow / Blender 4.3):
```sh
python SourceAssets/RewardModels/unsent_message/paint_lcd.py
blender -b -P SourceAssets/RewardModels/unsent_message/build_phone.py
```
FBX в `Resources/RewardModels/unsent_message/Model.fbx`, игровые единицы — метры, фронт Unity +Z. Unity импортирует с явным сопоставлением материалов URP. Штатный pivot, маркер, значок, описание и свойства предмета остаются прежними.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
