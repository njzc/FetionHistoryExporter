using System;

namespace FetionHistoryExporter.Models
{
    public class ChatMessage
    {
        public string Id { get; set; }
        public string SenderUri { get; set; }
        public string SenderName { get; set; }
        public string Body { get; set; }
        public string Extend { get; set; }
        public int MessageType { get; set; }
        public DateTime Time { get; set; }
        public bool IsFromCurrentUser { get; set; }
        public string Peer { get; set; }

        public ChatMessage()
        {
            Id = string.Empty;
            SenderUri = string.Empty;
            SenderName = string.Empty;
            Body = string.Empty;
        }

        public ChatMessage(string id, string senderUri, string senderName, string body, 
            string extend, int messageType, DateTime time, bool isFromCurrentUser, string peer)
        {
            Id = id;
            SenderUri = senderUri;
            SenderName = senderName;
            Body = body;
            Extend = extend;
            MessageType = messageType;
            Time = time;
            IsFromCurrentUser = isFromCurrentUser;
            Peer = peer;
        }
    }
}
