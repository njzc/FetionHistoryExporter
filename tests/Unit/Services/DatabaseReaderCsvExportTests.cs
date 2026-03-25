using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Services;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class DatabaseReaderCsvExportTests : SqliteTestBase
    {
        [TestMethod]
        public async Task OriginalFormatReader_ExportAllTablesToCsvAsync_ShouldExportAllTables()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE ExtraTable (Id INTEGER, TextValue TEXT);
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('u1', 'Alice', 0, '10001');
                    INSERT INTO ExtraTable (Id, TextValue) VALUES (1, 'hello,world');
                ",
                async (tempDb, connection) =>
                {
                    var outputDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
                    try
                    {
                        var reader = new OriginalFormatReader(connection, "u1");

                        await reader.ExportAllTablesToCsvAsync(outputDirectory);

                        var playerCsv = Path.Combine(outputDirectory, "Player.csv");
                        var extraCsv = Path.Combine(outputDirectory, "ExtraTable.csv");

                        File.Exists(playerCsv).Should().BeTrue();
                        File.Exists(extraCsv).Should().BeTrue();
                        File.ReadAllText(playerCsv, Encoding.UTF8).Should().Contain("Uri,Name,Type,FetionNum").And.Contain("u1,Alice,0,10001");
                        File.ReadAllText(extraCsv, Encoding.UTF8).Should().Contain("Id,TextValue").And.Contain("\"hello,world\"");
                    }
                    finally
                    {
                        if (Directory.Exists(outputDirectory))
                            Directory.Delete(outputDirectory, true);
                    }
                });
        }

        [TestMethod]
        public async Task V5FormatReader_ExportAllTablesToCsvAsync_ShouldExportAllTables()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (messageid TEXT PRIMARY KEY, Peer TEXT, SenderID TEXT, ReceiverIDS TEXT, Status INTEGER, Body TEXT, Extend TEXT, Time TEXT, MessageType INTEGER, Date TEXT);
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('12345', 'Current User', 1, '10000');
                    INSERT INTO Message (messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date)
                    VALUES ('m1', '67890', 'Current User<12345>', '67890', 0, 'hello', NULL, '2024-01-01 10:00:00', 1, '2024-01-01');
                ",
                async (tempDb, connection) =>
                {
                    var outputDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
                    try
                    {
                        var reader = new V5FormatReader(connection, "12345");

                        await reader.ExportAllTablesToCsvAsync(outputDirectory);

                        var playerCsv = Path.Combine(outputDirectory, "Player.csv");
                        var messageCsv = Path.Combine(outputDirectory, "Message.csv");

                        File.Exists(playerCsv).Should().BeTrue();
                        File.Exists(messageCsv).Should().BeTrue();
                        File.ReadAllText(messageCsv, Encoding.UTF8).Should().Contain("messageid,Peer,SenderID").And.Contain("m1,67890,Current User<12345>");
                    }
                    finally
                    {
                        if (Directory.Exists(outputDirectory))
                            Directory.Delete(outputDirectory, true);
                    }
                });
        }

        [TestMethod]
        public async Task ExportAllTablesToCsvAsync_WithEmptyOutputDirectory_ShouldThrowArgumentException()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                ",
                async (tempDb, connection) =>
                {
                    var reader = new OriginalFormatReader(connection, "me");

                    Func<Task> act = async () => await reader.ExportAllTablesToCsvAsync(" ");

                    await act.Should().ThrowAsync<ArgumentException>();
                });
        }
    }
}
