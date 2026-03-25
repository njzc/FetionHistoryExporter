using System;

namespace FetionHistoryExporter.Models
{
    public class Contact
    {
        public string Uri { get; set; }
        public string Name { get; set; }
        public int Type { get; set; }
        public string FetionNum { get; set; }

        public bool IsCurrentUser => Type == 1 // Original user type for current user
            || Type == 62; // V5 format user type for current user

        public Contact()
        {
            Uri = string.Empty;
            Name = string.Empty;
        }

        public Contact(string uri, string name, int type, string fetionNum)
        {
            Uri = uri;
            Name = name;
            Type = type;
            FetionNum = fetionNum;
        }
    }
}
