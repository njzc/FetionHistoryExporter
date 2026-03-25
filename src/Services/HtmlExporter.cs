using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using FetionHistoryExporter.Models;
using FetionHistoryExporter.Utils;
using NLog;

namespace FetionHistoryExporter.Services
{
    public class HtmlExporter : IDisposable
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly ExportOptions _options;
        private readonly string _template;
        private readonly string _groupTemplate;

        public HtmlExporter(ExportOptions options)
        {
            _options = options;
            _template = LoadTemplate("chat.html");
            _groupTemplate = LoadTemplate("groupchat.html");
        }

        public async Task<ExportStatistics> ExportAsync(IDatabaseReader reader)
        {
            if (!Directory.Exists(_options.OutputDirectory))
            {
                Directory.CreateDirectory(_options.OutputDirectory);
            }

            var stats = new ExportStatistics();
            var privateDirectory = Path.Combine(_options.OutputDirectory, "private");
            var groupDirectory = Path.Combine(_options.OutputDirectory, "group");

            Directory.CreateDirectory(groupDirectory);
            Directory.CreateDirectory(privateDirectory);

            Logger.Info("Loading group messages...");
            await ExportGroupMessagesAsync(reader, groupDirectory, stats);

            Logger.Info("Loading contacts...");
            var contacts = await reader.GetContactsAsync();
            Logger.Info("Found {0} contacts", contacts.Count);
            await ExportContactsAsync(reader, contacts.Where(c => !c.IsCurrentUser), privateDirectory, stats);

            return stats;
        }

        private async Task ExportContactsAsync(
            IDatabaseReader reader,
            IEnumerable<Contact> contacts,
            string outputDirectory,
            ExportStatistics stats)
        {
            foreach (var contact in contacts)
            {
                var messages = await reader.GetPrivateMessagesAsync(contact.Uri);

                if (messages.Count == 0)
                {
                    Logger.Debug("Skipping {0} - no messages", contact.Name);
                    continue;
                }

                var html = GenerateHtml(contact, messages);
                var fileName = string.Format("{0}.html", FileNameSanitizer.Sanitize(contact.Name));
                var filePath = Path.Combine(outputDirectory, fileName);

                await Task.Run(() => File.WriteAllText(filePath, html));

                stats.AddContact(contact.Name, messages.Count);
                Logger.Info("Exported {0} messages for {1} to {2}", messages.Count, contact.Name, outputDirectory);
            }
        }

        private async Task ExportGroupMessagesAsync(
            IDatabaseReader reader,
            string outputDirectory,
            ExportStatistics stats)
        {
            var groupMessages = await reader.GetGroupMessagesAsync();
            foreach (var groupName in groupMessages.Keys)
            {
                var messages = groupMessages[groupName];
                
                var html = GenerateGroupHtml(groupName, messages);
                var fileName = string.Format("{0}.html", FileNameSanitizer.Sanitize(groupName));
                var filePath = Path.Combine(outputDirectory, fileName);
                await Task.Run(() => File.WriteAllText(filePath, html));
                stats.AddGroup(groupName, messages.Count);
                Logger.Info("Exported {0} group messages for {1} to {2}", messages.Count, groupName, outputDirectory);
            }
        }

        private string GenerateHtml(Contact contact, IReadOnlyList<ChatMessage> messages)
        {
            var sb = new StringBuilder();

            foreach (var msg in messages.OrderBy(m => m.Time))
            {
                var direction = msg.IsFromCurrentUser ? "sent" : "received";
                var timeStr = msg.Time.ToString("yyyy-MM-dd HH:mm:ss");

                sb.AppendFormat(@"            <div class=""message {0}"">", direction);
                sb.AppendLine();
                sb.AppendFormat(@"                <div class=""message-bubble"">{0}</div>", WebUtility.HtmlEncode(msg.Body));
                sb.AppendLine();
                sb.AppendFormat(@"                <div class=""message-time"">{0}</div>", timeStr);
                sb.AppendLine();
                sb.AppendLine(@"            </div>");
            }

            return _template
                .Replace("{{ContactName}}", WebUtility.HtmlEncode(contact.Name))
                .Replace("{{Messages}}", sb.ToString());
        }

        private string GenerateGroupHtml(string groupName, IReadOnlyList<ChatMessage> messages)
        {
            var sb = new StringBuilder();

            foreach (var msg in messages.OrderBy(m => m.Time))
            {
                var direction = msg.IsFromCurrentUser ? "sent" : "received";
                var timeStr = msg.Time.ToString("yyyy-MM-dd HH:mm:ss");

                sb.AppendFormat(@"            <div class=""message {0}"">", direction);
                sb.AppendLine();

                if (!msg.IsFromCurrentUser)
                {
                    sb.AppendFormat(@"                <div class=""message-sender"">{0}</div>", WebUtility.HtmlEncode(msg.SenderName));
                    sb.AppendLine();
                }  
                sb.AppendFormat(@"                <div class=""message-bubble"">{0}</div>", WebUtility.HtmlEncode(msg.Body));
                sb.AppendLine();
                sb.AppendFormat(@"                <div class=""message-time"">{0}</div>", timeStr);
                sb.AppendLine();
                sb.AppendLine(@"            </div>");
            }

            return _groupTemplate
                .Replace("{{GroupName}}", WebUtility.HtmlEncode(groupName))
                .Replace("{{Messages}}", sb.ToString());
        }

        private static string LoadTemplate(string fileName)
        {
            var templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", fileName);
            if (!File.Exists(templatePath))
                throw new FileNotFoundException(string.Format("Template file not found: {0}", templatePath), templatePath);

            return File.ReadAllText(templatePath);
        }

        public void Dispose()
        {
            LogManager.Shutdown();
        }
    }
}
