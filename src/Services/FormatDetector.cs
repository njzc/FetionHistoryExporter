using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace FetionHistoryExporter.Services
{
    public enum DatabaseFormat
    {
        Unknown,
        Original,
        V5
    }

    public class FormatDetector
    {
        private readonly string _databasePath;
        private readonly string _password;

        public FormatDetector(string databasePath, string password)
        {
            _databasePath = databasePath;
            _password = password;
        }

        public DatabaseFormat DetectFormat()
        {
            SQLiteConnection connection = null;
            try
            {
                var decryptor = new DatabaseDecryptor(_databasePath, _password);
                connection = decryptor.OpenConnection();
                
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name";
                    
                    using (var reader = cmd.ExecuteReader())
                    {
                        var tables = new HashSet<string>();
                        while (reader.Read())
                        {
                            tables.Add(reader.GetString(0).ToLowerInvariant());
                        }

                        if (tables.Contains("messagebody"))
                        {
                            return DatabaseFormat.Original;
                        }

                        if (tables.Contains("player") && tables.Contains("message"))
                        {
                            using (var msgCmd = connection.CreateCommand())
                            {
                                msgCmd.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name='Message'";
                                using (var msgReader = msgCmd.ExecuteReader())
                                {
                                    if (msgReader.Read())
                                    {
                                        var createSql = msgReader.IsDBNull(0) ? "" : msgReader.GetString(0).ToLowerInvariant();
                                        if (createSql.Contains("peer") && createSql.Contains("senderid"))
                                        {
                                            return DatabaseFormat.V5;
                                        }
                                    }
                                }
                            }
                        }

                        throw new InvalidOperationException($"Unsupported database format. Found tables: {string.Join(", ", tables)}");
                    }
                }
            }
            catch (SQLiteException ex) when (ex.ErrorCode == 26 || ex.Message.Contains("not a database"))
            {
                throw new InvalidOperationException("Invalid database file or incorrect password", ex);
            }
            finally
            {
                connection?.Close();
                connection?.Dispose();
            }
        }
    }
}
