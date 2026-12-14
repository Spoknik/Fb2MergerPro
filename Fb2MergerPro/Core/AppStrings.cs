using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Fb2MergerPro
{
    /// <summary>
    /// Локалізовані рядки інтерфейсу та повідомлень Core.
    /// Поточна мова визначається культурою поточного потоку (CultureInfo.CurrentCulture);
    /// підтримувані культури: uk, en, ru, de, fr, es. Відсутній ключ або культура — fallback на uk.
    /// </summary>
    internal static class AppStrings
    {
        public static readonly string[] SupportedLanguages = { "uk", "en", "ru", "de", "fr", "es" };

        public static string CurrentLanguage
        {
            get
            {
                string code = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
                return SupportedLanguages.Contains(code) ? code : "uk";
            }
        }

        public static IEnumerable<string> AllKeys => Strings.Keys;

        /// <summary>Повертає локалізований рядок (з форматуванням, якщо передано аргументи).</summary>
        public static string Get(string key, params object[] args)
        {
            string template = GetForCulture(CurrentLanguage, key);
            if (args.Length == 0)
                return template;
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }

        /// <summary>Повертає рядок для явно вказаної культури (для тестів); fallback — uk, далі сам ключ.</summary>
        public static string GetForCulture(string culture, string key)
        {
            if (Strings.TryGetValue(key, out var byCulture))
            {
                if (byCulture.TryGetValue(culture, out string? value))
                    return value;
                if (byCulture.TryGetValue("uk", out string? ukValue))
                    return ukValue;
            }
            return key;
        }

        private static Dictionary<string, string> Row(string uk, string en, string ru, string de, string fr, string es) =>
            new Dictionary<string, string>
            {
                ["uk"] = uk,
                ["en"] = en,
                ["ru"] = ru,
                ["de"] = de,
                ["fr"] = fr,
                ["es"] = es
            };

        private static readonly Dictionary<string, Dictionary<string, string>> Strings = new Dictionary<string, Dictionary<string, string>>
        {
            // --- Головна форма та контролі ---
            ["FormTitle"] = Row(
                "FB2 Склеювач циклів (Pro)",
                "FB2 Series Merger (Pro)",
                "FB2 Склейщик циклов (Pro)",
                "FB2-Reihen zusammenfügen (Pro)",
                "Fusion de séries FB2 (Pro)",
                "Fusionador de series FB2 (Pro)"),
            ["LblTitle"] = Row(
                "1. Назва об'єднаного тому (відображатиметься у FBReader та в назві файлу):",
                "1. Combined volume title (shown in FBReader and in the file name):",
                "1. Название объединённого тома (отображается в FBReader и в имени файла):",
                "1. Titel des Sammelbandes (wird in FBReader und im Dateinamen angezeigt):",
                "1. Titre du volume combiné (affiché dans FBReader et dans le nom de fichier) :",
                "1. Título del volumen combinado (se muestra en FBReader y en el nombre del archivo):"),
            ["DefaultTitleText"] = Row(
                "Повне зібрання циклу",
                "Complete series collection",
                "Полное собрание цикла",
                "Komplette Reihe",
                "Collection complète de la série",
                "Colección completa de la serie"),
            ["LblList"] = Row(
                "2. Книги по порядку (перетягніть файли сюди або змінюйте порядок мишкою):",
                "2. Books in order (drag files here or reorder with the mouse):",
                "2. Книги по порядку (перетащите файлы сюда или меняйте порядок мышью):",
                "2. Bücher in Reihenfolge (hierher ziehen oder Reihenfolge ändern):",
                "2. Livres dans l'ordre (glissez-déposez ici ou réorganisez) :",
                "2. Libros en orden (arrastre archivos aquí o reordene con el mouse):"),
            ["BtnAddFiles"] = Row(
                "➕ Додати файли",
                "➕ Add files",
                "➕ Добавить",
                "➕ Hinzufügen",
                "➕ Ajouter",
                "➕ Añadir"),
            ["BtnSortNatural"] = Row(
                "🔢 Сортувати (1..12)",
                "🔢 Sort (1..12)",
                "🔢 Сортировать (1..12)",
                "🔢 Sortieren (1..12)",
                "🔢 Trier (1..12)",
                "🔢 Ordenar (1..12)"),
            ["BtnMoveUp"] = Row(
                "▲ Підняти вище",
                "▲ Move up",
                "▲ Вверх",
                "▲ Nach oben",
                "▲ Monter",
                "▲ Subir"),
            ["BtnMoveDown"] = Row(
                "▼ Опустити нижче",
                "▼ Move down",
                "▼ Вниз",
                "▼ Nach unten",
                "▼ Descendre",
                "▼ Bajar"),
            ["BtnRemove"] = Row(
                "❌ Видалити книгу",
                "❌ Remove book",
                "❌ Удалить книгу",
                "❌ Entfernen",
                "❌ Retirer",
                "❌ Eliminar"),
            ["BtnClear"] = Row(
                "🗑 Очистити все",
                "🗑 Clear all",
                "🗑 Очистить всё",
                "🗑 Alle löschen",
                "🗑 Tout effacer",
                "🗑 Borrar todo"),
            ["LblFolder"] = Row(
                "3. Папка, куди збережеться готова склеєна книга:",
                "3. Folder where the finished merged book will be saved:",
                "3. Папка, куда сохранится готовая склеенная книга:",
                "3. Ordner für das fertige zusammengeführte Buch:",
                "3. Dossier de destination du livre fusionné :",
                "3. Carpeta donde se guardará el libro unido:"),
            ["BtnBrowseFolder"] = Row(
                "📁 Вибрати папку...",
                "📁 Browse...",
                "📁 Выбрать папку...",
                "📁 Ordner...",
                "📁 Dossier...",
                "📁 Carpeta..."),
            ["BtnOpenFolder"] = Row(
                "Відкрити",
                "Open",
                "Открыть",
                "Öffnen",
                "Ouvrir",
                "Abrir"),
            ["BtnMerge"] = Row(
                "📚 СКЛЕЇТИ КНИГИ В ОДИН ТОМ FB2",
                "📚 MERGE BOOKS INTO ONE FB2 VOLUME",
                "📚 СКЛЕИТЬ КНИГИ В ОДИН ТОМ FB2",
                "📚 BÜCHER ZU EINEM FB2-BAND VERBINDEN",
                "📚 FUSIONNER LES LIVRES EN UN VOLUME FB2",
                "📚 UNIR LIBROS EN UN VOLUMEN FB2"),
            ["StatusInitial"] = Row(
                "Перетягніть файли .fb2 або цілу папку з книгами у вікно програми.",
                "Drag .fb2 files or a whole folder of books into the program window.",
                "Перетащите файлы .fb2 или целую папку с книгами в окно программы.",
                "FB2-Dateien oder einen ganzen Bücherordner in das Programmfenster ziehen.",
                "Glissez des fichiers .fb2 ou un dossier entier de livres dans la fenêtre du programme.",
                "Arrastre archivos .fb2 o una carpeta completa de libros a la ventana del programa."),
            ["LanguageLabel"] = Row(
                "Мова:",
                "Language:",
                "Язык:",
                "Sprache:",
                "Langue :",
                "Idioma:"),

            // --- Додавання файлів, діалоги, статуси ---
            ["AccessDeniedSuffix"] = Row(
                "(Немає прав доступу: {0})",
                "(No access rights: {0})",
                "(Нет прав доступа: {0})",
                "(Kein Zugriffsrecht: {0})",
                "(Aucun droit d'accès : {0})",
                "(Sin permisos de acceso: {0})"),
            ["AccessIoSuffix"] = Row(
                "(Помилка читання диска: {0})",
                "(Disk read error: {0})",
                "(Ошибка чтения диска: {0})",
                "(Lesefehler der Festplatte: {0})",
                "(Erreur de lecture du disque : {0})",
                "(Error de lectura del disco: {0})"),
            ["AccessSecuritySuffix"] = Row(
                "(Обмеження безпеки: {0})",
                "(Security restriction: {0})",
                "(Ограничение безопасности: {0})",
                "(Sicherheitseinschränkung: {0})",
                "(Restriction de sécurité : {0})",
                "(Restricción de seguridad: {0})"),
            ["SkippedFilesBody"] = Row(
                "Деякі папки або файли пропущено:\n\n{0}",
                "Some folders or files were skipped:\n\n{0}",
                "Некоторые папки или файлы пропущены:\n\n{0}",
                "Einige Ordner oder Dateien wurden übersprungen:\n\n{0}",
                "Certains dossiers ou fichiers ont été ignorés :\n\n{0}",
                "Se omitieron algunas carpetas o archivos:\n\n{0}"),
            ["SkippedFilesTitle"] = Row(
                "Попередження файлової системи",
                "File system warning",
                "Предупреждение файловой системы",
                "Warnung zum Dateisystem",
                "Avertissement du système de fichiers",
                "Advertencia del sistema de archivos"),
            ["OfdFilter"] = Row(
                "Книги FB2 (*.fb2)|*.fb2|Усі файли (*.*)|*.*",
                "FB2 books (*.fb2)|*.fb2|All files (*.*)|*.*",
                "Книги FB2 (*.fb2)|*.fb2|Все файлы (*.*)|*.*",
                "FB2-Bücher (*.fb2)|*.fb2|Alle Dateien (*.*)|*.*",
                "Livres FB2 (*.fb2)|*.fb2|Tous les fichiers (*.*)|*.*",
                "Libros FB2 (*.fb2)|*.fb2|Todos los archivos (*.*)|*.*"),
            ["OfdTitle"] = Row(
                "Виберіть книги циклу",
                "Select series books",
                "Выберите книги цикла",
                "Bücher der Reihe auswählen",
                "Sélectionnez les livres de la série",
                "Seleccione los libros de la serie"),
            ["SortedStatus"] = Row(
                "Список відсортовано за номерами книг (1 -> 2 -> ... -> 12).",
                "The list is sorted by book numbers (1 -> 2 -> ... -> 12).",
                "Список отсортирован по номерам книг (1 -> 2 -> ... -> 12).",
                "Die Liste wurde nach Buchnummern sortiert (1 -> 2 -> ... -> 12).",
                "La liste est triée par numéros de livres (1 -> 2 -> ... -> 12).",
                "La lista se ordenó por números de libro (1 -> 2 -> ... -> 12)."),
            ["FolderBrowserDescription"] = Row(
                "Виберіть папку, куди буде збережено склеєну книгу",
                "Choose the folder where the merged book will be saved",
                "Выберите папку, куда сохранится склеенная книга",
                "Ordner wählen, in dem das zusammengeführte Buch gespeichert wird",
                "Choisissez le dossier où le livre fusionné sera enregistré",
                "Elija la carpeta donde se guardará el libro unido"),
            ["StatusBookCount"] = Row(
                "У списку книг: {0} шт. Перевірте їхню послідовність перед склеюванням.",
                "Books in the list: {0}. Check their order before merging.",
                "В списке книг: {0} шт. Проверьте их последовательность перед склеиванием.",
                "Bücher in der Liste: {0}. Reihenfolge vor dem Verbinden prüfen.",
                "Livres dans la liste : {0}. Vérifiez leur ordre avant la fusion.",
                "Libros en la lista: {0}. Compruebe su orden antes de unir."),

            // --- Злиття: валідація та шлях ---
            ["NeedAtLeast2Books"] = Row(
                "Додайте щонайменше 2 книги у список!",
                "Add at least 2 books to the list!",
                "Добавьте не менее 2 книг в список!",
                "Mindestens 2 Bücher zur Liste hinzufügen!",
                "Ajoutez au moins 2 livres à la liste !",
                "¡Añada al menos 2 libros a la lista!"),
            ["AttentionTitle"] = Row(
                "Увага",
                "Attention",
                "Внимание",
                "Achtung",
                "Attention",
                "Atención"),
            ["OutputFolderMissing"] = Row(
                "Вказана папка для збереження не існує. Виберіть коректну папку.",
                "The selected output folder does not exist. Choose a valid folder.",
                "Указанная папка для сохранения не существует. Выберите корректную папку.",
                "Der gewählte Zielordner existiert nicht. Bitte einen gültigen Ordner wählen.",
                "Le dossier de destination indiqué n'existe pas. Choisissez un dossier valide.",
                "La carpeta de destino indicada no existe. Elija una carpeta válida."),
            ["ErrorTitle"] = Row(
                "Помилка",
                "Error",
                "Ошибка",
                "Fehler",
                "Erreur",
                "Error"),
            ["FallbackTitle"] = Row(
                "Об'єднаний_цикл",
                "Combined_series",
                "Объединённый_цикл",
                "Verbundene_Reihe",
                "Série_combinée",
                "Serie_combinada"),
            ["PathTooLongTitle"] = Row(
                "Занадто довгий шлях",
                "Path too long",
                "Слишком длинный путь",
                "Pfad zu lang",
                "Chemin trop long",
                "Ruta demasiado larga"),
            ["FileNameErrorBody"] = Row(
                "Неможливо сформувати ім'я файлу:\n{0}",
                "Cannot build the file name:\n{0}",
                "Невозможно сформировать имя файла:\n{0}",
                "Dateiname kann nicht erstellt werden:\n{0}",
                "Impossible de créer le nom de fichier :\n{0}",
                "No se puede crear el nombre de archivo:\n{0}"),
            ["FileNameErrorTitle"] = Row(
                "Помилка імені",
                "File name error",
                "Ошибка имени",
                "Dateiname-Fehler",
                "Erreur de nom de fichier",
                "Error de nombre de archivo"),
            ["OverwriteQuestion"] = Row(
                "Файл «{0}» вже існує в обраній папці.\nПерезаписати його?",
                "The file \"{0}\" already exists in the selected folder.\nOverwrite it?",
                "Файл «{0}» уже существует в выбранной папке.\nПерезаписать его?",
                "Die Datei „{0}“ existiert bereits im gewählten Ordner.\nÜberschreiben?",
                "Le fichier « {0} » existe déjà dans le dossier sélectionné.\nL'écraser ?",
                "El archivo «{0}» ya existe en la carpeta elegida.\n¿Sobrescribirlo?"),
            ["OverwriteTitle"] = Row(
                "Підтвердження перезапису",
                "Confirm overwrite",
                "Подтверждение перезаписи",
                "Überschreiben bestätigen",
                "Confirmer l'écrasement",
                "Confirmar sobrescritura"),

            // --- Злиття: прогрес і успіх ---
            ["StatusMerging"] = Row(
                "Виконується перевірка структури, склеювання книг та валідація... Зачекайте.",
                "Checking structure, merging books and validating... Please wait.",
                "Выполняется проверка структуры, склеивание книг и валидация... Подождите.",
                "Struktur wird geprüft, Bücher werden verbunden und validiert... Bitte warten.",
                "Vérification de la structure, fusion des livres et validation... Veuillez patienter.",
                "Comprobando la estructura, uniendo libros y validando... Espere."),
            ["StatusDone"] = Row(
                "Готово! Файл успішно збережено: {0}",
                "Done! File saved successfully: {0}",
                "Готово! Файл успешно сохранён: {0}",
                "Fertig! Datei erfolgreich gespeichert: {0}",
                "Terminé ! Fichier enregistré avec succès : {0}",
                "¡Listo! Archivo guardado correctamente: {0}"),
            ["SuccessBase"] = Row(
                "Книги успішно об'єднано в один том!\n\nФайл: {0}",
                "Books have been merged into one volume!\n\nFile: {0}",
                "Книги успешно объединены в один том!\n\nФайл: {0}",
                "Die Bücher wurden erfolgreich zu einem Band verbunden!\n\nDatei: {0}",
                "Les livres ont été fusionnés en un seul volume !\n\nFichier : {0}",
                "¡Los libros se han unido en un solo volumen!\n\nArchivo: {0}"),
            ["BrokenImagesAppend"] = Row(
                "\n\nУвага: видалено биті посилання на зображення (відсутній відповідний <binary>): {0}",
                "\n\nWarning: broken image links were removed (the corresponding <binary> is missing): {0}",
                "\n\nВнимание: удалены битые ссылки на изображения (отсутствует соответствующий <binary>): {0}",
                "\n\nAchtung: defekte Bildverweise wurden entfernt (zugehöriges <binary> fehlt): {0}",
                "\n\nAttention : les liens d'images cassés ont été supprimés (le <binary> correspondant est manquant) : {0}",
                "\n\nAtención: se eliminaron los enlaces de imágenes rotos (falta el <binary> correspondiente): {0}"),
            ["BrokenImagesStatusAppend"] = Row(
                " Увага: видалено биті зображення: {0}",
                " Warning: broken images removed: {0}",
                " Внимание: удалены битые изображения: {0}",
                " Achtung: defekte Bilder entfernt: {0}",
                " Attention : images cassées supprimées : {0}",
                " Atención: imágenes rotas eliminadas: {0}"),
            ["SuccessOpenFolderQuestion"] = Row(
                "\n\nВідкрити папку з готовою книгою?",
                "\n\nOpen the folder with the finished book?",
                "\n\nОткрыть папку с готовой книгой?",
                "\n\nOrdner mit dem fertigen Buch öffnen?",
                "\n\nOuvrir le dossier du livre terminé ?",
                "\n\n¿Abrir la carpeta con el libro terminado?"),
            ["SuccessTitle"] = Row(
                "Успішно склеєно",
                "Successfully merged",
                "Успешно склеено",
                "Erfolgreich verbunden",
                "Fusion réussie",
                "Unión correcta"),

            // --- Злиття: помилки ---
            ["XmlStatus"] = Row(
                "Помилка XML-розмітки в одній із книг.",
                "XML markup error in one of the books.",
                "Ошибка XML-разметки в одной из книг.",
                "XML-Fehler in einem der Bücher.",
                "Erreur de balisage XML dans l'un des livres.",
                "Error de marcado XML en uno de los libros."),
            ["XmlBody"] = Row(
                "Помилка синтаксису XML у вхідному файлі (рядок {0}, позиція {1}):\n\n{2}",
                "XML syntax error in the input file (line {0}, position {1}):\n\n{2}",
                "Ошибка синтаксиса XML в исходном файле (строка {0}, позиция {1}):\n\n{2}",
                "XML-Syntaxfehler in der Eingabedatei (Zeile {0}, Position {1}):\n\n{2}",
                "Erreur de syntaxe XML dans le fichier d'entrée (ligne {0}, position {1}) :\n\n{2}",
                "Error de sintaxis XML en el archivo de entrada (línea {0}, posición {1}):\n\n{2}"),
            ["XmlTitle"] = Row(
                "Пошкоджений XML у книзі FB2",
                "Corrupted XML in an FB2 book",
                "Повреждённый XML в книге FB2",
                "Beschädigtes XML in einem FB2-Buch",
                "XML corrompu dans un livre FB2",
                "XML dañado en un libro FB2"),
            ["DataStatus"] = Row(
                "Помилка структури FB2.",
                "FB2 structure error.",
                "Ошибка структуры FB2.",
                "FB2-Strukturfehler.",
                "Erreur de structure FB2.",
                "Error de estructura FB2."),
            ["DataBody"] = Row(
                "Невідповідність стандарту FB2:\n\n{0}",
                "Does not conform to the FB2 standard:\n\n{0}",
                "Не соответствует стандарту FB2:\n\n{0}",
                "Entspricht nicht dem FB2-Standard:\n\n{0}",
                "Ne respecte pas la norme FB2 :\n\n{0}",
                "No cumple el estándar FB2:\n\n{0}"),
            ["DataTitle"] = Row(
                "Некоректна структура книги",
                "Incorrect book structure",
                "Некорректная структура книги",
                "Fehlerhafte Buchstruktur",
                "Structure du livre incorrecte",
                "Estructura del libro incorrecta"),
            ["AccessStatus"] = Row(
                "Відмовлено в доступі до файлу або папки.",
                "Access to the file or folder was denied.",
                "Отказано в доступе к файлу или папке.",
                "Zugriff auf die Datei oder den Ordner wurde verweigert.",
                "Accès au fichier ou au dossier refusé.",
                "Se denegó el acceso al archivo o la carpeta."),
            ["AccessBody"] = Row(
                "Недостатньо прав доступу для читання або запису файлу.\nВиберіть іншу папку (наприклад, Робочий стіл або Документи).\n\nДеталі: {0}",
                "There are not enough rights to read or write the file.\nChoose another folder (for example, Desktop or Documents).\n\nDetails: {0}",
                "Недостаточно прав для чтения или записи файла.\nВыберите другую папку (например, Рабочий стол или Документы).\n\nПодробности: {0}",
                "Keine ausreichenden Rechte zum Lesen oder Schreiben der Datei.\nWählen Sie einen anderen Ordner (z. B. Desktop oder Dokumente).\n\nDetails: {0}",
                "Droits insuffisants pour lire ou écrire le fichier.\nChoisissez un autre dossier (par exemple Bureau ou Documents).\n\nDétails : {0}",
                "No hay permisos suficientes para leer o escribir el archivo.\nElija otra carpeta (por ejemplo, Escritorio o Documentos).\n\nDetalles: {0}"),
            ["AccessTitle"] = Row(
                "Помилка прав доступу",
                "Access rights error",
                "Ошибка прав доступа",
                "Fehler bei Zugriffsrechten",
                "Erreur de droits d'accès",
                "Error de permisos de acceso"),
            ["IoStatus"] = Row(
                "Помилка файлової системи або недостатньо місця на диску.",
                "File system error or not enough disk space.",
                "Ошибка файловой системы или недостаточно места на диске.",
                "Dateisystemfehler oder nicht genügend Speicherplatz.",
                "Erreur du système de fichiers ou espace disque insuffisant.",
                "Error del sistema de archivos o espacio en disco insuficiente."),
            ["IoBody"] = Row(
                "Помилка читання/запису диска (перевірте вільне місце та чи не відкритий файл в іншій програмі):\n\n{0}",
                "Disk read/write error (check free space and whether the file is open in another program):\n\n{0}",
                "Ошибка чтения/записи диска (проверьте свободное место и не открыт ли файл в другой программе):\n\n{0}",
                "Fehler beim Lesen/Schreiben der Festplatte (freien Speicherplatz prüfen und ob die Datei in einem anderen Programm geöffnet ist):\n\n{0}",
                "Erreur de lecture/écriture du disque (vérifiez l'espace libre et si le fichier est ouvert dans un autre programme) :\n\n{0}",
                "Error de lectura/escritura del disco (compruebe el espacio libre y si el archivo está abierto en otro programa):\n\n{0}"),
            ["IoTitle"] = Row(
                "Помилка введення-виведення (IO)",
                "Input/output error (IO)",
                "Ошибка ввода-вывода (IO)",
                "Eingabe-/Ausgabefehler (IO)",
                "Erreur d'entrée/sortie (IO)",
                "Error de entrada/salida (IO)"),
            ["GenericStatus"] = Row(
                "Непередбачена помилка.",
                "Unexpected error.",
                "Непредвиденная ошибка.",
                "Unerwarteter Fehler.",
                "Erreur inattendue.",
                "Error inesperado."),
            ["GenericBody"] = Row(
                "Сталася непередбачена помилка:\n\n{0}",
                "An unexpected error occurred:\n\n{0}",
                "Произошла непредвиденная ошибка:\n\n{0}",
                "Ein unerwarteter Fehler ist aufgetreten:\n\n{0}",
                "Une erreur inattendue s'est produite :\n\n{0}",
                "Se produjo un error inesperado:\n\n{0}"),

            // --- Повідомлення Core (Fb2Loader / Fb2Validator / FileNameHelper) ---
            ["CoreFileNotFound"] = Row(
                "Файл не знайдено: {0}",
                "File not found: {0}",
                "Файл не найден: {0}",
                "Datei nicht gefunden: {0}",
                "Fichier introuvable : {0}",
                "Archivo no encontrado: {0}"),
            ["CoreFileEmpty"] = Row(
                "Файл порожній (0 байтів): {0}",
                "File is empty (0 bytes): {0}",
                "Файл пустой (0 байт): {0}",
                "Datei ist leer (0 Byte): {0}",
                "Le fichier est vide (0 octet) : {0}",
                "El archivo está vacío (0 bytes): {0}"),
            ["CoreXmlDamaged"] = Row(
                "Файл «{0}» має пошкоджену XML-розмітку: {1}",
                "File \"{0}\" has corrupted XML markup: {1}",
                "Файл «{0}» имеет повреждённую XML-разметку: {1}",
                "Datei „{0}“ hat eine beschädigte XML-Struktur: {1}",
                "Le fichier « {0} » a un balisage XML corrompu : {1}",
                "El archivo «{0}» tiene el marcado XML dañado: {1}"),
            ["CoreNotFb2"] = Row(
                "Файл «{0}» не є книгою FB2 (відсутній кореневий елемент <FictionBook>).",
                "File \"{0}\" is not an FB2 book (missing <FictionBook> root element).",
                "Файл «{0}» не является книгой FB2 (отсутствует корневой элемент <FictionBook>).",
                "Datei „{0}“ ist kein FB2-Buch (fehlendes Stammelement <FictionBook>).",
                "Le fichier « {0} » n'est pas un livre FB2 (élément racine <FictionBook> manquant).",
                "El archivo «{0}» no es un libro FB2 (falta el elemento raíz <FictionBook>)."),
            ["CoreBodyMissing"] = Row(
                "У книзі «{0}» відсутній або порожній основний блок тексту <body>.",
                "Book \"{0}\" has no <body> text block or it is empty.",
                "В книге «{0}» отсутствует или пуст основной блок текста <body>.",
                "Im Buch „{0}“ fehlt der Haupttextblock <body> oder er ist leer.",
                "Dans le livre « {0} », le bloc de texte principal <body> est absent ou vide.",
                "En el libro «{0}» falta el bloque de texto principal <body> o está vacío."),
            ["ValidatorBadRoot"] = Row(
                "Внутрішня помилка валідації: втрачено кореневий елемент <FictionBook>.",
                "Internal validation error: <FictionBook> root element is lost.",
                "Внутренняя ошибка валидации: потерян корневой элемент <FictionBook>.",
                "Interner Validierungsfehler: Stammelement <FictionBook> fehlt.",
                "Erreur de validation interne : l'élément racine <FictionBook> est perdu.",
                "Error interno de validación: se perdió el elemento raíz <FictionBook>."),
            ["ValidatorNoDescription"] = Row(
                "Внутрішня помилка валідації: відсутній блок <description>.",
                "Internal validation error: missing <description> block.",
                "Внутренняя ошибка валидации: отсутствует блок <description>.",
                "Interner Validierungsfehler: Block <description> fehlt.",
                "Erreur de validation interne : le bloc <description> est manquant.",
                "Error interno de validación: falta el bloque <description>."),
            ["ValidatorNoBody"] = Row(
                "Внутрішня помилка валідації: відсутній основний блок <body>.",
                "Internal validation error: missing <body> block.",
                "Внутренняя ошибка валидации: отсутствует блок <body>.",
                "Interner Validierungsfehler: Block <body> fehlt.",
                "Erreur de validation interne : le bloc <body> est manquant.",
                "Error interno de validación: falta el bloque <body>."),
            ["ValidatorDupIds"] = Row(
                "В об'єднаному документі знайдено дублікати внутрішніх id: {0}{1}. Склеювання перервано, щоб не зіпсувати посилання на виноски та зображення.",
                "Duplicate internal ids found in the merged document: {0}{1}. Merging was aborted so that footnote and image links are not corrupted.",
                "В объединённом документе найдены дубликаты внутренних id: {0}{1}. Склеивание прервано, чтобы не испортить ссылки на сноски и изображения.",
                "Doppelte interne IDs im zusammengeführten Dokument gefunden: {0}{1}. Das Verbinden wurde abgebrochen, damit Fußnoten- und Bildverweise nicht beschädigt werden.",
                "Identifiants internes en double trouvés dans le document fusionné : {0}{1}. La fusion a été interrompue pour ne pas endommager les liens vers les notes et les images.",
                "Se encontraron id internos duplicados en el documento unido: {0}{1}. La unión se interrumpió para no dañar los enlaces a notas e imágenes."),
            ["ValidatorMoreSuffix"] = Row(
                " та ще {0}",
                " and {0} more",
                " и ещё {0}",
                " und {0} weitere",
                " et {0} de plus",
                " y {0} más"),
            ["PathTooLong"] = Row(
                "Шлях до вихідного файлу занадто довгий. Виберіть папку ближче до кореня диска або скоротіть назву циклу.",
                "The output file path is too long. Choose a folder closer to the drive root or shorten the series title.",
                "Путь к выходному файлу слишком длинный. Выберите папку ближе к корню диска или сократите название цикла.",
                "Der Pfad zur Ausgabedatei ist zu lang. Wählen Sie einen Ordner näher am Laufwerksstamm oder kürzen Sie den Reihentitel.",
                "Le chemin du fichier de sortie est trop long. Choisissez un dossier proche de la racine du disque ou raccourcissez le titre de la série.",
                "La ruta del archivo de salida es demasiado larga. Elija una carpeta más cerca de la raíz del disco o acorte el título de la serie."),

            // --- Згенеровані дані (назва тому, імена файлів) ---
            ["CompleteSuffix"] = Row(
                " - повний",
                " - complete",
                " - полный",
                " - vollständig",
                " - complet",
                " - completo"),
            ["CompleteVolumeSuffix"] = Row(
                "_Повний_Том",
                "_Complete_Volume",
                "_Полный_Том",
                "_Gesamtband",
                "_Volume_complet",
                "_Volumen_completo"),
        };
    }
}
