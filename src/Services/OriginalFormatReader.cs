using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Threading.Tasks;
using FetionHistoryExporter.Models;
using FetionHistoryExporter.Utils;

namespace FetionHistoryExporter.Services
{
    public class OriginalFormatReader : SqliteDatabaseReaderBase
    {
        private Contact _currentUser;

        public OriginalFormatReader(SQLiteConnection connection, string currentUserUri)
            : base(connection, currentUserUri)
        {
        }

        public override async Task<IReadOnlyList<Contact>> GetContactsAsync()
        {
            var contacts = new List<Contact>();
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = "SELECT Uri, Name, Type, FetionNum FROM Player";
                
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var contact = new Contact
                        {
                            Uri = reader.GetString(0),
                            Name = reader.GetString(1),
                            Type = reader.GetInt32(2),
                            FetionNum = reader.IsDBNull(3) ? null : reader.GetString(3)
                        };
                        contacts.Add(contact);
                        
                        if (contact.Uri == CurrentUserUri)
                            _currentUser = contact;
                    }
                }
            }
            
            return contacts;
        }

        public override async Task<IReadOnlyList<ChatMessage>> GetPrivateMessagesAsync(string peerUri)
        {
            var messages = new List<ChatMessage>();
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT 
                        mb.ID, mb.SenderUri, mb.SenderName, mb.Body, mb.Extend, mb.MessageType, mb.Time
                    FROM Message m
                    JOIN MessageBody mb ON m.MessageID = mb.ID
                    WHERE m.MessageID IN (SELECT MessageID FROM [Message] GROUP BY MessageID HAVING COUNT(*) = 1 )
                        AND (m.ReceiverUri = @peerUri OR mb.SenderUri = @peerUri)
                    ORDER BY mb.Time";
                cmd.Parameters.AddWithValue("@peerUri", peerUri);
                
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var message = new ChatMessage
                        {
                            Id = reader.GetString(0),
                            SenderUri = reader.GetString(1),
                            SenderName = reader.GetString(2),
                            Body = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Extend = reader.IsDBNull(4) ? null : reader.GetString(4),
                            MessageType = reader.GetInt32(5),
                            Time = reader.GetDateTime(6),
                            IsFromCurrentUser = reader.GetString(1) == CurrentUserUri,
                            Peer = peerUri
                        };
                        messages.Add(message);
                    }
                }
            }
            
            return messages;
        }

        public override async Task<IDictionary<string, IReadOnlyList<ChatMessage>>> GetGroupMessagesAsync()
        {
            var messages = new List<ChatMessage>();
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT 
                        m.MessageID, mb.SenderUri, mb.SenderName, mb.Body, mb.Time,
                        group_concat(
                            CASE WHEN m.ReceiverUri <> @currentUserUri THEN m.ReceiverName END,
                            '" + Constants.GroupNameSeparator + @"'
                        ) as GroupNames
                    FROM MessageBody mb 
                    INNER JOIN [Message] m ON mb.ID = m.MessageID
                    WHERE m.MessageID IN (
                        SELECT MessageID FROM [Message] GROUP BY MessageID HAVING COUNT(*) > 1
                    )
                    GROUP BY m.MessageID, mb.ID, mb.SenderUri, mb.SenderName, mb.Body, mb.Time
                    ORDER BY GroupNames, mb.Time";
                cmd.Parameters.AddWithValue("@currentUserUri", CurrentUserUri);

                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var groupName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5);

                        groupName = groupName.FormatGroupName();

                        var message = new ChatMessage
                        {
                            Id = reader.GetString(0),
                            SenderUri = reader.GetString(1),
                            SenderName = reader.GetString(2),
                            Body = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Time = reader.GetDateTime(4),
                            IsFromCurrentUser = reader.GetString(1) == CurrentUserUri,
                            Peer = groupName
                        };
                        messages.Add(message);
                    }
                }
            }

            return messages
                .GroupBy(m => m.Peer)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<ChatMessage>)g.OrderBy(m => m.Time).ToList());
        }

        public override async Task<IReadOnlyList<ChatMessage>> GetAllMessagesAsync()
        {
            var allMessages = new List<ChatMessage>();
            var contacts = await GetContactsAsync();
            
            foreach (var contact in contacts.Where(c => !c.IsCurrentUser))
            {
                var privateMessages = await GetPrivateMessagesAsync(contact.Uri);
                allMessages.AddRange(privateMessages);
            }
            
            return allMessages.OrderBy(m => m.Time).ToList();
        }

        public override Contact GetCurrentUser() => _currentUser;
    }
}
