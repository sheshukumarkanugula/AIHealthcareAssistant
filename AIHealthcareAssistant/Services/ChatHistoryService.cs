
using AIHealthcareAssistant.Data;
using AIHealthcareAssistant.Models;
using Microsoft.EntityFrameworkCore;

namespace AIHealthcareAssistant.Services
{
    public class ChatHistoryService
    {
        private readonly HealthcareDbContext _dbContext;

        public ChatHistoryService(HealthcareDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task CreateConversationAsync(
            string conversationId,
            string title,
            string userId)
        {
            var conversation = new Conversation
            {
                ConversationId = conversationId,
                Title = title,
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.Conversations.Add(conversation);
            await _dbContext.SaveChangesAsync();
        }

        public async Task SaveMessageAsync(
            string conversationId,
            string userId,
            string sender,
            string messageText)
        {
            var conversation = await _dbContext.Conversations
                .SingleOrDefaultAsync(c =>
                    c.ConversationId == conversationId &&
                    c.UserId == userId);

            if (conversation == null)
                throw new InvalidOperationException("Conversation not found.");

            var message = new ChatMessage
            {
                ConversationId = conversationId,
                Sender = sender,
                MessageText = messageText,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.ChatMessages.Add(message);

            if (sender.Equals("user", StringComparison.OrdinalIgnoreCase)
                && conversation.Title == "New Chat")
            {
                conversation.Title = messageText.Length > 50
                    ? messageText.Substring(0, 50) + "..."
                    : messageText;
            }

            conversation.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
        }

        public async Task<List<Conversation>> GetConversationsAsync(
            string userId)
        {
            return await _dbContext.Conversations
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();
        }

        public async Task<List<ChatMessage>> GetMessagesAsync(
            string conversationId,
            string userId)
        {
            var conversationExists = await _dbContext.Conversations
                .AnyAsync(c =>
                    c.ConversationId == conversationId &&
                    c.UserId == userId);

            if (!conversationExists)
                throw new InvalidOperationException("Conversation not found.");

            return await _dbContext.ChatMessages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
        }
    }
}
