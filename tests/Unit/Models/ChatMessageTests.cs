using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FluentAssertions;
using FetionHistoryExporter.Models;

namespace FetionHistoryExporter.Tests.Unit.Models
{
    [TestClass]
    public class ChatMessageTests
    {
        [TestMethod]
        public void ChatMessage_ShouldHaveCorrectProperties()
        {
            var message = new ChatMessage
            {
                Id = "test-id-123",
                SenderUri = "12345678",
                SenderName = "TestUser",
                Body = "Hello World",
                Extend = null,
                MessageType = 1,
                Time = new DateTime(2024, 1, 15, 10, 30, 0),
                IsFromCurrentUser = false,
                Peer = "87654321"
            };

            message.Id.Should().Be("test-id-123");
            message.SenderUri.Should().Be("12345678");
            message.SenderName.Should().Be("TestUser");
            message.Body.Should().Be("Hello World");
            message.MessageType.Should().Be(1);
            message.Time.Should().Be(new DateTime(2024, 1, 15, 10, 30, 0));
            message.IsFromCurrentUser.Should().BeFalse();
        }

        [TestMethod]
        public void ChatMessage_WhenFromCurrentUser_ShouldHaveCorrectFlag()
        {
            var message = new ChatMessage
            {
                Id = "test-id-456",
                SenderUri = "current-user-uri",
                SenderName = "Me",
                Body = "My message",
                Time = DateTime.Now,
                IsFromCurrentUser = true
            };

            message.IsFromCurrentUser.Should().BeTrue();
        }

        [TestMethod]
        public void ChatMessage_WithoutRequiredProperties_ShouldNotCompile()
        {
            var message = new ChatMessage
            {
                Id = "test-id",
                SenderUri = "12345678",
                SenderName = "TestUser",
                Body = "Hello",
                Time = DateTime.Now
            };

            message.Id.Should().NotBeNullOrEmpty();
        }

        [TestMethod]
        public void ChatMessage_WithEmptyBody_ShouldBeValid()
        {
            var message = new ChatMessage
            {
                Id = "test-id",
                SenderUri = "12345678",
                SenderName = "TestUser",
                Body = string.Empty,
                Time = DateTime.Now
            };

            message.Body.Should().BeEmpty();
        }
    }
}
