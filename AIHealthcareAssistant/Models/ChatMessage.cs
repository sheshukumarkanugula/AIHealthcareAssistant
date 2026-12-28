
namespace AIHealthcareAssistant.Models
{
    public class ChatMessage
    {
        public long MessageId { get; set; }

        public string ConversationId { get; set; } = string.Empty;

        public string Sender { get; set; } = string.Empty;

        public string MessageText { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        // Navigation property
        public Conversation? Conversation { get; set; }
    }
}
