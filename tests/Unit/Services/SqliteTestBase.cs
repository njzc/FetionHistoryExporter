using System;
using System.Data.SQLite;
using System.IO;
using System.Threading.Tasks;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    public abstract class SqliteTestBase
    {
        protected static void WithEncryptedDatabase(string schemaSql, Action<string, SQLiteConnection> testAction, string password = "test123")
        {
            var tempDb = Path.Combine(Path.GetTempPath(), string.Format("test_{0}.db", Guid.NewGuid()));

            using (var connection = new SQLiteConnection(string.Format("Data Source={0};Password={1}", tempDb, password)))
            {
                try
                {
                    connection.Open();
                    ExecuteNonQuery(connection, schemaSql);
                    testAction(tempDb, connection);
                }
                finally
                {
                    connection.Close();
                    DeleteIfExists(tempDb);
                }
            }
        }

        protected static async Task WithEncryptedDatabaseAsync(string schemaSql, Func<string, SQLiteConnection, Task> testAction, string password = "test123")
        {
            var tempDb = Path.Combine(Path.GetTempPath(), string.Format("test_{0}.db", Guid.NewGuid()));

            using (var connection = new SQLiteConnection(string.Format("Data Source={0};Password={1}", tempDb, password)))
            {
                try
                {
                    await connection.OpenAsync();
                    await ExecuteNonQueryAsync(connection, schemaSql);
                    await testAction(tempDb, connection);
                }
                finally
                {
                    connection.Close();
                    DeleteIfExists(tempDb);
                }
            }
        }

        protected static void ExecuteNonQuery(SQLiteConnection connection, string sql)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        protected static async Task ExecuteNonQueryAsync(SQLiteConnection connection, string sql)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync();
            }
        }

        protected static void DeleteIfExists(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
