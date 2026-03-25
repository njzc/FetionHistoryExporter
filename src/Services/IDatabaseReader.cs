using System.Collections.Generic;
using System.Threading.Tasks;
using FetionHistoryExporter.Models;

namespace FetionHistoryExporter.Services
{
    public interface IDatabaseReader
    {
        Task<IReadOnlyList<Contact>> GetContactsAsync();
        Task<IReadOnlyList<ChatMessage>> GetPrivateMessagesAsync(string peerUri);
        Task<IDictionary<string, IReadOnlyList<ChatMessage>>> GetGroupMessagesAsync();
        Task<IReadOnlyList<ChatMessage>> GetAllMessagesAsync();
        Task ExportAllTablesToCsvAsync(string outputDirectory);
        Contact GetCurrentUser();
    }
}
