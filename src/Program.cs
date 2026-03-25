using FetionHistoryExporter.Services;
using NLog;
using NLog.Config;
using NLog.Targets;
using System;
using System.IO;
using System.Threading.Tasks;

namespace FetionHistoryExporter
{
    public class Program
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static int Main(string[] args)
        {
            ConfigureLogging();

            try
            {
                var parsed = CommandLine.Parser.Default.ParseArguments<ExportOptions>(args);
                if (parsed == null || parsed.Value == null)
                {
                    return 1;
                }

                var options = parsed.Value;

                Log.Info("Fetion Chat History Exporter");
                Log.Info("Database: {0}", options.DatabasePath);
                Log.Info("Output: {0}", options.OutputDirectory);

                return ExportAsync(options).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Export failed");
                return 1;
            }
            finally
            {
                LogManager.Shutdown();
            }
        }

        private static void ConfigureLogging()
        {
            var config = new LoggingConfiguration();
            var fileTarget = new FileTarget("file")
            {
                FileName = "${basedir}/logs/export-${shortdate}.log",
                Layout = "${longdate} ${level:uppercase=true} ${message} ${exception:format=tostring}"
            };
            var consoleTarget = new ConsoleTarget("console")
            {
                Layout = "${longdate} ${level:uppercase=true} ${message} ${exception:format=tostring}"
            };
            config.AddTarget(fileTarget);
            config.AddTarget(consoleTarget);
            config.AddRule(LogLevel.Info, LogLevel.Fatal, fileTarget);
            config.AddRule(LogLevel.Info, LogLevel.Fatal, consoleTarget);
            LogManager.Configuration = config;
        }

        private static async Task<int> ExportAsync(ExportOptions options)
        {
            var dbPath = options.DatabasePath;

            if (!File.Exists(dbPath))
            {
                Log.Error("Database file not found at {0}", dbPath);
                return 1;
            }

            var decryptor = new DatabaseDecryptor(dbPath, options.FetionId);
            var connection = decryptor.OpenConnection();

            IDatabaseReader reader;
            DatabaseFormat format;

            if (options.Format.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                var detector = new FormatDetector(dbPath, options.FetionId);
                format = detector.DetectFormat();
                Log.Info("Detected database format: {0}", format);
            }
            else
            {
                var formatLower = options.Format.ToLowerInvariant();
                if (formatLower == "original")
                {
                    format = DatabaseFormat.Original;
                }
                else if (formatLower == "v5")
                {
                    format = DatabaseFormat.V5;
                }
                else
                {
                    throw new ArgumentException(string.Format("Unsupported format: {0}. Use 'original', 'v5', or 'auto'", options.Format));
                }
                Log.Info("Using specified format: {0}", format);
            }

            if (format == DatabaseFormat.Original)
            {
                reader = new OriginalFormatReader(connection,options.FetionId);
            }
            else if (format == DatabaseFormat.V5)
            {
                reader = new V5FormatReader(connection, options.FetionId);
            }
            else
            {
                throw new InvalidOperationException("Unknown database format");
            }

            if (options.ExportAllTablesCsv)
            {
                var csvOutputDirectory = Path.Combine(options.OutputDirectory, "all-tables-csv");
                Log.Info("Exporting all tables to CSV: {0}", csvOutputDirectory);
                await reader.ExportAllTablesToCsvAsync(csvOutputDirectory);
            }

            using (var exporter = new HtmlExporter(options))
            {
                var stats = await exporter.ExportAsync(reader);

                Log.Info("Export completed: {0} contacts, {1} messages",
                    stats.TotalContacts, stats.TotalMessages);

                if (options.StatsFormat.Equals("json", StringComparison.OrdinalIgnoreCase))
                {
                    var json = Newtonsoft.Json.JsonConvert.SerializeObject(stats, Newtonsoft.Json.Formatting.Indented);
                    Console.WriteLine(json);
                }
                else
                {
                    Console.WriteLine(string.Format("\nExport Summary:"));
                    Console.WriteLine(string.Format("  Total contacts: {0}", stats.TotalContacts));
                    Console.WriteLine(string.Format("  Total groups: {0}", stats.TotalGroups));
                    Console.WriteLine(string.Format("  Total messages: {0}", stats.TotalMessages));
                    foreach (var kvp in stats.PerContactCount)
                    {
                        Console.WriteLine(string.Format("    {0}: {1} messages", kvp.Key, kvp.Value));
                    }
                }
            }

            return 0;
        }
    }
}
