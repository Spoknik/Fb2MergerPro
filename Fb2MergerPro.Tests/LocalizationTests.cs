using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Fb2MergerPro.Tests;

/// <summary>Тести, що змінюють культуру потоку, не мають запускатися паралельно.</summary>
[CollectionDefinition("CultureSerial", DisableParallelization = true)]
public sealed class CultureCollectionDefinition
{
}

[Collection("CultureSerial")]
public sealed class LocalizationTests : IDisposable
{
    private readonly CultureInfo _prevCulture;
    private readonly CultureInfo _prevUiCulture;
    private readonly string _tempSettingsPath;

    static LocalizationTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public LocalizationTests()
    {
        _prevCulture = Thread.CurrentThread.CurrentCulture;
        _prevUiCulture = Thread.CurrentThread.CurrentUICulture;
        _tempSettingsPath = Path.Combine(Path.GetTempPath(),
            "Fb2MergerSettings_" + Guid.NewGuid().ToString("N") + ".json");
    }

    public void Dispose()
    {
        Thread.CurrentThread.CurrentCulture = _prevCulture;
        Thread.CurrentThread.CurrentUICulture = _prevUiCulture;
        try { File.Delete(_tempSettingsPath); } catch { }
    }

    private static void SetCulture(string code)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(code);
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
    }

    [Fact]
    public void AllKeys_AreCompleteInAllCultures_WithMatchingPlaceholders()
    {
        var keys = AppStrings.AllKeys.ToList();
        Assert.NotEmpty(keys);

        foreach (string key in keys)
        {
            string ukTemplate = AppStrings.GetForCulture("uk", key);
            Assert.True(ukTemplate.Length > 0, $"Порожнє uk-значення для ключа {key}");
            var ukPlaceholders = PlaceholdersOf(ukTemplate);

            foreach (string culture in AppStrings.SupportedLanguages)
            {
                string value = AppStrings.GetForCulture(culture, key);
                Assert.True(value.Length > 0, $"Порожнє значення для ключа {key} у культурі {culture}");
                Assert.NotEqual(key, value);
                Assert.Equal(ukPlaceholders, PlaceholdersOf(value));
            }
        }
    }

    private static List<string> PlaceholdersOf(string template) =>
        Regex.Matches(template, @"\{\d+\}").Select(m => m.Value).Distinct().OrderBy(x => x).ToList();

    [Fact]
    public void Get_RespectsCurrentCulture()
    {
        SetCulture("en");
        Assert.Equal("➕ Add files", AppStrings.Get("BtnAddFiles"));

        SetCulture("de");
        Assert.Equal("➕ Hinzufügen", AppStrings.Get("BtnAddFiles"));

        SetCulture("uk");
        Assert.Equal("➕ Додати файли", AppStrings.Get("BtnAddFiles"));
    }

    [Fact]
    public void Settings_SaveLoad_RoundTrip()
    {
        var settings = new AppSettings { Language = "de" };
        settings.Save(_tempSettingsPath);

        Assert.True(File.Exists(_tempSettingsPath));
        AppSettings loaded = AppSettings.Load(_tempSettingsPath);
        Assert.Equal("de", loaded.Language);
    }

    [Fact]
    public void Settings_LoadMissingFile_DefaultsToSystemOrUk()
    {
        string systemCode = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        string expected = AppStrings.SupportedLanguages.Contains(systemCode) ? systemCode : "uk";

        AppSettings loaded = AppSettings.Load(_tempSettingsPath); // файлу немає
        Assert.Equal(expected, loaded.Language);
    }

    [Theory]
    [InlineData("en", "Chaos Cycle. Book 2", "Chaos Cycle - complete")]
    [InlineData("de", "Chaos Zyklus. Buch 3", "Chaos Zyklus - vollständig")]
    [InlineData("fr", "Cycle du Chaos. Livre 4", "Cycle du Chaos - complet")]
    [InlineData("es", "Ciclo del Caos. Libro 5", "Ciclo del Caos - completo")]
    [InlineData("ru", "Проводник Хаоса. Книга 2", "Проводник Хаоса - полный")]
    public void DeriveOmnibusTitle_LocalizedSuffix(string culture, string input, string expected)
    {
        SetCulture(culture);
        Assert.Equal(expected, Fb2Merger.DeriveOmnibusTitle(input));
    }
}
