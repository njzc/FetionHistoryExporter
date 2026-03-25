using System.Collections.Generic;

namespace FetionHistoryExporter.Models
{
    public class ExportStatistics
    {
        public int TotalContacts { get; set; }
        public int TotalMessages { get; set; }
        public int TotalGroups { get; set; }
        public Dictionary<string, int> PerContactCount { get; set; }

        public ExportStatistics()
        {
            PerContactCount = new Dictionary<string, int>();
        }

        public void AddContact(string contactName, int messageCount)
        {
            TotalContacts++;
            TotalMessages += messageCount;
            PerContactCount[contactName] = messageCount;
        }

        public void AddGroup(string groupName, int messageCount)
        {
            TotalGroups++;
            TotalMessages += messageCount;
            PerContactCount[groupName] = messageCount;
        }
    }
}
