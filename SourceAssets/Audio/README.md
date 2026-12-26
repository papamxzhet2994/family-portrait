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

## Кинематографический звуковой монтаж

`render_intro_cinematic_foley.py` (Python, NumPy и SciPy) генерирует только локальные эффекты вступления в `Assets/_Game/Audio/Intro/Cinematic Foley`. Новых скачиваний нет: шорох, воздух, дыхание и мелкие удары синтезируются; керамика, шарнир, тональный призвук стула и дорожка ТВ берутся из оригинального проекта. Четыре варианта пятки используют уже включённые шаги Stage02 (mikeask, Steps in wood floor, CC0); финальный удар защёлки использует также существующий DoorClose (rubberduck, 100 CC0 SFX, CC0). См. DemoThirdPartyNotices. Стереоположение и затухающие отражения записаны в клипах; это не пространственная HRTF-обработка для наушников.

`IntroCinematicSoundPass.Apply` расставляет эти звуки на редактируемых дорожках существующего Timeline, не меняя голос или мелодию. В коридоре контакт пятки рассчитывается по реально проигрываемой кривой перемещения, по правилу `IntroWalk`. Отдельный слой часов позволяет отвести бытовой звук назад при переходе к фотографии; за закрытой дверью фон тише, в паузах и после крика музыка не перекрывает смысл. Радио и гитара проигрываются из исходных файлов, с другим уровнем и точками затухания. Новые дорожки продолжают использовать группы SFX и Ambience микшера Apartment.

## Предметные звуки «Семейного альбома»

17 рабочих звуков в `Assets/_Game/Audio/Intro/Album` синтезированы специально для этой постановки. Скрипт `render_album_foley.py` использует генераторы шума, затухающие колебания и фильтры с фиксированным начальным значением генератора случайных чисел. Сторонних сэмплов в этих WAV нет. Скрипт не меняет музыку и реплики.

Из корня проекта команда `python SourceAssets/Audio/render_album_foley.py` заново запишет эти файлы в моно при 24 кГц. Для неё нужен Python с NumPy. Панораму и громкость при воспроизведении задаёт `AlbumApartmentSound`. Ссылки хранятся в `Resources/FamilyAlbumCut/SetAudio.asset`, их сборка описана в `IntroAlbumCutInstall`.

## Новая озвучка «Семейного альбома»

В текущем вступлении «Отвали!» (98) записано голосом Arcadias в ElevenLabs v4. Маленький Адам говорит отдельным оригинальным голосом ElevenLabs во всех шести репликах (20, 21, 64, 66, 90, 99). Для двух выкриков «Пап!» использованы разные дубли. Эхо ссылается на обновлённую реплику 21. Файлы сохранили имена и GUID.

## Историческая синтетическая версия (не перезаписывать текущую озвучку)

Файлы `threshold.*.mp3` в `Assets/_Game/Resources/FamilyAlbumCut/Voice` используются только во вступлении. Исходные записи остаются в проекте.

- Все шесть реплик маленького Адама синтезированы из текста одним голосом Silero `ru_sibday` из локальной модели `v5_cis_base`. Прежние записи `album.*` при рендере голоса мальчика не используются. Паузы и интонация заданы отдельно для каждой реплики. Тихий вдох в первой просьбе синтезирован из фильтрованного шума.
- Реплики 20 и 21 звучат в первом воспоминании, 64 и 66 — в разговоре с Соней через дверь. В 05:00,49 после снятия наушников возвращается фраза 21 с фильтром, а в 06:06,40 и 06:35,43 звучат два отдельных дубля 90 и 99. Для обновлённых файлов сохранены прежние имена и GUID.
- Реплики 84 и 98 взяты из проектных записей `VoiceRestage/door.i_asked.wav` и `VoiceRestage/door.leave.wav`. Для финала оставлен фрагмент «Оставь меня!». Уровень и ранние отражения подогнаны к комнате.

Для повторного рендера из корня проекта нужны Python, NumPy, PyTorch с поддержкой CPU, локальная модель Silero и FFmpeg с фильтром rubberband. Они не требуются для запуска игры. Команда перезапишет шесть детских дублей. Для повторного рендера в отдельную папку добавь `--out PATH_TO/preview`. Если убрать `--boy-only`, скрипт также подготовит два дубля взрослого Адама.

```powershell
python SourceAssets/Audio/render_threshold_lines.py PATH_TO/v5_cis_base.pt --ffmpeg PATH_TO/ffmpeg.exe --boy-only
```

## Натурные звуки «Семейного альбома»

В актуальном монтаже отключены звуковой отсчёт перед фотографией, периодическое тиканье и декоративный звон. Щелчок затвора совпадает со вспышкой; ключ отдельно садится в замок и поворачивается. Три удара в дверь играют на контактах рук, а разбитое зеркало не дублируется звоном падающего реквизита. У телефона остаются короткие приглушённые касания и вибрация предмета о дерево. Голоса, музыка, анимации и тайминг вступления не заменены.

В `Assets/_Game/Audio/Intro/Recorded Foley` хранятся десять обработанных фрагментов публичных превью CC0. Авторы и исходные страницы:

