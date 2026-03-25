using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Tests.Unit.Utils
{
    [TestClass]
    public class StringExtensionsTests
    {
        [TestMethod]
        public void FormatGroupName_WithSingleName_ShouldReturnSameName()
        {
            var result = "Alice".FormatGroupName();

            result.Should().Be("Alice");
        }

        [TestMethod]
        public void FormatGroupName_WithMultipleNames_ShouldSortAndJoin()
        {
            var result = "Charlie,Alice,Bob".FormatGroupName();

            result.Should().Be("Alice,Bob,Charlie");
        }

        [TestMethod]
        public void FormatGroupName_WithDuplicateNames_ShouldKeepDuplicates()
        {
            var result = "Bob,Alice,Bob".FormatGroupName();

            result.Should().Be("Alice,Bob,Bob");
        }

        [TestMethod]
        public void FormatGroupName_WithEmptyString_ShouldReturnEmptyString()
        {
            var result = string.Empty.FormatGroupName();

            result.Should().Be(string.Empty);
        }
    }
}
