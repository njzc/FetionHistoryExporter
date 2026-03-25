using System;
using System.IO;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Services;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class FormatDetectorTests : SqliteTestBase
    {
        [TestMethod]
        public void DetectFormat_WithOriginalFormatDatabase_ShouldReturnOriginal()
        {
            WithEncryptedDatabase(
                @"
                CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                CREATE TABLE Message (MessageID TEXT PRIMARY KEY, ReceiverUri TEXT);
                CREATE TABLE MessageBody (ID TEXT PRIMARY KEY, SenderUri TEXT, SenderName TEXT, Body TEXT, Extend TEXT, MessageType INTEGER, Time TEXT);
                ",
                (tempDb, connection) =>
                {
                    var detector = new FormatDetector(tempDb, "test123");

                    var format = detector.DetectFormat();

                    format.Should().Be(DatabaseFormat.Original);
                });
        }

        [TestMethod]
        public void DetectFormat_WithV5FormatDatabase_ShouldReturnV5()
        {
            WithEncryptedDatabase(
                @"
                CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                CREATE TABLE Message (messageid TEXT PRIMARY KEY, Peer TEXT, SenderID TEXT, ReceiverIDS TEXT, Status INTEGER, Body TEXT, Extend TEXT, Time TEXT, MessageType INTEGER, Date TEXT);
                ",
                (tempDb, connection) =>
                {
                    var detector = new FormatDetector(tempDb, "test123");

                    var format = detector.DetectFormat();

                    format.Should().Be(DatabaseFormat.V5);
                });
        }

        [TestMethod]
        public void DetectFormat_WithUnknownFormat_ShouldThrowInvalidOperationException()
        {
            WithEncryptedDatabase(
                @"
                CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                CREATE TABLE UnknownTable (ID TEXT PRIMARY KEY);
                ",
                (tempDb, connection) =>
                {
                    var detector = new FormatDetector(tempDb, "test123");

                    Action act = () => detector.DetectFormat();

                    act.Should().Throw<InvalidOperationException>()
                        .WithMessage("*Unsupported database format*");
                });
        }

        [TestMethod]
        public void DetectFormat_WithInvalidDatabase_ShouldThrowInvalidOperationException()
        {
            var tempDb = Path.Combine(Path.GetTempPath(), string.Format("test_{0}.db", Guid.NewGuid()));

            try
            {
                File.WriteAllText(tempDb, "not a database");
                var detector = new FormatDetector(tempDb, "test123");

                Action act = () => detector.DetectFormat();

                act.Should().Throw<InvalidOperationException>()
                    .WithMessage("Invalid database file or incorrect password");
            }
            finally
            {
                DeleteIfExists(tempDb);
            }
        }

        [TestMethod]
        public void DetectFormat_WithWrongPassword_ShouldThrowInvalidOperationException()
        {
            WithEncryptedDatabase(
                @"
                CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                CREATE TABLE MessageBody (ID TEXT PRIMARY KEY, SenderUri TEXT, SenderName TEXT, Body TEXT, Extend TEXT, MessageType INTEGER, Time TEXT);
                ",
                (tempDb, connection) =>
                {
                    var detector = new FormatDetector(tempDb, "wrong-password");

                    Action act = () => detector.DetectFormat();

                    act.Should().Throw<InvalidOperationException>()
                        .WithMessage("Invalid database file or incorrect password");
                });
        }
    }
}
