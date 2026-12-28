
namespace AIHealthcareAssistant.Models
{
    public class Conversation
    {
        public string ConversationId { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        // ID of the user who owns this conversation
        public string UserId { get; set; } = string.Empty;

        // One conversation can have multiple messages
        public ICollection<ChatMessage> Messages { get; set; }
            = new List<ChatMessage>();
    }
}
