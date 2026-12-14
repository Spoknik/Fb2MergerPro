using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Fb2MergerPro
{
    /// <summary>
    /// Налаштування програми, що зберігаються: мова інтерфейсу в %LocalAppData%\Fb2MergerPro\settings.json.
    /// </summary>
    internal sealed class AppSettings
    {
        public string Language { get; set; } = "uk";

        private static string DefaultPath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fb2MergerPro",
                "settings.json");

        /// <summary>
        /// Завантажує налаштування; за відсутності файлу — мова системи (якщо підтримується), інакше uk.
        /// </summary>
        public static AppSettings Load(string? path = null)
        {
            string settingsPath = path ?? DefaultPath;
            try
            {
                if (File.Exists(settingsPath))
                {
                    string json = File.ReadAllText(settingsPath);
                    var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                    if (loaded != null && AppStrings.SupportedLanguages.Contains(loaded.Language))
                        return loaded;
                }
            }
            catch
            {
                // Битий або недоступний файл налаштувань не має ламати запуск програми.
            }

            string systemCode = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return new AppSettings
            {
                Language = AppStrings.SupportedLanguages.Contains(systemCode) ? systemCode : "uk"
            };
        }

        /// <summary>Зберігає налаштування; помилки запису мовчки ігноруються (не критично для роботи).</summary>
        public void Save(string? path = null)
        {
            string settingsPath = path ?? DefaultPath;
            try
            {
                string? dir = Path.GetDirectoryName(settingsPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(settingsPath, JsonSerializer.Serialize(this));
            }
            catch
            {
                // Не вдалося зберегти — мова діятиме лише в поточній сесії.
            }
        }
    }
}