| Файл в проекте | Источник |
| --- | --- |
| Camera shutter | [Camera Shutter Click — Kodack](https://freesound.org/people/Kodack/sounds/271010/) |
| Phone on wood buzz | [Phone Vibrate — HogantheLogan](https://freesound.org/people/HogantheLogan/sounds/466787/) |
| Chair on floor | [Chair or Wood — Vrymaa](https://freesound.org/people/Vrymaa/sounds/802694/) |
| Phone muted touch | [Item Dropped Onto Wooden Table — DustyWind](https://freesound.org/people/DustyWind/sounds/700987/) |
| Album leaf | [Page turned — Beussa](https://freesound.org/people/Beussa/sounds/749880/) |
| Key seats | [Key insertion — KieranKeegan](https://freesound.org/people/KieranKeegan/sounds/418848/) |
| Key turns in lock | [Key Twist in lock — KieranKeegan](https://freesound.org/people/KieranKeegan/sounds/418846/) |
| Cotton sleeve | [Cotton clothes rustling — khenshom](https://freesound.org/people/khenshom/sounds/481075/) |
| Knock on wood | [knock.wav — UberBosser](https://freesound.org/people/UberBosser/sounds/421585/) |
| Mirror and chips | [Breaking_Mirror.wav — LazyLids](https://freesound.org/people/LazyLids/sounds/369070/) |

`import_album_recorded_foley.py INPUTS OUTPUTS` использует PyAV. Имена входов `*-cc0.mp3` указаны в скрипте вместе с границами нарезки. Короткие записи используются в сцене напрямую, без скачивания при запуске. Ранее созданные синтетические версии оставлены для старых сцен.

## Игровые предметные звуки (Childhood / School)

Общая звуковая система забега использует записанные CC0-эффекты вместо синтетических сигналов: четыре разных шага, открытие и закрытие двери, попадание, урон Адаму, зачистка, подбор, треск мебели и подтверждение в игровом интерфейсе. При зачистке слышен приглушённый щелчок механизма, а не мелодия. Звуки остаются на существующих шинах SFX и UI. Музыка, голоса, атаки и предупреждения противников не менялись.

| Клип | Публичное превью CC0 |
| --- | --- |
| Step1–Step4 | [Кеды по дереву / sturmankin](https://freesound.org/people/sturmankin/sounds/273374/) |
| DoorOpen, DoorClose | [Деревянная дверь / musicandsoundyay](https://freesound.org/people/musicandsoundyay/sounds/452754/) |
| Hit | [Удар по подушке / saturdaysoundguy](https://freesound.org/people/saturdaysoundguy/sounds/388031/) |
| Adam Hurt | [Тяжёлый удар по подушке / saturdaysoundguy](https://freesound.org/people/saturdaysoundguy/sounds/388035/) |
| Room Clear | [Щеколда / kyles](https://freesound.org/people/kyles/sounds/452602/) |
| Pickup | [Мягкий мешочек / tomf_](https://freesound.org/people/tomf_/sounds/121990/) |
| Break | [Треск дерева / CheatinSloth](https://freesound.org/people/CheatinSloth/sounds/738787/) |
| UI Confirm | [Механический щелчок / golakersri23](https://freesound.org/people/golakersri23/sounds/793444/) |

`python SourceAssets/Audio/import_gameplay_foley.py INPUTS STAGING` готовит моно WAV 32 кГц, PCM16. Входы — публичные превью, имена указаны в словаре CUTS. После прослушивания заменяйте только WAV в `Assets/_Game/Audio/Stage02`; не меняйте их GUID и не перезаписывайте готовые записи старым синтетическим генератором Stage02.

## Непрерывный фон «Семейного альбома»

- [Room Tone Small Apartment / artemditkovsky, CC0](https://freesound.org/people/artemditkovsky/sounds/860933/) → `Apartment air.wav`. Стереопетля на 36 секунд со сведённым стыком, из которой убрана низкочастотная гудящая часть.
- [Passing cars on a residential street / fredkk09, CC0](https://freesound.org/people/fredkk09/sounds/880795/) → `Passing car behind glass.wav`. Отдельный приглушённый проезд, не зацикливается.

Обе дорожки идут на **Ambience**. Фон не обрывается при склейках, под репликами чуть уходит назад, а после зеркала на пару секунд остаётся еле слышным вместо цифровой тишины. В финале затихает перед передачей управления. После прослушивания базовый фон и улица опущены на 5 дБ, а шипение приглушено фильтром только на дорожке комнаты. Музыка и эффекты не затронуты. Существующие голоса, музыка, удар зеркала и звуковая дорожка игры не заменены.

`python SourceAssets/Audio/import_album_ambience.py INPUT OUTPUT` готовит WAV из публичных превью, сохранённых как `room-cc0.mp3` и `street-cc0.mp3`.

## Фортепиано под вступлением

Два оригинальных инструментальных фрагмента без сторонних сэмплов: **Light over the table** с мягким мотивом за семейным столом и **After the mirror** с его более редкой репризой в коридоре. Они воспроизводятся по времени фильма через **Music**, слегка приглушаются под репликами и не звучат в сцене с наушниками. Перед ударом зеркала музыки нет; реприза входит только после него и затихает до первого игрового кадра. Саундтрек в наушниках, фоновый амбиент и музыка игры не заменены.

`python SourceAssets/Audio/render_album_underscore.py OUTPUT_DIRECTORY` воспроизводит оба MP3 из нот и синтеза, заданных в скрипте.

## Шаги интро, двери и награды

Интро использует те же три записанных шага по дереву, что и игровой забег. Все контакты обуви идут по одному расписанию и не наслаиваются в момент склейки. Игровая дверь звучит на открытии либо в момент соприкосновения створки с рамой; одновременные створки комнаты не дублируют один и тот же удар.

Монета звучит только при реальном увеличении счётчика; лечение звучит только при восстановлении здоровья. Обычный предмет сохраняет свой прежний звук. Источники CC0: [монета на деревянном столе / Tuerer](https://freesound.org/people/Tuerer/sounds/521954/), [шорох хлопка / khenshom](https://freesound.org/people/khenshom/sounds/481075/). `import_pickup_details.py` режет публичное превью монеты и уже обработанный клип `Cotton sleeve.wav` в короткие WAV для SFX.

[Основной визуальный референс проекта — Little Nightmares](../../Docs/ArtDirection.md).
