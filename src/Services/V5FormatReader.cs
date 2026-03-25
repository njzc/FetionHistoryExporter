using FetionHistoryExporter.Models;
using FetionHistoryExporter.Utils;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FetionHistoryExporter.Services
{
    public class V5FormatReader : SqliteDatabaseReaderBase
    {
        private Contact _currentUser;
        private static readonly Regex SenderIdRegex = new Regex(@"^""(?<name>.+?)""<(?<uri>\d+)>$", RegexOptions.Compiled);

        public V5FormatReader(SQLiteConnection connection, string currentUserUri)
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
                    SELECT messageid, Peer, SenderID, ReceiverIDS, Status, Body, Extend, Time, MessageType, Date
                    FROM Message
                    WHERE messageid IN (
                        SELECT messageid FROM [Message] GROUP BY messageid HAVING COUNT(*) = 1
                    )
                    AND Peer = @peerUri
                    ORDER BY Time";
                cmd.Parameters.AddWithValue("@peerUri", peerUri);
                
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var senderId = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                        var match = SenderIdRegex.Match(senderId);
                        if (match.Success)
                        {
                            var message = new ChatMessage
                            {
                                Id = reader.GetString(0),
                                SenderUri = match.Groups["uri"].Value,
                                SenderName =  match.Groups["name"].Value,
                                Body = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                Extend = reader.IsDBNull(6) ? null : reader.GetString(6),
                                MessageType = reader.GetInt32(8),
                                Time = reader.IsDBNull(7) ? DateTime.MinValue : reader.GetDateTime(7),
                                IsFromCurrentUser = IsFromCurrentUser(senderId),
                                Peer = reader.GetString(1)
                            };
                            messages.Add(message);
                        }
                        
                    }
                }
            }
            
            return messages;
        }

        public override async Task<IDictionary<string, IReadOnlyList<ChatMessage>>> GetGroupMessagesAsync()
        {
            var messages = new List<ChatMessage>();

            // from Message table
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT messageid, SenderID, ReceiverIDS, Body, Time, Peer
                    FROM Message
                    WHERE messageid IN (
                        SELECT messageid FROM [Message] GROUP BY messageid HAVING COUNT(*) > 1
                    )
                    GROUP BY messageid, SenderID, ReceiverIDS, Body, Time
                    ORDER BY Peer, Time";

                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var senderId = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                        var match = SenderIdRegex.Match(senderId);
                        if (match.Success)
                        {
                            var senderName = match.Groups["name"].Value;
                            var senderUri = match.Groups["uri"].Value;

                            var receiverIds = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                            var pattern = "\"(.*?)\"<(\\d+)>";
                            var names = Regex.Matches(receiverIds, pattern);

                            string groupName = string.Join(Constants.GroupNameSeparator.ToString(), names.Cast<Match>().Where(m => m.Groups[2].Value != CurrentUserUri).Select(m => m.Groups[1].Value));

                            if (senderUri != CurrentUserUri)
                            {
                                groupName = senderName + Constants.GroupNameSeparator + groupName;
                            }

                            groupName = groupName.FormatGroupName();

                            var message = new ChatMessage
                            {
                                Id = reader.GetString(0),
                                SenderUri = senderUri,
                                SenderName = senderName,
                                Body = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                Time = reader.IsDBNull(4) ? DateTime.MinValue : reader.GetDateTime(4),
                                IsFromCurrentUser = senderUri == CurrentUserUri,
                                Peer = groupName
                            };
                            messages.Add(message);
                        }

                    }
                }
            }

            // from GroupMessage table
            using (var cmd = Connection.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT messageid, SenderUri, SenderName, ReceiverUri, ReceiverName, Body, Time
                    FROM GroupMessage
                    ORDER BY ReceiverUri, Time";
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var senderUri = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                        var message = new ChatMessage
                        {
                            Id = reader.GetString(0),
                            SenderUri = senderUri,
                            SenderName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                            Body = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                            Time = reader.IsDBNull(6) ? DateTime.MinValue : reader.GetDateTime(6),
                            IsFromCurrentUser = senderUri == CurrentUserUri,
                            Peer = reader.IsDBNull(4) ? string.Empty : reader.GetString(4)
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

        private bool IsFromCurrentUser(string senderId)
        {
            if (_currentUser == null) return false;
            
            var match = SenderIdRegex.Match(senderId);
            if (match.Success)
            {
                return match.Groups["uri"].Value == _currentUser.Uri;
            }
            
            return senderId.Contains(_currentUser.Uri) || senderId.Contains(_currentUser.Name);
        }
    }
}
