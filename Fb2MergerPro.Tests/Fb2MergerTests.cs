using System.Globalization;
using System.Text;
using System.Threading;
using System.Xml.Linq;

namespace Fb2MergerPro.Tests;

[Collection("CultureSerial")]
public sealed class Fb2MergerTests : IDisposable
{
    private static readonly XNamespace Fb = Fb2Constants.Fb;

    private readonly string _tempDir;
    private readonly CultureInfo _prevCulture;
    private readonly CultureInfo _prevUiCulture;

    static Fb2MergerTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public Fb2MergerTests()
    {
        _prevCulture = Thread.CurrentThread.CurrentCulture;
        _prevUiCulture = Thread.CurrentThread.CurrentUICulture;
        // Наявні асерти прив'язані до українських рядків — пінимо культуру uk на час тесту.
        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
        Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");

        _tempDir = Path.Combine(Path.GetTempPath(), "Fb2MergerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        Thread.CurrentThread.CurrentCulture = _prevCulture;
        Thread.CurrentThread.CurrentUICulture = _prevUiCulture;
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Не знайдено файл репозиторію: " + Path.Combine(parts));
    }

    private static string? FindRepoDir(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, name);
            if (Directory.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    private string WriteTempBook(string fileName, string xml)
    {
        string path = Path.Combine(_tempDir, fileName);
        File.WriteAllText(path, xml, new UTF8Encoding(false));
        return path;
    }

    private static string MinimalBook(string title, string bodyInnerXml, string extraXml = "") =>
        $"""
        <?xml version="1.0" encoding="utf-8"?>
        <FictionBook xmlns="http://www.gribuser.ru/xml/fictionbook/2.0" xmlns:l="http://www.w3.org/1999/xlink">
        <description><title-info><author><first-name>Тестовий</first-name><last-name>Автор</last-name></author><book-title>{title}</book-title></title-info></description>
        <body>{bodyInnerXml}</body>
        {extraXml}
        </FictionBook>
        """;

    // ---------- DeriveOmnibusTitle ----------

    [Theory]
    [InlineData("Проводник Хаоса", "Проводник Хаоса - повний")]
    [InlineData("Проводник Хаоса. Книга 2", "Проводник Хаоса - повний")]
    [InlineData("Проводник Хаоса. Книга 11 (СИ)", "Проводник Хаоса - повний")]
    [InlineData("Проводник Хаоса - повний", "Проводник Хаоса - повний")]
    [InlineData("Some Cycle. Book 3", "Some Cycle - повний")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void DeriveOmnibusTitle_Cases(string input, string expected)
    {
        Assert.Equal(expected, Fb2Merger.DeriveOmnibusTitle(input));
    }

    [Fact]
    public void DeriveOmnibusTitle_Null_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, Fb2Merger.DeriveOmnibusTitle(null));
    }

    // ---------- Злиття test_data ----------

    [Fact]
    public void Merge_TestDataBooks_TitleAuthorsAnnotationAndSections()
    {
        string book1 = FindRepoFile("test_data", "book1.fb2");
        string book2 = FindRepoFile("test_data", "book2.fb2");

        string cycleTitle = Fb2Merger.DeriveOmnibusTitle(Fb2Loader.ReadBookTitle(book1));
        Assert.Equal("Тестова книга 1 - повний", cycleTitle);

        string output = Path.Combine(_tempDir, "merged.fb2");
        ValidationReport report = Fb2Merger.MergeAndSaveAtomically(
            new List<string> { book1, book2 }, output, cycleTitle);
        Assert.Empty(report.RemovedBrokenImageHrefs);

        XDocument doc = Fb2Loader.LoadAndValidateInputBook(output);
        XElement titleInfo = doc.Root!.Element(Fb + "description")!.Element(Fb + "title-info")!;

        Assert.Equal("Тестова книга 1 - повний", titleInfo.Element(Fb + "book-title")!.Value);

        // Дедуплікація авторів: в обох книгах один і той самий Тестовий Автор
        Assert.Single(titleInfo.Elements(Fb + "author"));

        // Анотація — власна анотація першої книги, БЕЗ абзацу про зміст об'єднаного тому
        string annotationText = titleInfo.Element(Fb + "annotation")?.Value ?? string.Empty;
        Assert.DoesNotContain("Зміст об'єднаного", annotationText);
        Assert.Contains("Це перша тестова книга", annotationText);

        // Початок тому — одразу перша книга: 2 верхньорівневі секції з нумерованими заголовками
        XElement mainBody = doc.Root.Element(Fb + "body")!;
        var bookSections = mainBody.Elements(Fb + "section").ToList();
        Assert.Equal(2, bookSections.Count);
        Assert.Equal("1. Тестова книга 1",
            bookSections[0].Element(Fb + "title")!.Element(Fb + "p")!.Value);
        Assert.Equal("2. Тестова книга 2",
            bookSections[1].Element(Fb + "title")!.Element(Fb + "p")!.Value);

        // Виноска другої книги перенесена з префіксом b2_
        Assert.Contains(doc.Descendants(Fb + "section"),
            s => s.Attribute("id")?.Value == "b2_note1");
    }

    [Fact]
    public void Load_Book3Windows1251_ReadsCorrectly()
    {
        string book3 = FindRepoFile("test_data", "book3_win1251.fb2");
        XDocument doc = Fb2Loader.LoadAndValidateInputBook(book3);

        XElement author = doc.Root!.Element(Fb + "description")!.Element(Fb + "title-info")!.Element(Fb + "author")!;
        Assert.Equal("Тестовий", author.Element(Fb + "first-name")!.Value);
        Assert.Equal("Тестова книга 3 (Windows-1251)",
            doc.Root.Element(Fb + "description")!.Element(Fb + "title-info")!.Element(Fb + "book-title")!.Value);
    }

    // ---------- Дубльовані id: fail-fast ----------

    [Fact]
    public void Merge_DuplicateIds_ThrowsAndCreatesNoOutput()
    {
        string dupBook = WriteTempBook("dup.fb2", MinimalBook("Книга з дублями",
            """
            <section id="dup"><title><p>Розділ 1</p></title><p>Текст</p></section>
            <section id="dup"><title><p>Розділ 2</p></title><p>Текст</p></section>
            """));
        string okBook = WriteTempBook("ok.fb2", MinimalBook("Друга книга",
            """<section id="s1"><title><p>Розділ 1</p></title><p>Текст</p></section>"""));

        string output = Path.Combine(_tempDir, "should_not_exist.fb2");
        var ex = Assert.Throws<InvalidDataException>(() =>
            Fb2Merger.MergeAndSaveAtomically(new List<string> { dupBook, okBook }, output, "Цикл - повний"));

        Assert.Contains("дублікати", ex.Message);
        Assert.False(File.Exists(output), "Вихідний файл не мав бути створений.");
    }

    // ---------- Биті зображення: видалення + звіт ----------

    [Fact]
    public void Merge_BrokenImage_RemovedAndReported()
    {
        string withImage = WriteTempBook("img.fb2", MinimalBook("Книга з картинкою",
            """<section><title><p>Розділ 1</p></title><p><image l:href="#missing"/></p></section>"""));
        string okBook = WriteTempBook("ok2.fb2", MinimalBook("Друга книга",
            """<section><title><p>Розділ 1</p></title><p>Текст</p></section>"""));

        string output = Path.Combine(_tempDir, "merged_img.fb2");
        ValidationReport report = Fb2Merger.MergeAndSaveAtomically(
            new List<string> { withImage, okBook }, output, "Цикл - повний");

        // id картинки отримав префікс першої книги під час перейменування
        Assert.Contains("#b1_missing", report.RemovedBrokenImageHrefs);

        XDocument doc = Fb2Loader.LoadAndValidateInputBook(output);
        Assert.DoesNotContain(doc.Descendants(Fb + "image"),
            img => img.Attributes().Any(a => a.Name.LocalName == "href" && a.Value.Contains("missing")));
    }

    // ---------- Безпечні імена файлів ----------

    [Fact]
    public void BuildSafeOutputPath_NeverCollidesWithInputAndSanitizes()
    {
        string input = Path.Combine(_tempDir, "Мій цикл.fb2");
        string result = FileNameHelper.BuildSafeOutputPath(
            _tempDir, "Мій цикл", new List<string> { input });
        Assert.NotEqual(Path.GetFullPath(input), result);
        Assert.EndsWith("_Повний_Том.fb2", result);

        string reserved = FileNameHelper.BuildSafeOutputPath(
            _tempDir, "CON", Array.Empty<string>());
        Assert.Equal("_CON.fb2", Path.GetFileName(reserved));
    }

    // ---------- Інтеграційне злиття реальних книг Хаосу (лише за env FB2_CHAOS_TEST=1) ----------

    [Fact]
    public void Merge_ChaosCycle_WhenEnabled()
    {
        if (Environment.GetEnvironmentVariable("FB2_CHAOS_TEST") != "1")
            return; // пропускаємо: тест потребує локальної папки з книгами (ігнорується Git-ом)

        string? chaosDir = FindRepoDir("Хаос [Понарошку]");
        Assert.True(chaosDir != null, "Папку «Хаос [Понарошку]» не знайдено.");

        var books = Directory.GetFiles(chaosDir!, "*.fb2")
            .Where(p =>
            {
                string name = Path.GetFileName(p);
                return name.Length > 0 && char.IsDigit(name[0]);
            })
            .OrderBy(p => int.Parse(new string(Path.GetFileName(p).TakeWhile(char.IsDigit).ToArray())))
            .ToList();
        Assert.Equal(12, books.Count);

        string cycleTitle = Fb2Merger.DeriveOmnibusTitle(Fb2Loader.ReadBookTitle(books[0]));
        Assert.Equal("Проводник Хаоса - повний", cycleTitle);

        string outDir = Path.Combine(chaosDir!, "_test_output");
        Directory.CreateDirectory(outDir);
        string output = FileNameHelper.BuildSafeOutputPath(outDir, cycleTitle, books);
        Assert.StartsWith(outDir, output);

        ValidationReport report = Fb2Merger.MergeAndSaveAtomically(books, output, cycleTitle);

        XDocument doc = Fb2Loader.LoadAndValidateInputBook(output);
        XElement titleInfo = doc.Root!.Element(Fb + "description")!.Element(Fb + "title-info")!;

        Assert.Equal("Проводник Хаоса - повний", titleInfo.Element(Fb + "book-title")!.Value);
        Assert.Single(titleInfo.Elements(Fb + "author"));

        string annotationText = titleInfo.Element(Fb + "annotation")?.Value ?? string.Empty;
        Assert.DoesNotContain("Зміст об'єднаного", annotationText);

        XElement mainBody = doc.Root.Element(Fb + "body")!;
        Assert.Equal(12, mainBody.Elements(Fb + "section").Count());
        Assert.NotEmpty(doc.Root.Elements(Fb + "binary"));
        Assert.Empty(report.RemovedBrokenImageHrefs);
    }
}
