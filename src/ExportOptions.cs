using CommandLine;

namespace FetionHistoryExporter
{
    public class ExportOptions
    {
        [Option('d', "database", Required = true, HelpText = "Path to Fetion database file")]
        public string DatabasePath { get; set; } = string.Empty;

        [Option('f', "fetion-id", Required = true, HelpText = "User's Fetion ID (used as password)")]
        public string FetionId { get; set; } = string.Empty;

        [Option('o', "output", Default = "./export", HelpText = "Output directory for HTML files")]
        public string OutputDirectory { get; set; } = "./export";

        [Option("format", Default = "auto", HelpText = "Force format (original/v5/auto)")]
        public string Format { get; set; } = "auto";

        [Option("stats-format", Default = "text", HelpText = "Statistics output format (text/json)")]
        public string StatsFormat { get; set; } = "text";

        [Option("export-all-tables-csv", Default = false, HelpText = "Export all database tables to CSV files under the output directory")]
        public bool ExportAllTablesCsv { get; set; }
    }
}
