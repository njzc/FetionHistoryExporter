using System;
using System.Data.SQLite;

namespace FetionHistoryExporter.Services
{
    public class DatabaseDecryptor : IDisposable
    {
        private readonly string _connectionString;
        private SQLiteConnection _connection;

        public DatabaseDecryptor(string databasePath, string password)
        {
            var builder = new SQLiteConnectionStringBuilder
            {
                DataSource = databasePath,
                Password = password
            };
            _connectionString = builder.ToString();
        }

        public SQLiteConnection OpenConnection()
        {
            if (_connection != null)
            {
                _connection.Dispose();
            }
            _connection = new SQLiteConnection(_connectionString);
            _connection.Open();
            return _connection;
        }

        public void Dispose()
        {
            _connection?.Dispose();
        }
    }
}
