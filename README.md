<p align="center">
  <img src="Fb2MergerPro/Assets/app-icon.png" width="128" alt="Fb2MergerPro">
</p>

# Fb2MergerPro

A Windows desktop app (WinForms, .NET 10) that merges a whole FB2 book series into a
single volume (omnibus): books keep their order, footnotes and images are preserved,
authors and genres are deduplicated, and the volume title is derived automatically
(e.g. “Chaos Chronicles - complete”). The combined book starts right with the first
book — no contents preamble. The interface is available in 6 languages and can be
switched instantly.

<!-- TODO: add a screenshot of the main window -->

## Features

- Add books by file/folder picker or drag-and-drop; natural (numeric-aware) sorting
- Footnotes and images are kept; internal `id`s and links get per-book prefixes
  (`b1_`, `b2_`, …) so nothing collides when volumes are merged
- Input encodings: UTF-8, UTF-16 LE/BE, Windows-1251, KOI8-R, KOI8-U; output is UTF-8
- Automatic omnibus title (“Series name - complete”, localized) instead of a generic name
- The first book’s own annotation is preserved as-is — no “contents of this volume” text
- Authors are deduplicated by person name, genres are merged; new document id is generated
- Atomic save via a temporary file: an interrupted merge cannot corrupt the result
- Broken images (references without data) are removed and reported
- UI languages: Українська, English, Русский, Deutsch, Français, Español —
  switched instantly from the dropdown at the bottom of the window and remembered
  between runs

## Download

Grab the ready-to-use, self-contained `Fb2MergerPro.exe` from the
[Releases](https://github.com/Spoknik/Fb2MergerPro/releases) page — no .NET runtime
needs to be installed. Note: Windows SmartScreen may warn about an unsigned executable
downloaded from the internet; choose “More info → Run anyway” if you trust the source.

## Build from source

Requirements: Windows, .NET SDK 10 (with Windows Forms desktop workload).

```powershell
dotnet publish Fb2MergerPro\Fb2MergerPro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
```

This produces `publish\Fb2MergerPro.exe` (≈49.5 MB; the compression keeps startup
practically unchanged). Removing `-p:EnableCompressionInSingleFile=true` gives an
uncompressed single-file executable of ≈111 MB.

## Tests

```powershell
dotnet test Fb2MergerPro.sln
```

23 xUnit tests cover title derivation, merging of the sample books in `test_data`
(UTF-8 and genuine Windows-1251), duplicate-`id` fail-fast behavior, broken-image
reporting, safe file naming, settings round-trip, and localization completeness
(every UI string in all 6 languages). One integration test merges a real local book
cycle and self-skips unless `FB2_CHAOS_TEST=1` is set.

See `ІНСТРУКЦІЯ_Компіляція_у_Visual_Studio.md` (in Ukrainian) for the full build
instruction with Visual Studio steps.

## License

[MIT](LICENSE) — official English text. An unofficial Ukrainian translation
is available in [MIT-UK.md](MIT-UK.md).

---

## Українська версія

# Fb2MergerPro

Настільна програма для Windows (WinForms, .NET 10), що об'єднує цілий цикл книг FB2
в один том: книги зберігають порядок, виноски та зображення не губляться, автори
й жанри дедуплікуються, а назва тому підставляється автоматично (наприклад,
«Проводник Хаоса - повний»). Об'єднана книга починається одразу з першої книги —
жодного тексту про зміст тому. Інтерфейс доступний шістьма мовами та перемикається
миттєво.

## Можливості

- Додавання книг вибором файлів/папок або перетягуванням; природне (з урахуванням
  чисел) сортування
- Виноски та зображення зберігаються; внутрішні `id` і посилання отримують префікси
  за номером книги (`b1_`, `b2_`, …), тож під час злиття нічого не конфліктує
- Кодування на вході: UTF-8, UTF-16 LE/BE, Windows-1251, KOI8-R, KOI8-U; результат — UTF-8
- Автоматична назва тому («Назва циклу - повний», локалізовано) замість загальної назви
- Власна анотація першої книги зберігається як є — без тексту «про зміст об'єднаного тому»
- Автори дедуплікуються за ім'ям особи, жанри об'єднуються; генерується новий ідентифікатор документа
- Атомарне збереження через тимчасовий файл: перерване злиття не зіпсує результат
- Биті зображення (посилання без даних) видаляються і про це повідомляється
- Мови інтерфейсу: українська, English, русский, Deutsch, Français, Español —
  перемикаються миттєво зі списку внизу вікна і запам'ятовуються між запусками

## Завантаження

Готовий автономний `Fb2MergerPro.exe` лежить на сторінці
[Releases](https://github.com/Spoknik/Fb2MergerPro/releases) — встановлювати .NET
не потрібно. Зверніть увагу: Windows SmartScreen може попередити про непідписаний
exe, завантажений з інтернету; якщо джерелу довіряєте — «More info → Run anyway».

## Збірка з коду

Вимоги: Windows, .NET SDK 10 (з робочим навантаженням настільних програм Windows Forms).

```powershell
dotnet publish Fb2MergerPro\Fb2MergerPro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
```

Результат: `publish\Fb2MergerPro.exe` (≈49,5 МБ; стиснення практично не впливає
на швидкість запуску). Без `-p:EnableCompressionInSingleFile=true` вийде
нестиснутий single-file exe на ≈111 МБ.

## Тести

```powershell
dotnet test Fb2MergerPro.sln
```

23 тести xUnit покривають виведення назви тому, злиття зразкових книг із `test_data`
(UTF-8 і справжнє Windows-1251), fail-fast при дублях `id`, звіт про биті зображення,
безпечні імена файлів, збереження налаштувань і повноту локалізації (кожен рядок
інтерфейсу всіма шістьма мовами). Один інтеграційний тест зливає реальний локальний
цикл книг і самоскипається без `FB2_CHAOS_TEST=1`.

Повна інструкція зі збірки кроками Visual Studio — у файлі
`ІНСТРУКЦІЯ_Компіляція_у_Visual_Studio.md`.

## Ліцензія

[MIT](LICENSE) — офіційний англійський текст. Неофіційний український
переклад — у файлі [MIT-UK.md](MIT-UK.md).
