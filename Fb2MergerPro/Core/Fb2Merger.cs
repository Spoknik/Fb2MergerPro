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
    /// Відповідає за об'єднання структури книг, виносок, зображень, метаданих та атомарне збереження.
    /// </summary>
    internal static class Fb2Merger
    {
        private static readonly XNamespace Fb = Fb2Constants.Fb;
        private static readonly XNamespace Xlink = Fb2Constants.Xlink;

        /// <summary>
        /// Об'єднує список книг FB2 в один том і безпечно зберігає результат через тимчасовий файл.
        /// </summary>
        public static ValidationReport MergeAndSaveAtomically(IReadOnlyList<string> files, string outputFile, string cycleTitle)
        {
            XDocument mainDoc = Fb2Loader.LoadAndValidateInputBook(files[0]);
            RenameIdsAndLinks(mainDoc, "b1_");

            string firstBookTitle = GetBookTitle(mainDoc, Path.GetFileNameWithoutExtension(files[0]));
            WrapEntireBodyIntoBookSection(mainDoc, $"1. {firstBookTitle}");

            List<XElement> collectedAuthors = ExtractAuthors(mainDoc);
            List<string> collectedGenres = ExtractGenres(mainDoc);

            XElement mainRoot = mainDoc.Root!;
            XElement mainBody = mainRoot.Element(Fb + "body")!;

            for (int i = 1; i < files.Count; i++)
            {
                XDocument doc = Fb2Loader.LoadAndValidateInputBook(files[i]);
                string prefix = $"b{i + 1}_";

                RenameIdsAndLinks(doc, prefix);

                string bookTitle = GetBookTitle(doc, Path.GetFileNameWithoutExtension(files[i]));
                string numberedTitle = $"{i + 1}. {bookTitle}";

                collectedAuthors.AddRange(ExtractAuthors(doc));
                collectedGenres.AddRange(ExtractGenres(doc));

                WrapEntireBodyIntoBookSection(doc, numberedTitle);

                // Переносимо сформований розділ тому без клонування в пам'яті
                XElement docMainBody = doc.Root!.Element(Fb + "body")!;
                var bodyElements = docMainBody.Elements().ToList();
                foreach (XElement el in bodyElements)
                {
                    el.Remove();
                    mainBody.Add(el);
                }

                // Об'єднуємо додаткові <body> (виноски/коментарі) за непорожнім атрибутом name
                var extraBodies = doc.Root.Elements(Fb + "body").Skip(1).ToList();
                foreach (XElement extraBody in extraBodies)
                {
                    extraBody.Remove();
                    string? bodyName = extraBody.Attribute("name")?.Value?.Trim();

                    if (!string.IsNullOrEmpty(bodyName))
                    {
                        XElement? targetNotes = mainRoot.Elements(Fb + "body").Skip(1)
                            .FirstOrDefault(b => string.Equals(b.Attribute("name")?.Value?.Trim(), bodyName, StringComparison.OrdinalIgnoreCase));

                        if (targetNotes != null)
                        {
                            var notesChildren = extraBody.Elements().ToList();
                            foreach (XElement child in notesChildren)
                            {
                                child.Remove();
                                targetNotes.Add(child);
                            }
                            continue;
                        }
                    }

                    mainRoot.Elements(Fb + "body").Last().AddAfterSelf(extraBody);
                }

                // Переносимо бінарні дані зображень без дублювання в RAM
                var binaries = doc.Root.Elements(Fb + "binary").ToList();
                foreach (XElement bin in binaries)
                {
                    bin.Remove();
                    mainRoot.Add(bin);
                }
            }

            UpdateAnthologyMetadata(mainDoc, cycleTitle, collectedAuthors, collectedGenres);
            ValidationReport report = Fb2Validator.ValidateMergedDocument(mainDoc);

            string outputDir = Path.GetDirectoryName(outputFile)!;
            string tempFilePath = Path.Combine(outputDir, $".~fb2merge_{Guid.NewGuid():N}.tmp");

            try
            {
                using (FileStream fs = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, Fb2Constants.StreamBufferSize))
                using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false), Fb2Constants.StreamBufferSize))
                {
                    mainDoc.Save(writer);
                    writer.Flush();
                    fs.Flush(true);
                }

                Fb2Validator.VerifySavedFileCanBeParsed(tempFilePath);
                File.Move(tempFilePath, outputFile, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); } catch { }
                }
            }

            return report;
        }

        private static void WrapEntireBodyIntoBookSection(XDocument doc, string bookHeaderTitle)
        {
            XElement body = doc.Root!.Element(Fb + "body")!;

            XElement? coverImage = doc.Root.Element(Fb + "description")
                                           ?.Element(Fb + "title-info")
                                           ?.Element(Fb + "coverpage")
                                           ?.Element(Fb + "image");

            var allBodyNodes = body.Elements().ToList();
            foreach (var node in allBodyNodes)
                node.Remove();

            XElement bookSection = new XElement(Fb + "section",
                new XElement(Fb + "title", new XElement(Fb + "p", bookHeaderTitle))
            );

            if (coverImage != null)
            {
                if (allBodyNodes.Count > 0 && allBodyNodes[0].Name == Fb + "section")
                {
                    bookSection.Add(new XElement(Fb + "section", new XElement(coverImage)));
                }
                else
                {
                    bookSection.Add(new XElement(coverImage));
                }
            }

            bool hasSubSections = allBodyNodes.Any(n => n.Name == Fb + "section");
            if (hasSubSections)
            {
                List<XElement> looseNodesBuffer = new List<XElement>();
                foreach (XElement node in allBodyNodes)
                {
                    if ((node.Name == Fb + "epigraph" || node.Name == Fb + "annotation") &&
                        looseNodesBuffer.Count == 0 && !bookSection.Elements(Fb + "section").Any())
                    {
                        bookSection.Add(node);
                        continue;
                    }

                    if (node.Name == Fb + "section")
                    {
                        if (looseNodesBuffer.Count > 0)
                        {
                            bookSection.Add(new XElement(Fb + "section", looseNodesBuffer));
                            looseNodesBuffer.Clear();
                        }
                        bookSection.Add(node);
                    }
                    else
                    {
                        looseNodesBuffer.Add(node);
                    }
                }

                if (looseNodesBuffer.Count > 0)
                {
                    bookSection.Add(new XElement(Fb + "section", looseNodesBuffer));
                }
            }
            else
            {
                bookSection.Add(allBodyNodes);
            }

            body.Add(bookSection);
        }

        private static string GetBookTitle(XDocument doc, string fallback)
        {
            return Fb2Loader.ExtractBookTitle(doc, fallback);
        }

        /// <summary>
        /// Будує рекомендовану назву об'єднаного тому з назви першої книги:
        /// відрізає хвіст «. Книга N» (включно з примітками на кшталт «(СИ)») і додає суфікс « - повний».
        /// Приклади: «Проводник Хаоса» → «Проводник Хаоса - повний»;
        /// «Проводник Хаоса. Книга 11 (СИ)» → «Проводник Хаоса - повний». Ідемпотентно.
        /// Порожній вхід повертає порожній рядок (fallback — справа викликача).
        /// </summary>
        public static string DeriveOmnibusTitle(string? firstBookTitle)
        {
            if (string.IsNullOrWhiteSpace(firstBookTitle))
                return string.Empty;

            string title = Regex.Replace(firstBookTitle.Trim(),
                @"\.\s*(Книга|Book|Buch|Livre|Libro|Кн\.?)\s*\d+.*$", string.Empty, RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\s*\(СИ\)\s*$", string.Empty, RegexOptions.IgnoreCase)
                         .Trim().TrimEnd('.', ' ').Trim();

            if (title.Length == 0)
                return string.Empty;

            string completeSuffix = AppStrings.Get("CompleteSuffix");
            if (title.EndsWith(completeSuffix, StringComparison.OrdinalIgnoreCase))
                return title;

            return title + completeSuffix;
        }

        private static List<XElement> ExtractAuthors(XDocument doc)
        {
            var authors = doc.Root?.Element(Fb + "description")
                                  ?.Element(Fb + "title-info")
                                  ?.Elements(Fb + "author")
                                  .Select(a => new XElement(a))
                                  .ToList();
            return authors ?? new List<XElement>();
        }

        private static List<string> ExtractGenres(XDocument doc)
        {
            var genres = doc.Root?.Element(Fb + "description")
                                 ?.Element(Fb + "title-info")
                                 ?.Elements(Fb + "genre")
                                 .Select(g => g.Value.Trim())
                                 .Where(v => !string.IsNullOrEmpty(v))
                                 .ToList();
            return genres ?? new List<string>();
        }

        /// <summary>
        /// Ключ дедуплікації автора: лише ім'я особи (first/middle/last name),
        /// з нормалізованими пробілами; home-page та email до ключа не входять.
        /// Якщо імен немає — fallback на nickname/id.
        /// </summary>
        private static string GetAuthorKey(XElement author)
        {
            string ValueOf(string localName) =>
                Regex.Replace(author.Element(Fb + localName)?.Value.Trim() ?? string.Empty, @"\s+", " ");

            string key = string.Join(" ", new[] { ValueOf("first-name"), ValueOf("middle-name"), ValueOf("last-name") })
                               .Trim();
            key = Regex.Replace(key, @"\s+", " ");

            if (key.Length == 0)
                key = ValueOf("nickname");
            if (key.Length == 0)
                key = ValueOf("id");

            return key;
        }

        private static void UpdateAnthologyMetadata(
            XDocument mainDoc,
            string cycleTitle,
            List<XElement> allAuthors,
            List<string> allGenres)
        {
            XElement root = mainDoc.Root!;
            XElement description = root.Element(Fb + "description")!;
            XElement titleInfo = description.Element(Fb + "title-info")!;

            // 1. Загальна назва омнібуса
            XElement? bookTitleEl = titleInfo.Element(Fb + "book-title");
            if (bookTitleEl != null)
                bookTitleEl.Value = cycleTitle;
            else
                titleInfo.Add(new XElement(Fb + "book-title", cycleTitle));

            // 2. Унікальні жанри з усіх книг
            var uniqueGenres = allGenres.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (uniqueGenres.Count > 0)
            {
                titleInfo.Elements(Fb + "genre").Remove();
                foreach (string g in uniqueGenres.AsEnumerable().Reverse())
                {
                    titleInfo.AddFirst(new XElement(Fb + "genre", g));
                }
            }

            // 3. Унікальні автори з усіх книг (ключ — лише ім'я особи, без home-page/email тощо)
            var uniqueAuthors = allAuthors
                .GroupBy(GetAuthorKey, StringComparer.OrdinalIgnoreCase)
                .Where(g => !string.IsNullOrWhiteSpace(g.Key))
                .Select(g => g.First())
                .ToList();

            if (uniqueAuthors.Count > 0)
            {
                titleInfo.Elements(Fb + "author").Remove();
                XElement? lastGenre = titleInfo.Elements(Fb + "genre").LastOrDefault();
                foreach (XElement author in uniqueAuthors)
                {
                    if (lastGenre != null)
                    {
                        lastGenre.AddAfterSelf(author);
                        lastGenre = author;
                    }
                    else
                    {
                        titleInfo.AddFirst(author);
                    }
                }
            }

            // 4. Анотація першої книги лишається недоторканою: жодного тексту про зміст тому на початку.

            // 5. Новий унікальний ідентифікатор документа в <document-info>
            XElement? docInfo = description.Element(Fb + "document-info");
            if (docInfo == null)
            {
                docInfo = new XElement(Fb + "document-info");
                titleInfo.AddAfterSelf(docInfo);
            }

            XElement? idEl = docInfo.Element(Fb + "id");
            string newDocId = $"fb2-anthology-{Guid.NewGuid():D}";
            if (idEl != null)
                idEl.Value = newDocId;
            else
                docInfo.Add(new XElement(Fb + "id", newDocId));
        }

        private static void RenameIdsAndLinks(XDocument doc, string prefix)
        {
            if (doc.Root != null && doc.Root.GetNamespaceOfPrefix("l") == null)
            {
                doc.Root.Add(new XAttribute(XNamespace.Xmlns + "l", Xlink.NamespaceName));
            }

            foreach (XElement el in doc.Descendants())
            {
                XAttribute? idAttr = el.Attribute("id");
                if (idAttr != null && !string.IsNullOrWhiteSpace(idAttr.Value))
                {
                    idAttr.Value = prefix + idAttr.Value.Trim();
                }

                foreach (XAttribute attr in el.Attributes().Where(a => a.Name.LocalName == "href"))
                {
                    string val = attr.Value.Trim();
                    if (val.StartsWith("#") && val.Length > 1)
                    {
                        attr.Value = "#" + prefix + val.Substring(1);
                    }
                }
            }
        }
    }
}
