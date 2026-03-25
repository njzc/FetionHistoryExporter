using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using FetionHistoryExporter;
using FetionHistoryExporter.Models;
using FetionHistoryExporter.Services;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class HtmlExporterTests
    {
        [TestMethod]
        public async Task ExportAsync_ShouldCreatePrivateAndGroupFiles_AndUpdateStatistics()
        {
            var outputDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var reader = new Mock<IDatabaseReader>();
            var contacts = new List<Contact>
            {
                new Contact("me", "CurrentUser", 1, "10000"),
                new Contact("alice", "Alice User", 0, "10001")
            };
            var privateMessages = new List<ChatMessage>
            {
                new ChatMessage("1", "alice", "Alice", "hello private", null, 1, new DateTime(2024, 1, 1, 10, 0, 0), false, "alice")
            };
            var groupMessages = new Dictionary<string, IReadOnlyList<ChatMessage>>
            {
                {
                    "Group Chat",
                    new List<ChatMessage>
                    {
                        new ChatMessage("2", "bob", "Bob", "hello group", null, 1, new DateTime(2024, 1, 1, 11, 0, 0), false, "Group Chat")
                    }
                }
            };

            reader.Setup(r => r.GetContactsAsync()).ReturnsAsync(contacts);
            reader.Setup(r => r.GetPrivateMessagesAsync("alice")).ReturnsAsync(privateMessages);
            reader.Setup(r => r.GetGroupMessagesAsync()).ReturnsAsync(groupMessages);

            using (CreateTemplateScope())
            using (var exporter = new HtmlExporter(new ExportOptions { OutputDirectory = outputDirectory }))
            {
                var stats = await exporter.ExportAsync(reader.Object);

                var privateFile = Path.Combine(outputDirectory, "private", FileNameSanitizer.Sanitize("Alice User") + ".html");
                var groupFile = Path.Combine(outputDirectory, "group", FileNameSanitizer.Sanitize("Group Chat") + ".html");

                File.Exists(privateFile).Should().BeTrue();
                File.Exists(groupFile).Should().BeTrue();
                File.ReadAllText(privateFile).Should().Contain("hello private");
                File.ReadAllText(groupFile).Should().Contain("Bob").And.Contain("hello group");

                stats.TotalContacts.Should().Be(1);
                stats.TotalGroups.Should().Be(1);
                stats.TotalMessages.Should().Be(2);
                stats.PerContactCount["Alice User"].Should().Be(1);
                stats.PerContactCount["Group Chat"].Should().Be(1);
            }

            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, true);
            }
        }

        [TestMethod]
        public async Task ExportAsync_WhenContactHasNoMessages_ShouldSkipContact()
        {
            var outputDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var reader = new Mock<IDatabaseReader>();
            var contacts = new List<Contact>
            {
                new Contact("me", "CurrentUser", 1, "10000"),
                new Contact("alice", "Alice User", 0, "10001")
            };
            var emptyMessages = new List<ChatMessage>();
            var emptyGroupMessages = new Dictionary<string, IReadOnlyList<ChatMessage>>();

            reader.Setup(r => r.GetContactsAsync()).ReturnsAsync(contacts);
            reader.Setup(r => r.GetPrivateMessagesAsync("alice")).ReturnsAsync(emptyMessages);
            reader.Setup(r => r.GetGroupMessagesAsync()).ReturnsAsync(emptyGroupMessages);

            using (CreateTemplateScope())
            using (var exporter = new HtmlExporter(new ExportOptions { OutputDirectory = outputDirectory }))
            {
                var stats = await exporter.ExportAsync(reader.Object);

                var privateDir = Path.Combine(outputDirectory, "private");
                Directory.Exists(privateDir).Should().BeTrue();
                Directory.GetFiles(privateDir).Should().BeEmpty();

                stats.TotalContacts.Should().Be(0);
                stats.TotalGroups.Should().Be(0);
                stats.TotalMessages.Should().Be(0);
            }

            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, true);
            }
        }

        [TestMethod]
        public void Constructor_WhenTemplateFilesAreMissing_ShouldThrowFileNotFoundException()
        {
            using (new TemplateScope(null, null))
            {
                Action act = () => new HtmlExporter(new ExportOptions { OutputDirectory = Path.GetTempPath() });
                act.Should().Throw<FileNotFoundException>();
            }
        }

        private static IDisposable CreateTemplateScope(string chatTemplate = null, string groupTemplate = null)
        {
            return new TemplateScope(
                chatTemplate ?? "<html><body><h1>{{ContactName}}</h1>{{Messages}}</body></html>",
                groupTemplate ?? "<html><body><h1>{{GroupName}}</h1>{{Messages}}</body></html>");
        }

        private sealed class TemplateScope : IDisposable
        {
            private readonly string _chatTemplatePath;
            private readonly string _groupTemplatePath;
            private readonly bool _chatTemplateExisted;
            private readonly bool _groupTemplateExisted;
            private readonly string _originalChatTemplate;
            private readonly string _originalGroupTemplate;

            public TemplateScope(string chatTemplate, string groupTemplate)
            {
                var templateDirectory = Path.Combine(AppContext.BaseDirectory, "Templates");
                _chatTemplatePath = Path.Combine(templateDirectory, "chat.html");
                _groupTemplatePath = Path.Combine(templateDirectory, "groupchat.html");
                Directory.CreateDirectory(templateDirectory);

                _chatTemplateExisted = File.Exists(_chatTemplatePath);
                _groupTemplateExisted = File.Exists(_groupTemplatePath);
                _originalChatTemplate = _chatTemplateExisted ? File.ReadAllText(_chatTemplatePath) : null;
                _originalGroupTemplate = _groupTemplateExisted ? File.ReadAllText(_groupTemplatePath) : null;

                WriteOrDelete(_chatTemplatePath, chatTemplate);
                WriteOrDelete(_groupTemplatePath, groupTemplate);
            }

            public void Dispose()
            {
                Restore(_chatTemplatePath, _chatTemplateExisted, _originalChatTemplate);
                Restore(_groupTemplatePath, _groupTemplateExisted, _originalGroupTemplate);
            }

            private static void WriteOrDelete(string path, string content)
            {
                if (content == null)
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }

                    return;
                }

                File.WriteAllText(path, content);
            }

            private static void Restore(string path, bool existed, string originalContent)
            {
                if (existed)
                {
                    File.WriteAllText(path, originalContent);
                    return;
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
