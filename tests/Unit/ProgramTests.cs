using CommandLine;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter;

namespace FetionHistoryExporter.Tests.Unit
{
    [TestClass]
    public class ProgramTests
    {
        [TestMethod]
        public void ParseArguments_WithExportAllTablesCsvFlag_ShouldSetPropertyToTrue()
        {
            var result = Parser.Default.ParseArguments<ExportOptions>(new[]
            {
                "-d", "test.db",
                "-f", "12345",
                "--export-all-tables-csv"
            });

            result.Value.Should().NotBeNull();
            result.Value.ExportAllTablesCsv.Should().BeTrue();
        }

        [TestMethod]
        public void ParseArguments_WithFormatOriginal_ShouldSetFormatToOriginal()
        {
            var result = Parser.Default.ParseArguments<ExportOptions>(new[]
            {
                "-d", "test.db",
                "-f", "12345",
                "--format", "original"
            });

            result.Value.Should().NotBeNull();
            result.Value.Format.Should().Be("original");
        }

        [TestMethod]
        public void ParseArguments_WithFormatV5_ShouldSetFormatToV5()
        {
            var result = Parser.Default.ParseArguments<ExportOptions>(new[]
            {
                "-d", "test.db",
                "-f", "12345",
                "--format", "v5"
            });

            result.Value.Should().NotBeNull();
            result.Value.Format.Should().Be("v5");
        }

        [TestMethod]
        public void ParseArguments_WithStatsFormatJson_ShouldSetStatsFormatToJson()
        {
            var result = Parser.Default.ParseArguments<ExportOptions>(new[]
            {
                "-d", "test.db",
                "-f", "12345",
                "--stats-format", "json"
            });

            result.Value.Should().NotBeNull();
            result.Value.StatsFormat.Should().Be("json");
        }

        [TestMethod]
        public void ParseArguments_WithOutputDirectory_ShouldSetOutputDirectory()
        {
            var result = Parser.Default.ParseArguments<ExportOptions>(new[]
            {
                "-d", "test.db",
                "-f", "12345",
                "-o", "custom-output"
            });

            result.Value.Should().NotBeNull();
            result.Value.OutputDirectory.Should().Be("custom-output");
        }
    }
}
