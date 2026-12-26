# Исходники оформления альбома

Пять оригинальных PNG для FAMILY PORTRAIT созданы встроенным инструментом OpenAI ImageGen по приведённым ниже запросам. Рабочие файлы хранятся в [Resources/Ink](../../../Assets/_Game/Resources/Ink), ссылки редактируются в [AlbumKit.prefab](../../../Assets/_Game/Resources/Ink/AlbumKit.prefab). Это готовая графика интерфейса. Семейный снимок служит иллюстрацией для меню и не заменяет модели персонажей или материалы сюжетных сцен.

В файлах Marks и Tabs по 16 рисунков, в Fears их шесть. Отсчёт в AlbumKit.Mark идёт слева направо, начиная с верхнего ряда. Заменяя лист, сохраните сетку и прозрачность. У рта и кеда отдельные поправки к границам вырезки. В Spread оставлено место под живой текст справа.

Два оригинальных звука, Graphite.wav и Page.wav, синтезированы без сторонних записей. [paper_sounds.py](paper_sounds.py) создаёт их детерминированно. Формат PCM16, моно, 44,1 кГц. Оба предназначены для использования в игре. Для запуска Unity не требуется генерация исходников.

[Общее художественное направление](../../../Docs/ArtDirection.md). Под каждым заголовком дана установка для повторной генерации. В блоках кода сохранены точные архивные запросы.

## Spread.png

Основной визуальный референс — Little Nightmares. Раздели планы светом, подчеркни рельеф переплёта и оставь правую страницу свободной под текст.

```text
Use case: stylized-concept. A finished widescreen 16:9 illustration as the background for an original psychological horror game. Perfect straight top down view of an open vintage Soviet family photo album, resting on a nearly black scratched dark walnut table. Warm dusty orange lamp light falling on the center. Fill 93 percent of the canvas with the open book, four edges visible. Center seam stitched with worn dark red thread at EXACT horizontal center. LEFT page is charcoal black paper with small old-tape fragments holding one large tilted old monochrome sepia film photograph with worn white border: a haunting family of four posing together for a group portrait, mother father little boy and his sister, 1990s post-Soviet living room, eyes of parents vigorously SCRATCHED OUT in black grease pencil, child in front wearing oversized hand-colored vermilion red headphones, child's crayon hand-drawn red sun overhead, unsettling childish spiky white chalk house and stick figures scrawled in margin underneath photo. Distinctive expressive art direction, nostalgic, sorrowful and sinister, tactile mixed media, high contrast and intricate real paper grain, analog collage. RIGHT PAGE is entirely BLANK old light warm ivory textured paper with very subtle faint pencil horizontal ruling, slightly dirty at the edges, upper corner dog-eared, tiny dark red thread bookmark sticking out at bottom, absolutely nothing else on right page. Leave plenty of room to typeset actions later. No lettering, no typography, no text, no UI. No other objects crossing over paper.
```

## Marks.png

Основной визуальный референс — Little Nightmares. Сохрани сетку 4 × 4 и прозрачность. Выдели каждый предмет узнаваемым силуэтом и следами долгого использования.

```text
Use case: illustration-story. Game art sprite atlas, square canvas transparent background, EXACTLY 4 rows x 4 columns of separate icons on a regular perfectly evenly spaced grid, each icon contained within 78 percent of a square cell centered, no overlaps, no text or labels or grid lines. Vintage naive disturbing children's crayon sticker illustrations; bold black felt-tip shaky thick outlines with rough graphite details and solid hand colored muted fills; fine ivory cut paper outline all around each sticker. Readable iconic silhouettes even at thumbnail. Row 1: a vivid crimson love heart shaded with red scribbles, matching empty dull grey hollow heart with black seam, dull brass coin with star, small wrapped red gift box. Row 2: an open screaming mouth with teeth, a running old red sneaker, a small clock with alarm bells, a long ruler. Row 3: a small red loudspeaker with sound waves, three black arrows radiating out, black pen drawn spiral on cream paper, a lightning bolt. Row 4: face of a brown haired boy with large red headphones white skin and startled wide eyes, same boy joyful closed eyes, same boy horrified mouth open, same boy sad crying. Each face is a tiny child's naive drawing. No existing game character, entirely original. Transparent.
```

