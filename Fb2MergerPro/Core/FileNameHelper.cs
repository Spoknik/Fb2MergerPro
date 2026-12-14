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
    /// Формує безпечні імена файлів для Windows та захищає вхідні книги від перезапису.
    /// </summary>
    internal static class FileNameHelper
    {
        private static readonly HashSet<string> ReservedWindowsNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        /// <summary>
        /// Повертає канонічний абсолютний шлях без кінцевих слешів.
        /// </summary>
        public static string NormalizePath(string path)
        {
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        /// <summary>
        /// Очищує назву файлу від заборонених символів, зарезервованих імен (CON, NUL...) та обмежує довжину.
        /// </summary>
        public static string SanitizeBaseFileName(string rawName)
        {
            string cleaned = rawName.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                cleaned = cleaned.Replace(c, '_');
            }

            cleaned = cleaned.TrimEnd('.', ' ');
            if (string.IsNullOrWhiteSpace(cleaned))
                cleaned = AppStrings.Get("FallbackTitle");

            if (cleaned.Length > Fb2Constants.MaxSafeFileNameLength)
                cleaned = cleaned.Substring(0, Fb2Constants.MaxSafeFileNameLength).TrimEnd('.', ' ');

            string nameWithoutExt = Path.GetFileNameWithoutExtension(cleaned);
            if (ReservedWindowsNames.Contains(cleaned) || ReservedWindowsNames.Contains(nameWithoutExt))
            {
                cleaned = "_" + cleaned;
            }

            return cleaned;
        }

        /// <summary>
        /// Будує остаточний шлях для збереження та гарантує, що він не збігається з жодною вхідною книгою.
        /// </summary>
        public static string BuildSafeOutputPath(string outputDir, string rawTitle, IReadOnlyCollection<string> inputFiles)
        {
            string normalizedDir = NormalizePath(outputDir);
            var inputSet = inputFiles.Select(NormalizePath).ToHashSet(StringComparer.OrdinalIgnoreCase);

            string baseName = SanitizeBaseFileName(rawTitle);
            string candidatePath = NormalizePath(Path.Combine(normalizedDir, baseName + ".fb2"));

            int attempt = 1;
            while (inputSet.Contains(candidatePath))
            {
                string suffix = attempt == 1
                    ? AppStrings.Get("CompleteVolumeSuffix")
                    : AppStrings.Get("CompleteVolumeSuffix") + "_" + attempt;
                candidatePath = NormalizePath(Path.Combine(normalizedDir, baseName + suffix + ".fb2"));
                attempt++;
            }

            if (candidatePath.Length >= Fb2Constants.MaxWindowsPathLength)
                throw new PathTooLongException(AppStrings.Get("PathTooLong"));

            return candidatePath;
        }
    }
}
