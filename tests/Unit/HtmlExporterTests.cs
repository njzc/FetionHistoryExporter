using Microsoft.VisualStudio.TestTools.UnitTesting;
using FluentAssertions;
using FetionHistoryExporter.Models;
using FetionHistoryExporter.Services;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Tests.Integration
{
    [TestClass]
    public class HtmlExporterTests
    {
        [TestMethod]
        public void ExportStatistics_AddContact_ShouldTrackCounts()
        {
            var stats = new ExportStatistics();
            
            stats.AddContact("UserA", 10);
            stats.AddContact("UserB", 20);
            
            stats.TotalContacts.Should().Be(2);
            stats.TotalMessages.Should().Be(30);
            stats.PerContactCount["UserA"].Should().Be(10);
            stats.PerContactCount["UserB"].Should().Be(20);
        }

        [TestMethod]
        public void FileNameSanitizer_Sanitize_WithValidName_ShouldReturnSame()
        {
            var result = FileNameSanitizer.Sanitize("UserA");
            
            result.Should().Be("UserA");
        }

        [TestMethod]
        public void FileNameSanitizer_Sanitize_WithInvalidChars_ShouldReplace()
        {
            var result = FileNameSanitizer.Sanitize("User<>A");
            
            result.Should().NotContain("<");
            result.Should().NotContain(">");
        }

        [TestMethod]
        public void FileNameSanitizer_Sanitize_WithWhitespace_ShouldTrim()
        {
            var result = FileNameSanitizer.Sanitize("  UserA  ");
            
            result.Should().Be("UserA");
        }

        [TestMethod]
        public void FileNameSanitizer_Sanitize_WithEmpty_ShouldReturnUnnamed()
        {
            var result = FileNameSanitizer.Sanitize("");
            
            result.Should().Be("unnamed");
        }
    }
}