## Leaf.png

Основной визуальный референс — Little Nightmares. Передай толщину листа через тень на загнутой кромке и шероховатость волокон. Оставь место для записей.

```text
Asset: isolated vintage notebook page, a single large horizontal landscape 3:2 worn warm bone-white writing paper, top-down perfectly straight almost fills frame; transparent background around the irregular edges. A blank torn-out sheet, from a 1980s Soviet school notebook, fibers, hole punches and ragged edge along extreme left, very subtle faint squared grid, one thin faded red ruled vertical margin line at extreme left 4%, very light stains, realistic graphite fingerprints only at edges, a single small diagonal piece of translucent old yellowed tape at top right corner, another at bottom left, frayed corners. Isolated game layer for a horror game. Keep 94% of the sheet evenly lit light cream, bright, clear, clean blank space for text. No writing or illustrations or letters. No background, no drop shadow. Frame the paper very tightly, edges visible.
```

## Fears.png

Основной визуальный референс — Little Nightmares. Свяжи страхи Адама с предметами семейного быта. Каждый из шести рисунков должен читаться по контуру.

```text
Game sticker sheet, horizontal landscape canvas 3:2, TRANSPARENT background. Exactly SIX SEPARATE small creepy hand-drawn illustrations as a perfectly regular grid THREE columns by TWO rows, evenly spaced. Very generous transparent gutters around every sticker, no overlaps, keep each sticker inside middle 75% of each square cell. Messy black wax crayon with black charcoal hatching, black outlines, muted red colored pencil and ivory paper cutout edge. As if a frightened 7 year old has drawn the six monsters in their house with fierce lines. Iconic bold silhouettes, dark expressive scrawls. Row one left: an enormous gaping crimson mouth with uneven yellow teeth and no face. Row one middle: a battered creepy teddy bear with one button eye and one red X eye. Row one right: an old CRT television with rabbit ear antenna and creepy eyes in the static. Row two left: one ominous wooden marionette dangling from a wooden cross on strings. Row two middle: cracked red framed oval mirror with just a black shadow child silhouette in it. Row two right: dark ajar door with a leaning long shadowy man in the light and a large red X scrawled over it. No words, no labels. Original psychological horror art, no existing characters.
```

## Tabs.png

Основной визуальный референс — Little Nightmares. Сохрани сетку 4 × 4 и читаемость значков в маленьком размере. Используй характерные силуэты вещей из квартиры Адама.

```text
Asset type: final in-game art atlas. ONE transparent square sheet made of a precise 4 × 4 grid of 16 small, discrete, centered iconic illustrations. No actual grid lines. Leave obvious wide transparent gaps between icons, no overlap. All in same specific style: vintage naive pencil scrawls drawn by one child with distressed graphite and red colored pencil on torn warm ivory paper cutouts. Dark brown charcoal, faded blue-grey, muted crimson spot color. Psychological horror set in an old apartment; quirky handmade, bold nostalgic memorable expressive silhouettes readable when small, avoid slick modern styles. Icons in exact order. Row 1: a half-open old school backpack, a small spooky one eyed many legged creature, a worn brass key, a stack of polaroids. Row 2: a crooked gold paper star medal on red ribbon, a small cluster of tally marks scratched into a paper scrap, an old school desk calendar with big red cross, a dart stuck through a hand drawn red target. Row 3: old tape audio cassette, two snapped halves of a wired silver and black microphone, crossed out mouth with a plaster tape X, a pair of worn red wired headphones. Row 4: a black pencil scribble like a tangled ball, an aged torn family photograph in a frame showing four stick figures, an uncapped red fountain pen angled diagonally, a little birthday cake with a single candle. No type or letters or numbers anywhere, no text, no labels. Transparent background. All 16 equally spaced.
```
