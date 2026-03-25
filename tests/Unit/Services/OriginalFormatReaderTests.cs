using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FetionHistoryExporter.Services;

namespace FetionHistoryExporter.Tests.Unit.Services
{
    [TestClass]
    public class OriginalFormatReaderTests : SqliteTestBase
    {
        [TestMethod]
        public async Task GetContactsAsync_ShouldLoadContacts_AndSetCurrentUser()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (MessageID TEXT, ReceiverUri TEXT, ReceiverName TEXT);
                    CREATE TABLE MessageBody (ID TEXT PRIMARY KEY, SenderUri TEXT, SenderName TEXT, Body TEXT, Extend TEXT, MessageType INTEGER, Time TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('me', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('alice', 'Alice', 0, '10001');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new OriginalFormatReader(connection, "me");

                    var contacts = await reader.GetContactsAsync();

                    contacts.Should().HaveCount(2);
                    reader.GetCurrentUser().Should().NotBeNull();
                    reader.GetCurrentUser().Uri.Should().Be("me");
                    contacts.Select(c => c.Name).Should().Contain(new[] { "Current User", "Alice" });
                });
        }

        [TestMethod]
        public async Task GetPrivateMessagesAsync_ShouldReturnOrderedMessages_AndMarkCurrentUserMessages()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (MessageID TEXT, ReceiverUri TEXT, ReceiverName TEXT);
                    CREATE TABLE MessageBody (ID TEXT PRIMARY KEY, SenderUri TEXT, SenderName TEXT, Body TEXT, Extend TEXT, MessageType INTEGER, Time TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('me', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('alice', 'Alice', 0, '10001');

                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('m1', 'alice', 'Alice');
                    INSERT INTO MessageBody (ID, SenderUri, SenderName, Body, Extend, MessageType, Time) VALUES ('m1', 'me', 'Current User', 'sent message', NULL, 1, '2024-01-01 10:00:00');

                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('m2', 'me', 'Current User');
                    INSERT INTO MessageBody (ID, SenderUri, SenderName, Body, Extend, MessageType, Time) VALUES ('m2', 'alice', 'Alice', 'received message', NULL, 1, '2024-01-01 11:00:00');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new OriginalFormatReader(connection, "me");
                    await reader.GetContactsAsync();

                    var messages = await reader.GetPrivateMessagesAsync("alice");

                    messages.Should().HaveCount(2);
                    messages[0].Body.Should().Be("sent message");
                    messages[0].IsFromCurrentUser.Should().BeTrue();
                    messages[1].Body.Should().Be("received message");
                    messages[1].IsFromCurrentUser.Should().BeFalse();
                });
        }

        [TestMethod]
        public async Task GetGroupMessagesAsync_ShouldGroupMessagesByGeneratedGroupName()
        {
            await WithEncryptedDatabaseAsync(
                @"
                    CREATE TABLE Player (Uri TEXT PRIMARY KEY, Name TEXT, Type INTEGER, FetionNum TEXT);
                    CREATE TABLE Message (MessageID TEXT, ReceiverUri TEXT, ReceiverName TEXT);
                    CREATE TABLE MessageBody (ID TEXT PRIMARY KEY, SenderUri TEXT, SenderName TEXT, Body TEXT, Extend TEXT, MessageType INTEGER, Time TEXT);

                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('me', 'Current User', 1, '10000');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('alice', 'Alice', 0, '10001');
                    INSERT INTO Player (Uri, Name, Type, FetionNum) VALUES ('bob', 'Bob', 0, '10002');

                    INSERT INTO MessageBody (ID, SenderUri, SenderName, Body, Extend, MessageType, Time) VALUES ('g1', 'alice', 'Alice', 'first group message', NULL, 1, '2024-01-01 10:00:00');
                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('g1', 'alice', 'Alice');
                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('g1', 'bob', 'Bob');

                    INSERT INTO MessageBody (ID, SenderUri, SenderName, Body, Extend, MessageType, Time) VALUES ('g2', 'me', 'Current User', 'second group message', NULL, 1, '2024-01-01 11:00:00');
                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('g2', 'alice', 'Alice');
                    INSERT INTO Message (MessageID, ReceiverUri, ReceiverName) VALUES ('g2', 'bob', 'Bob');
                ",
                async (tempDb, connection) =>
                {
                    var reader = new OriginalFormatReader(connection, "me");
                    await reader.GetContactsAsync();

                    var groupMessages = await reader.GetGroupMessagesAsync();

                    groupMessages.Should().HaveCount(1);
                    groupMessages.Keys.Single().Should().Be("Alice,Bob");
                    groupMessages["Alice,Bob"].Should().HaveCount(2);
                    groupMessages["Alice,Bob"][0].Body.Should().Be("first group message");
                    groupMessages["Alice,Bob"][0].IsFromCurrentUser.Should().BeFalse();
                    groupMessages["Alice,Bob"][1].Body.Should().Be("second group message");
                    groupMessages["Alice,Bob"][1].IsFromCurrentUser.Should().BeTrue();
                });
        }
    }
}
