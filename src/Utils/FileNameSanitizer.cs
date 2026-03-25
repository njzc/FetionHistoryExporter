using System;
using System.IO;
using System.Text.RegularExpressions;

namespace FetionHistoryExporter.Utils
{
    public static class FileNameSanitizer
    {
        private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();

        public static string Sanitize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "unnamed";

            var sanitized = name.Trim();
            foreach (var c in InvalidChars)
            {
                sanitized = sanitized.Replace(c, '_');
            }

            sanitized = Regex.Replace(sanitized, @"\s+", "_");

            if (sanitized.Length > 100)
                sanitized = sanitized.Substring(0, 100);

            return sanitized;
        }
    }
}
