using System;
using System.Data;
using System.Data.SQLite;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Services;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class DatabaseDecryptorTests : SqliteTestBase
    {
        [TestMethod]
        public void OpenConnection_WithEncryptedDatabase_ShouldReturnOpenConnection()
        {
            WithEncryptedDatabase(
                "CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT)",
                (tempDb, connection) =>
                {
                    var decryptor = new DatabaseDecryptor(tempDb, "testpassword");

                    using (var openedConnection = decryptor.OpenConnection())
                    {
                        openedConnection.Should().NotBeNull();
                        openedConnection.State.Should().Be(ConnectionState.Open);
                    }
                },
                "testpassword");
        }

        [TestMethod]
        public void OpenConnection_WhenCalledTwice_ShouldReturnANewOpenConnection()
        {
            WithEncryptedDatabase(
                "CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT)",
                (tempDb, connection) =>
                {
                    var decryptor = new DatabaseDecryptor(tempDb, "testpassword");

                    using (var firstConnection = decryptor.OpenConnection())
                    {
                        var secondConnection = decryptor.OpenConnection();

                        secondConnection.Should().NotBeSameAs(firstConnection);
                        secondConnection.State.Should().Be(ConnectionState.Open);

                        using (var cmd = secondConnection.CreateCommand())
                        {
                            cmd.CommandText = "SELECT COUNT(*) FROM Player";
                            cmd.ExecuteScalar().Should().NotBeNull();
                        }

                        secondConnection.Dispose();
                    }
                },
                "testpassword");
        }

        [TestMethod]
        public void OpenConnection_WithWrongPassword_QueryShouldFail()
        {
            WithEncryptedDatabase(
                "CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT)",
                (tempDb, connection) =>
                {
                    var decryptor = new DatabaseDecryptor(tempDb, "wrongpassword");

                    Action act = () =>
                    {
                        using (var conn = decryptor.OpenConnection())
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = "SELECT * FROM Player";
                            cmd.ExecuteScalar();
                        }
                    };

                    act.Should().Throw<SQLiteException>();
                },
                "correctpassword");
        }

        [TestMethod]
        public void Dispose_AfterOpenConnection_ShouldNotThrow()
        {
            WithEncryptedDatabase(
                "CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT)",
                (tempDb, connection) =>
                {
                    var decryptor = new DatabaseDecryptor(tempDb, "testpassword");
                    decryptor.OpenConnection();

                    Action act = () => decryptor.Dispose();

                    act.Should().NotThrow();
                },
                "testpassword");
        }
    }
}
