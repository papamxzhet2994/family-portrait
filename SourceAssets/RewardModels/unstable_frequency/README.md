# Unstable Frequency
Оригинальный вымышленный старый настольный калибратор: тяжёлый крашеный корпус, потёртая шкала со стрелкой, небольшой сигнальный огонёк и латунный шток с цельным стальным камертоном. Один зубец остался прямым, второй выгнут и надломлен на конце. Сколотая изолирующая прокладка лежит у края площадки. Это художественная модель, не функциональная схема реального измерительного прибора.

Повторная сборка (Python 3 с Pillow / Blender 4.3):
```sh
python SourceAssets/RewardModels/unstable_frequency/paint_scale.py
blender -b -P SourceAssets/RewardModels/unstable_frequency/build_calibrator.py
```
FBX в `Resources/RewardModels/unstable_frequency/Model.fbx`, игровые единицы — метры, фронт Unity +Z. Unity импортирует с явным сопоставлением материалов URP. Штатный pivot, маркер, значок, описание и свойства предмета остаются прежними.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
