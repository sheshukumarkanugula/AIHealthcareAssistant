
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using AIHealthcareAssistant.Services;

namespace AIHealthcareAssistant.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AIController : ControllerBase
    {
        private readonly GeminiService _geminiService;
        private readonly ChatHistoryService _chatHistoryService;

        public AIController(
            GeminiService geminiService,
            ChatHistoryService chatHistoryService)
        {
            _geminiService = geminiService;
            _chatHistoryService = chatHistoryService;
        }

        // Get the currently authenticated user's ID
        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // 1. Create a new conversation
        [HttpPost("Conversations")]
        public async Task<IActionResult> CreateConversation(
            [FromBody] CreateConversationRequest request)
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (request == null ||
                string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Conversation title cannot be empty.");
            }

            var conversationId = Guid.NewGuid().ToString();

            var title = request.Title.Trim();

            if (title.Length > 200)
            {
                title = title.Substring(0, 200);
            }

            await _chatHistoryService.CreateConversationAsync(
                conversationId,
                title,
                userId
            );

            return Ok(new
            {
                ConversationId = conversationId,
                Title = title
            });
        }

        // 2. Ask AI and save conversation in SQL Server
        [HttpPost("Ask")]
        public async Task<IActionResult> Ask(
            [FromBody] ChatRequest request)
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (request == null ||
                string.IsNullOrWhiteSpace(request.Question))
            {
                return BadRequest("Question cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(request.ConversationId))
            {
                return BadRequest("ConversationId is required.");
            }

            // Get only conversations belonging to this user
            var conversations =
                await _chatHistoryService.GetConversationsAsync(userId);

            var conversationExists = conversations.Any(c =>
                c.ConversationId == request.ConversationId);

            if (!conversationExists)
            {
                return NotFound(
                    "Conversation not found. Create a new conversation first."
                );
            }

            // Load previous messages belonging to this conversation
            var previousMessages =
                await _chatHistoryService.GetMessagesAsync(
                    request.ConversationId,
                    userId
                );

            // Convert database messages into Gemini chat history
            var history = new List<ChatTurn>();

            string? pendingQuestion = null;

            foreach (var message in previousMessages)
            {
                if (message.Sender.Equals(
                    "user",
                    StringComparison.OrdinalIgnoreCase))
                {
                    pendingQuestion = message.MessageText;
                }
                else if (
                    message.Sender.Equals(
                        "bot",
                        StringComparison.OrdinalIgnoreCase)
                    && pendingQuestion != null)
                {
                    history.Add(new ChatTurn
                    {
                        Question = pendingQuestion,
                        Answer = message.MessageText
                    });

                    pendingQuestion = null;
                }
            }

            // Save user question with ownership validation
            await _chatHistoryService.SaveMessageAsync(
                request.ConversationId,
                userId,
                "user",
                request.Question
            );

            // Get response from Gemini
            var answer = await _geminiService.AskGemini(
                request.Question,
                history
            );

            // Save AI response
            await _chatHistoryService.SaveMessageAsync(
                request.ConversationId,
                userId,
                "bot",
                answer
            );

            return Ok(new
            {
                ConversationId = request.ConversationId,
                Question = request.Question,
                Answer = answer
            });
        }

        // 3. Get conversations belonging to the logged-in user
        [HttpGet("Conversations")]
        public async Task<IActionResult> GetConversations()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var conversations =
                await _chatHistoryService.GetConversationsAsync(userId);

            return Ok(conversations.Select(c => new
            {
                ConversationId = c.ConversationId,
                Title = c.Title,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }));
        }

        // 4. Get messages for a particular conversation
        [HttpGet("Conversations/{id}/Messages")]
        public async Task<IActionResult> GetMessages(string id)
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var conversations =
                await _chatHistoryService.GetConversationsAsync(userId);

            var conversationExists = conversations.Any(c =>
                c.ConversationId == id);

            if (!conversationExists)
            {
                return NotFound("Conversation not found.");
            }

            var messages =
                await _chatHistoryService.GetMessagesAsync(id, userId);

            return Ok(messages.Select(m => new
            {
                MessageId = m.MessageId,
                ConversationId = m.ConversationId,
                Sender = m.Sender,
                Text = m.MessageText,
                CreatedAt = m.CreatedAt
            }));
        }
    }

    // Request model for creating a conversation
    public class CreateConversationRequest
    {
        public string Title { get; set; } = string.Empty;
    }

    // Request model for asking AI questions
    public class ChatRequest
    {
        public string ConversationId { get; set; } = string.Empty;

        public string Question { get; set; } = string.Empty;
    }
}
