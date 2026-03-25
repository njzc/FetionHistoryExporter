using Microsoft.VisualStudio.TestTools.UnitTesting;
using FluentAssertions;
using FetionHistoryExporter.Models;

namespace FetionHistoryExporter.Tests.Unit.Models
{
    [TestClass]
    public class ContactTests
    {
        [TestMethod]
        public void IsCurrentUser_WhenTypeIs1_ShouldReturnTrue()
        {
            var contact = new Contact
            {
                Uri = "12345678",
                Name = "CurrentUser",
                Type = 1,
                FetionNum = "123456"
            };

            contact.IsCurrentUser.Should().BeTrue();
        }

        [TestMethod]
        public void IsCurrentUser_WhenTypeIs0_ShouldReturnFalse()
        {
            var contact = new Contact
            {
                Uri = "12345678",
                Name = "OtherUser",
                Type = 0,
                FetionNum = "123456"
            };

            contact.IsCurrentUser.Should().BeFalse();
        }
    }
}
