using System.Linq;

namespace FetionHistoryExporter.Utils
{
    public static class StringExtensions
    {
        public static string FormatGroupName(this string str)
        {
            const char separator = ',';
            return str.Split(separator).OrderBy(n => n).Aggregate((a, b) => a + separator + b);
        }
    }
}
