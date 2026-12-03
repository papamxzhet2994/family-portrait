# Звук вступления

Готовые дорожки лежат в `Assets/_Game/Audio/Intro`. В Timeline под группой «Звук квартиры» можно перемещать клипы и менять громкость. Дорожки проходят через существующий микшер Apartment. Комнатный фон, голоса, музыка и предметные звуки разнесены по группам Ambience, Voice, Music и SFX.

- `render_intro_sound.py` воспроизводит оригинальные дорожки музыки, атмосферы и бытовых звуков. Нужен Python с NumPy, подходит Python из Blender 5.2. Всё начинается с пустой дорожки. Гитарный мотив синтезируется моделью щипка струны с двумя независимыми партиями, перегрузом и постепенной нестабильностью высоты.
- `intro_scratch_voices.json` содержит идентификаторы, распределение временных голосов и текст с ручными ударениями для синтеза. Эти данные относятся к исходникам звука. Текст готовой сцены редактируется в клипах дорожки диалогов в Timeline. При первоначальной сборке он берётся из `Assets/_Game/Cinematics/Intro/Dialogue.ru-RU.json`.
- `intro_scratch_voices_v4.json` содержит исходник прежней синтетической озвучки V4. Игровая папка `Assets/_Game/Audio/Intro/VoiceV4` использует WAV из предоставленного архива `FAMILY_PORTRAIT_Intro_V4_Unity_WAV.zip`. Эхо «Не начинай» повторно использует запись Виктора `photo.stop` с фильтром и отдельной громкостью.
- `render_intro_v4_foley.py` воспроизводит вибрацию телефона, стук в дверь и совмещённый звук треска зеркала и удара двери.
- `render_intro_voices.py` собирает временные русские чтения из весов [Silero v5_cis_base](https://models.silero.ai/models/tts/ru/v5_cis_base.pt) в отдельном окружении Python с PyTorch CPU и NumPy. Веса распространяются по [лицензии MIT для этой модели](https://github.com/snakers4/silero-models/blob/master/LICENSE_CIS). Модель и её инструменты не входят в Unity-проект и сборку.

Чтобы перерендерить клипы, выполните команды из корня проекта в соответствующих окружениях Python.

```text
python SourceAssets/Audio/render_intro_sound.py
python SourceAssets/Audio/render_intro_voices.py /path/to/v5_cis_base.pt
python SourceAssets/Audio/render_intro_v4_foley.py
python SourceAssets/Audio/render_intro_voices.py /path/to/v5_cis_base.pt --takes SourceAssets/Audio/intro_scratch_voices_v4.json --output /path/to/v4-scratch-voices
```

Для новой актёрской записи замените аудиоссылку в соответствующем клипе диалога и подгоните его длительность в Timeline. Громкость и фильтр эха задаются параметрами клипа. При замене файла с тем же именем можно сохранить `.meta` и ссылки из Timeline.
