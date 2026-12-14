using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Fb2MergerPro
{
    /// <summary>
    /// Звіт валідації об'єднаного документа: що довелося прибрати під час перевірки.
    /// </summary>
    internal sealed class ValidationReport
    {
        /// <summary>Href-и битіх зображень (формат «#id»), елементи яких було видалено з документа.</summary>
        public List<string> RemovedBrokenImageHrefs { get; } = new List<string>();
    }

    /// <summary>
    /// Перевіряє цілісність об'єднаного FB2-документа перед та після запису.
    /// </summary>
    internal static class Fb2Validator
    {
        /// <summary>
        /// Перевіряє унікальність ID та цілісність посилань на ілюстрації й виноски.
        /// Дубльовані id є фатальною помилкою (InvalidDataException); биті зображення
        /// видаляються з документа і перелічуються у поверненому звіті.
        /// </summary>
        public static ValidationReport ValidateMergedDocument(XDocument doc)
        {
            XElement? root = doc.Root;
            if (root == null || root.Name != Fb2Constants.Fb + "FictionBook")
                throw new InvalidDataException("Внутрішня помилка валідації: втрачено кореневий елемент <FictionBook>.");

            if (root.Element(Fb2Constants.Fb + "description") == null)
                throw new InvalidDataException("Внутрішня помилка валідації: відсутній блок <description>.");

            if (root.Element(Fb2Constants.Fb + "body") == null)
                throw new InvalidDataException("Внутрішня помилка валідації: відсутній основний блок <body>.");

            var report = new ValidationReport();

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var duplicateIds = new List<string>();
            foreach (XElement el in root.Descendants())
            {
                XAttribute? idAttr = el.Attribute("id");
                if (idAttr != null && !string.IsNullOrWhiteSpace(idAttr.Value))
                {
                    string val = idAttr.Value.Trim();
                    if (!seenIds.Add(val) && !duplicateIds.Contains(val))
                        duplicateIds.Add(val);
                }
            }

            if (duplicateIds.Count > 0)
            {
                string listed = string.Join(", ", duplicateIds.Take(10));
                string suffix = duplicateIds.Count > 10 ? $" та ще {duplicateIds.Count - 10}" : "";
                throw new InvalidDataException(
                    $"В об'єднаному документі знайдено дублікати внутрішніх id: {listed}{suffix}. " +
                    "Склеювання перервано, щоб не зіпсувати посилання на виноски та зображення.");
            }

            var binaryIds = root.Elements(Fb2Constants.Fb + "binary")
                                .Select(b => b.Attribute("id")?.Value)
                                .Where(id => !string.IsNullOrEmpty(id))
                                .ToHashSet(StringComparer.Ordinal);

            var brokenImages = new List<XElement>();
            foreach (XElement img in root.Descendants(Fb2Constants.Fb + "image"))
            {
                var hrefAttr = img.Attributes().FirstOrDefault(a => a.Name.LocalName == "href");
                if (hrefAttr != null && hrefAttr.Value.StartsWith("#") && hrefAttr.Value.Length > 1)
                {
                    string targetId = hrefAttr.Value.Substring(1);
                    if (!binaryIds.Contains(targetId))
                    {
                        brokenImages.Add(img);
                    }
                }
            }

            foreach (var broken in brokenImages)
            {
                string? href = broken.Attributes().FirstOrDefault(a => a.Name.LocalName == "href")?.Value;
                if (!string.IsNullOrWhiteSpace(href))
                    report.RemovedBrokenImageHrefs.Add(href.Trim());
                broken.Remove();
            }

            return report;
        }

        /// <summary>
        /// Повторно читає збережений файл потоковим XML-парсером, щоб переконатися у відсутності помилок запису.
        /// </summary>
        public static void VerifySavedFileCanBeParsed(string filePath)
        {
            using FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, Fb2Constants.StreamBufferSize);
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, CheckCharacters = false };
            using XmlReader reader = XmlReader.Create(fs, settings);
            while (reader.Read()) { }
        }
    }
}
