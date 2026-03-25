using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Models;

namespace FetionHistoryExporter.Tests.Unit.Models
{
    [TestClass]
    public class ExportStatisticsTests
    {
        [TestMethod]
        public void AddContact_ShouldTrackContactCounts()
        {
            var stats = new ExportStatistics();

            stats.AddContact("UserA", 10);
            stats.AddContact("UserB", 20);

            stats.TotalContacts.Should().Be(2);
            stats.TotalGroups.Should().Be(0);
            stats.TotalMessages.Should().Be(30);
            stats.PerContactCount["UserA"].Should().Be(10);
            stats.PerContactCount["UserB"].Should().Be(20);
        }

        [TestMethod]
        public void AddGroup_ShouldTrackGroupCounts()
        {
            var stats = new ExportStatistics();

            stats.AddGroup("GroupA", 5);
            stats.AddGroup("GroupB", 7);

            stats.TotalContacts.Should().Be(0);
            stats.TotalGroups.Should().Be(2);
            stats.TotalMessages.Should().Be(12);
            stats.PerContactCount["GroupA"].Should().Be(5);
            stats.PerContactCount["GroupB"].Should().Be(7);
        }
    }
}
