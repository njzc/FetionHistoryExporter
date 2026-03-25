using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Services;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class V5FormatReaderTests : SqliteTestBase
    {
        [TestMethod]
        public async Task GetContactsAsync_ShouldLoadContacts_AndSetCurrentUser()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (messageid TEXT PRIMARY KEY, Peer TEXT, SenderID TEXT, ReceiverIDS TEXT, Status INTEGER, Body TEXT, Extend TEXT, Time TEXT, MessageType INTEGER, Date TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('12345', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('67890', 'Alice', 0, '10001');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new V5FormatReader(connection, "12345");

                    var contacts = await reader.GetContactsAsync();

                    contacts.Should().HaveCount(2);
                    reader.GetCurrentUser().Should().NotBeNull();
                    reader.GetCurrentUser().Uri.Should().Be("12345");
                    contacts.Select(c => c.Name).Should().Contain(new[] { "Current User", "Alice" });
                });
        }

        [TestMethod]
        public async Task GetPrivateMessagesAsync_ShouldParseSenderId_AndMarkCurrentUserMessages()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (messageid TEXT PRIMARY KEY, Peer TEXT, SenderID TEXT, ReceiverIDS TEXT, Status INTEGER, Body TEXT, Extend TEXT, Time TEXT, MessageType INTEGER, Date TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('12345', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('67890', 'Alice', 0, '10001');

                    INSERT INTO Message (messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date)
                    VALUES ('m1', '67890', '""Current User""<12345>', '67890', 0, 'sent message', NULL, '2024-01-01 10:00:00', 1, '2024-01-01');

                    INSERT INTO Message (messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date)
                    VALUES ('m2', '67890', '""Alice""<67890>', '12345', 0, 'received message', NULL, '2024-01-01 11:00:00', 1, '2024-01-01');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new V5FormatReader(connection, "12345");
                    await reader.GetContactsAsync();

                    var messages = await reader.GetPrivateMessagesAsync("67890");

                    messages.Should().HaveCount(2);
                    messages[0].SenderName.Should().Be("Current User");
                    messages[0].SenderUri.Should().Be("12345");
                    messages[0].IsFromCurrentUser.Should().BeTrue();
                    messages[1].SenderName.Should().Be("Alice");
                    messages[1].SenderUri.Should().Be("67890");
                    messages[1].IsFromCurrentUser.Should().BeFalse();
                });
        }

        [TestMethod]
        public async Task GetGroupMessagesAsync_ShouldGroupMessagesByPeerWithSortedNames()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (messageid TEXT, Peer TEXT, SenderID TEXT, ReceiverIDS TEXT, Status INTEGER, Body TEXT, Extend TEXT, Time TEXT, MessageType INTEGER, Date TEXT);
                    CREATE TABLE GroupMessage (messageid TEXT, SenderUri TEXT, SenderName TEXT, ReceiverUri TEXT, ReceiverName TEXT, Body TEXT, Time TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('12345', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('67890', 'Alice', 0, '10001');

                    INSERT INTO Message (messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date)
                    VALUES ('g1', 'Group Chat', '""Alice""<67890>', '""Current User""<12345>,""Bob""<99999>', 0, 'group message', NULL, '2024-01-01 10:00:00', 1, '2024-01-01');

                    INSERT INTO Message (messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date)
                    VALUES ('g1', 'Group Chat', '""Alice""<67890>', '""Current User""<12345>,""Bob""<99999>', 0, 'group message', NULL, '2024-01-01 10:00:00', 1, '2024-01-01');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new V5FormatReader(connection, "12345");
                    await reader.GetContactsAsync();

                    var groupMessages = await reader.GetGroupMessagesAsync();

                    groupMessages.Should().NotBeNull();
                    groupMessages.Keys.Should().Contain("Alice,Bob");
                });
        }
    }
}
