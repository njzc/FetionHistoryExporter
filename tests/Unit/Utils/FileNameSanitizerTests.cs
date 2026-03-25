using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Tests.Unit.Utils
{
    [TestClass]
    public class FileNameSanitizerTests
    {
        [TestMethod]
        public void Sanitize_WithValidName_ShouldReturnSame()
        {
            var result = FileNameSanitizer.Sanitize("UserA");

            result.Should().Be("UserA");
        }

        [TestMethod]
        public void Sanitize_WithInvalidChars_ShouldReplaceThem()
        {
            var result = FileNameSanitizer.Sanitize("User<>A");

            result.Should().NotContain("<");
            result.Should().NotContain(">");
        }

        [TestMethod]
        public void Sanitize_WithWhitespace_ShouldTrimAndReplaceInnerWhitespace()
        {
            var result = FileNameSanitizer.Sanitize("  User   A  ");

            result.Should().Be("User_A");
        }

        [TestMethod]
        public void Sanitize_WithEmptyName_ShouldReturnUnnamed()
        {
            var result = FileNameSanitizer.Sanitize("  ");

            result.Should().Be("unnamed");
        }

        [TestMethod]
        public void Sanitize_WithLongName_ShouldTruncateTo100Characters()
        {
            var result = FileNameSanitizer.Sanitize(new string('a', 120));

            result.Length.Should().Be(100);
        }
    }
}
