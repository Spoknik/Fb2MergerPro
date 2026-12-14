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
    /// Забезпечує буферизоване потокове читання FB2, розпізнавання кодувань (UTF-8, Windows-1251, KOI8-U, KOI8-R) та перевірку структури.
    /// </summary>
    internal static class Fb2Loader
    {
        /// <summary>
        /// Завантажує книгу через буферизований FileStream і перевіряє наявність обов'язкових тегів FB2.
        /// </summary>
        public static XDocument LoadAndValidateInputBook(string path)
        {
            string fileName = Path.GetFileName(path);
            FileInfo fi = new FileInfo(path);
            if (!fi.Exists)
                throw new FileNotFoundException($"Файл не знайдено: {fileName}");
            if (fi.Length == 0)
                throw new InvalidDataException($"Файл порожній (0 байтів): {fileName}");

            Encoding detectedEncoding = DetectXmlEncoding(path);

            XDocument doc;
            try
            {
                using FileStream fs = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: Fb2Constants.StreamBufferSize,
                    options: FileOptions.SequentialScan);

                using StreamReader sr = new StreamReader(fs, detectedEncoding, detectEncodingFromByteOrderMarks: true, bufferSize: Fb2Constants.StreamBufferSize);

                XmlReaderSettings settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    CheckCharacters = false
                };

                using XmlReader xmlReader = XmlReader.Create(sr, settings);
                doc = XDocument.Load(xmlReader);
            }
            catch (XmlException ex)
            {
                throw new XmlException($"Файл «{fileName}» має пошкоджену XML-розмітку: {ex.Message}", ex, ex.LineNumber, ex.LinePosition);
            }

            ValidateAndRepairBasicFb2Structure(doc, fileName);
            return doc;
        }

        /// <summary>
        /// Витягує значення &lt;book-title&gt; із завантаженої книги або повертає запасне значення.
        /// </summary>
        public static string ExtractBookTitle(XDocument doc, string fallback)
        {
            string? title = doc.Root?.Element(Fb2Constants.Fb + "description")
                                    ?.Element(Fb2Constants.Fb + "title-info")
                                    ?.Element(Fb2Constants.Fb + "book-title")?.Value;
            return string.IsNullOrWhiteSpace(title) ? fallback : title.Trim();
        }

        /// <summary>
        /// Читає &lt;book-title&gt; першої книги для автоматичної назви об'єднаного тому.
        /// Повертає null, якщо назви немає або файл не вдалося прочитати.
        /// </summary>
        public static string? ReadBookTitle(string path)
        {
            try
            {
                XDocument doc = LoadAndValidateInputBook(path);
                string? title = doc.Root?.Element(Fb2Constants.Fb + "description")
                                        ?.Element(Fb2Constants.Fb + "title-info")
                                        ?.Element(Fb2Constants.Fb + "book-title")?.Value;
                return string.IsNullOrWhiteSpace(title) ? null : title.Trim();
            }
            catch
            {
                return null;
            }
        }

        private static void ValidateAndRepairBasicFb2Structure(XDocument doc, string fileName)
        {
            XElement? root = doc.Root;
            if (root == null || root.Name.LocalName != "FictionBook")
            {
                throw new InvalidDataException($"Файл «{fileName}» не є книгою FB2 (відсутній кореневий елемент <FictionBook>).");
            }

            if (root.Name.Namespace != Fb2Constants.Fb)
            {
                NormalizeNamespaceToFb2(root);
            }

            XElement? mainBody = root.Element(Fb2Constants.Fb + "body");
            if (mainBody == null || !mainBody.HasElements)
            {
                throw new InvalidDataException($"У книзі «{fileName}» відсутній або порожній основний блок тексту <body>.");
            }

            // Якщо в книзі відсутній <description> або <title-info>, реконструюємо базову шапку
            XElement? description = root.Element(Fb2Constants.Fb + "description");
            if (description == null)
            {
                description = new XElement(Fb2Constants.Fb + "description");
                root.AddFirst(description);
            }

            if (description.Element(Fb2Constants.Fb + "title-info") == null)
            {
                description.AddFirst(new XElement(Fb2Constants.Fb + "title-info",
                    new XElement(Fb2Constants.Fb + "book-title", Path.GetFileNameWithoutExtension(fileName))));
            }
        }

        private static Encoding DetectXmlEncoding(string path)
        {
            byte[] headerBytes = new byte[512];
            int bytesRead;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                bytesRead = fs.Read(headerBytes, 0, headerBytes.Length);
            }

            if (bytesRead >= 3 && headerBytes[0] == 0xEF && headerBytes[1] == 0xBB && headerBytes[2] == 0xBF)
                return Encoding.UTF8;
            if (bytesRead >= 2 && headerBytes[0] == 0xFF && headerBytes[1] == 0xFE)
                return Encoding.Unicode;
            if (bytesRead >= 2 && headerBytes[0] == 0xFE && headerBytes[1] == 0xFF)
                return Encoding.BigEndianUnicode;

            string asciiHeader = Encoding.ASCII.GetString(headerBytes, 0, bytesRead);
            Match m = Regex.Match(asciiHeader, @"encoding\s*=\s*[""'](?<enc>[^""']+)[""']", RegexOptions.IgnoreCase);

            if (m.Success)
            {
                string encName = m.Groups["enc"].Value.Trim().ToLowerInvariant();
                if (encName == "koi8-u")
                    return Encoding.GetEncoding(21866); // Українська KOI8-U
                if (encName == "koi8-r")
                    return Encoding.GetEncoding(20866); // Російська KOI8-R
                if (encName == "windows-1251" || encName == "cp1251")
                    return Encoding.GetEncoding(1251);

                try
                {
                    return Encoding.GetEncoding(encName);
                }
                catch
                {
                    return Encoding.UTF8;
                }
            }

            return Encoding.UTF8;
        }

        private static void NormalizeNamespaceToFb2(XElement root)
        {
            XNamespace oldNs = root.Name.Namespace;
            foreach (XElement el in root.DescendantsAndSelf())
            {
                if (el.Name.Namespace == oldNs)
                {
                    el.Name = Fb2Constants.Fb.GetName(el.Name.LocalName);
                }
            }
        }
    }
}
