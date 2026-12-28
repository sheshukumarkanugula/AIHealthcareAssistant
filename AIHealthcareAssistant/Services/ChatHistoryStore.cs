
using System.Collections.Concurrent;

namespace AIHealthcareAssistant.Services
{
    public class ChatHistoryStore
    {
        private readonly ConcurrentDictionary<string, List<ChatTurn>> _history = new();

        public List<ChatTurn> GetHistory(string conversationId)
        {
            return _history.TryGetValue(conversationId, out var history)
                ? history.ToList()
                : new List<ChatTurn>();
        }

        public void AddExchange(
            string conversationId,
            string question,
            string answer)
        {
            var history = _history.GetOrAdd(
                conversationId,
                _ => new List<ChatTurn>());

            lock (history)
            {
                history.Add(new ChatTurn
                {
                    Question = question,
                    Answer = answer
                });
            }
        }
    }

    public class ChatTurn
    {
        public string Question { get; set; } = string.Empty;

        public string Answer { get; set; } = string.Empty;
    }
}
