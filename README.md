# Star Conflict: Mod Manager

One small window for client-side Star Conflict mods: turn each mod on or off, pick colours, put everything back to stock.
Made for the **Star Conflict Europe (Unofficial Server)** community.

![SC Mod Manager window](window-en.png)

- Website: https://star-conflict-eu-server.mak17.workers.dev
- Discord: https://discord.gg/83YkbJbwxx
- Telegram: https://t.me/star_conflict_europe
- Contact: scservereurope@gmail.com

[Русский ниже](#русский)

## Mods

### Space scanner ring colours

The space scanner (key **X**) draws a ring around your ship with a mark for each object nearby.
Stock colours: asteroids violet, enemies red, crates and loot green, the nearest rare cache blue.
Violet asteroids are easy to mistake for caches.

![Space scanner ring with custom colours](preview-scanner.png)

- Pick a colour for each of the four groups: asteroids, enemies, crates and loot, rare caches.
- Mod default: **asteroids green**, the rest as in stock.
- 27 colours (each channel 0, 0.5 or 1). The ring glows on top of the picture, so black is not possible:
  "none" hides that group from the ring.
- Changes only `win64\game.exe` (12 bytes in the ring update function).

### Heal numbers

Green floating `+N` over allies when **you** heal them, like the damage numbers over enemies
(ticks within 0.5 s are summed). Heals you receive still show in the incoming states panel.
![Green heal numbers over an ally](preview-heal.png)

Same mod as [sc-heal-numbers](https://github.com/TheMakaf/sc-heal-numbers): installs made with its script are recognised.

- Changes 3 places in `win64\game.exe` and adds a marked block to 3 UI Lua files:
  `data\ui\scripts\public\uipublic.lua`, `data\ui\scripts\windows\hudwnd.lua`, `data\ui\scripts\windows\hudobjectsmarkswnd.lua`.

All mods are client only: nothing changes on the server, other players see no difference.

## Compatibility

- Client: the final Steam build **1.99.0.167303** (64-bit `win64\game.exe`, stock SHA-256 `3B017338E334EC1F3F4C21F53BA7E34A444D8B5B528299781650BAB54B3FD938`).
- The manager puts every place it knows back to stock **in memory** and compares that with the stock hash.
  So any mix of its mods is recognised, and any other `game.exe` is left untouched ("unknown game.exe version").
- Server: any. Works with the plain Steam start and with the community launcher (the launcher does not touch these files).

## Use

1. Close the game.
2. Download this repository (**Code → Download ZIP**) and unpack it anywhere.
3. Run `SC-Mod-Manager.exe`. It finds the game in your Steam libraries; if not, press **Browse** and choose the game folder.
   The language (Русский / English) is chosen in the top right corner and remembered.
4. Tick the mods you want, pick the colours, press **Apply**. Start the game as usual.

- **All stock** removes every mod. Steam **Verify integrity of game files** also restores everything.
- Before its first change the manager keeps a copy of the current file as `win64\game.exe.scmm-backup`.
- After a Steam file check the original game.exe comes back: open the manager and press **Apply** again.

The patched `game.exe` is no longer signed by Gaijin (any change to a signed file breaks the signature).
Some antivirus programs may ask about it on the first start.

## Build it yourself

`Program.cs` is the whole source, `icon.ico` the icon. `build.bat` compiles it with the C# compiler that ships with Windows
(.NET Framework 4, `csc.exe`), no other tools needed.

## Terms

Free and non-commercial. Gaijin allows running the server files, modifying the game and playing on unofficial servers,
on the condition that there is no monetization and the server is labelled "Unofficial Server".
Not affiliated with Gaijin Entertainment or Targem Games. Use at your own risk. MIT licence.

---

## Русский

Одно небольшое окно для клиентских модов Star Conflict: включайте и выключайте моды, выбирайте цвета, возвращайте всё в сток.
Сделано для сообщества **Star Conflict Europe (Unofficial Server)**.

![Окно SC Mod Manager](window-ru.png)

- Сайт: https://star-conflict-eu-server.mak17.workers.dev
- Discord: https://discord.gg/83YkbJbwxx
- Telegram: https://t.me/star_conflict_europe
- Почта: scservereurope@gmail.com

### Моды

#### Цвета кольца пространственного сканера

Пространственный сканер (клавиша **X**) рисует вокруг корабля кольцо с отметками ближних объектов.
Стоковые цвета: астероиды фиолетовые, враги красные, ящики и лут зелёные, ближайший редкий тайник синий.
Фиолетовые астероиды легко принять за тайник.

![Кольцо сканера со своими цветами](preview-scanner.png)

- Свой цвет для каждой из четырёх групп: астероиды, враги, ящики и лут, редкие тайники.
- По умолчанию в моде **астероиды зелёные**, остальное как в стоке.
- 27 цветов (каждый канал 0, 0.5 или 1). Кольцо светится поверх картинки, поэтому чёрный невозможен:
  «нет» убирает группу с кольца.
- Меняется только `win64\game.exe` (12 байт в функции обновления кольца).

#### Цифры отхила

Зелёные всплывающие `+N` над союзниками, когда **вы** их лечите, как цифры урона над врагами
(тики за 0,5 с складываются). Полученный вами хил, как и раньше, показывается во входящих эффектах.
![Зелёные цифры отхила над союзником](preview-heal.png)

Тот же мод, что [sc-heal-numbers](https://github.com/TheMakaf/sc-heal-numbers): установка его скриптом распознаётся.

- Меняет 3 места в `win64\game.exe` и добавляет помеченный блок в 3 Lua-файла интерфейса:
  `data\ui\scripts\public\uipublic.lua`, `data\ui\scripts\windows\hudwnd.lua`, `data\ui\scripts\windows\hudobjectsmarkswnd.lua`.

Все моды только клиентские: на сервере ничего не меняется, другие игроки разницы не видят.

### Совместимость

- Клиент: финальная сборка Steam **1.99.0.167303** (64-битный `win64\game.exe`, стоковый SHA-256 `3B017338E334EC1F3F4C21F53BA7E34A444D8B5B528299781650BAB54B3FD938`).
- Менеджер возвращает все известные ему места к стоку **в памяти** и сверяет со стоковым хешем.
  Поэтому любое сочетание его модов распознаётся, а любой другой `game.exe` он не трогает («неизвестная версия game.exe»).
- Сервер: любой. Работает и при запуске через Steam, и через лаунчер сообщества (лаунчер эти файлы не трогает).

### Как пользоваться

1. Закройте игру.
2. Скачайте репозиторий (**Code → Download ZIP**) и распакуйте куда угодно.
3. Запустите `SC-Mod-Manager.exe`. Он сам найдёт игру в библиотеках Steam; если нет, нажмите **Обзор** и выберите папку игры.
   Язык (Русский / English) выбирается в правом верхнем углу и запоминается.
4. Отметьте нужные моды, выберите цвета, нажмите **Применить**. Запускайте игру как обычно.

- **Всё в сток** снимает все моды. **Проверка целостности файлов** в Steam тоже всё вернёт.
- Перед первым изменением менеджер сохраняет копию файла как `win64\game.exe.scmm-backup`.
- После проверки файлов в Steam вернётся оригинальный game.exe: откройте менеджер и снова нажмите **Применить**.

Изменённый `game.exe` больше не подписан Gaijin (любое изменение подписанного файла снимает подпись).
Некоторые антивирусы могут спросить о нём при первом запуске.

### Собрать самому

`Program.cs` — весь исходный код, `icon.ico` — иконка. `build.bat` собирает его компилятором C#, который есть в Windows
(.NET Framework 4, `csc.exe`), других инструментов не нужно.

### Условия

Бесплатно и некоммерчески. Gaijin разрешает запускать серверные файлы, модифицировать игру и играть на неофициальных серверах
при условии: никакой монетизации и пометка «Unofficial Server».
Не связан с Gaijin Entertainment и Targem Games. Используйте на свой риск. Лицензия MIT.
