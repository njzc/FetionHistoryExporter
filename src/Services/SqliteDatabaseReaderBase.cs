using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FetionHistoryExporter.Models;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Services
{
    public abstract class SqliteDatabaseReaderBase : IDatabaseReader
    {
        protected readonly SQLiteConnection Connection;
        protected string CurrentUserUri;

        protected SqliteDatabaseReaderBase(SQLiteConnection connection, string currentUserUri)
        {
            Connection = connection;
            CurrentUserUri = currentUserUri;
        }

        public abstract Task<IReadOnlyList<Contact>> GetContactsAsync();
        public abstract Task<IReadOnlyList<ChatMessage>> GetPrivateMessagesAsync(string peerUri);
        public abstract Task<IDictionary<string, IReadOnlyList<ChatMessage>>> GetGroupMessagesAsync();
        public abstract Task<IReadOnlyList<ChatMessage>> GetAllMessagesAsync();
        public abstract Contact GetCurrentUser();

        public async Task ExportAllTablesToCsvAsync(string outputDirectory)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ArgumentException("Output directory cannot be empty.", nameof(outputDirectory));

            Directory.CreateDirectory(outputDirectory);

            var tableNames = new List<string>();
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name";
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tableNames.Add(reader.GetString(0));
                    }
                }
            }

            foreach (var tableName in tableNames)
            {
                var csv = await GenerateTableCsvAsync(tableName);
                var fileName = string.Format("{0}.csv", FileNameSanitizer.Sanitize(tableName));
                var filePath = Path.Combine(outputDirectory, fileName);
                await Task.Run(() => File.WriteAllText(filePath, csv, Encoding.UTF8));
            }
        }

        private async Task<string> GenerateTableCsvAsync(string tableName)
        {
            var escapedTableName = tableName.Replace("\"", "\"\"");
            var sb = new StringBuilder();

            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = string.Format("SELECT * FROM \"{0}\"", escapedTableName);
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        if (i > 0)
                            sb.Append(',');

                        sb.Append(EscapeCsvValue(reader.GetName(i)));
                    }

                    sb.AppendLine();

                    while (await reader.ReadAsync())
                    {
                        for (var i = 0; i < reader.FieldCount; i++)
                        {
                            if (i > 0)
                                sb.Append(',');

                            var value = reader.IsDBNull(i) ? string.Empty : Convert.ToString(reader.GetValue(i));
                            sb.Append(EscapeCsvValue(value));
                        }

                        sb.AppendLine();
                    }
                }
            }

            return sb.ToString();
        }

        private static string EscapeCsvValue(string value)
        {
            if (value == null)
                return string.Empty;

            if (value.Contains("\"") || value.Contains(",") || value.Contains("\r") || value.Contains("\n"))
                return string.Format("\"{0}\"", value.Replace("\"", "\"\""));

            return value;
        }
    }
}
