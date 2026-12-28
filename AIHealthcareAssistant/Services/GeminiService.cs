
using System.Net.Http.Json;
using System.Text.Json;

namespace AIHealthcareAssistant.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly HealthcareTools _healthcareTools;

        public GeminiService(
            HttpClient httpClient,
            IConfiguration configuration,
            HealthcareTools healthcareTools)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _healthcareTools = healthcareTools;
        }

        public async Task<string> AskGemini(
            string question,
            List<ChatTurn> history)
        {
            var apiKey = _configuration["Gemini:ApiKey"]
                ?? throw new Exception("Gemini API key not found");

            var url =
                "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

            var systemPrompt = """
                You are an AI Healthcare Insurance Assistant.

                Your responsibilities:
                1. Explain health insurance concepts.
                2. Explain premiums, deductibles and copayments.
                3. Help users understand insurance claims.
                4. Use simple and clear English.
                5. Never invent member or policy information.
                6. Use GetMemberCoverage for actual member coverage.
                7. Use GetClaimStatus for a specific claim ID or claim status.
                8. Use GetMemberClaims to retrieve all claims for a member.
                9. Explain the results returned by the tools.
                10. Never guess claim or coverage information.
                11. Respond in one concise plain-text paragraph.
                    Do not use Markdown, bullet lists or line breaks.

                Always use the appropriate function when actual
                member coverage or claim information is requested.

                Always use Indian Rupees (₹) for all monetary amounts.
                Never use dollars ($) unless the user explicitly asks for USD.

                For requests to list, show, or retrieve claims belonging
                to a member, use GetMemberClaims.
                For requests about one specific claim ID, use GetClaimStatus.
                """;

            // STEP 1: Prepare conversation history

            var conversationContents = new List<object>();

            foreach (var turn in history)
            {
                conversationContents.Add(new
                {
                    role = "user",
                    parts = new[]
                    {
                        new { text = turn.Question }
                    }
                });

                conversationContents.Add(new
                {
                    role = "model",
                    parts = new[]
                    {
                        new { text = turn.Answer }
                    }
                });
            }

            // Add current question

            conversationContents.Add(new
            {
                role = "user",
                parts = new[]
                {
                    new { text = question }
                }
            });

            // STEP 2: Declare healthcare functions

            var tools = new[]
            {
                new
                {
                    function_declarations = new object[]
                    {
                        new
                        {
                            name = "GetMemberCoverage",

                            description =
                                "Gets health insurance coverage details for a member using member ID.",

                            parameters = new
                            {
                                type = "OBJECT",

                                properties = new
                                {
                                    memberId = new
                                    {
                                        type = "INTEGER",
                                        description = "The member ID"
                                    }
                                },

                                required = new[] { "memberId" }
                            }
                        },

                        new
                        {
                            name = "GetClaimStatus",

                            description =
                                "Gets actual insurance claim details and status using a specific claim ID.",

                            parameters = new
                            {
                                type = "OBJECT",

                                properties = new
                                {
                                    claimId = new
                                    {
                                        type = "INTEGER",
                                        description = "The claim ID"
                                    }
                                },

                                required = new[] { "claimId" }
                            }
                        },

                        new
                        {
                            name = "GetMemberClaims",

                            description =
                                "Gets all insurance claims belonging to a member using member ID.",

                            parameters = new
                            {
                                type = "OBJECT",

                                properties = new
                                {
                                    memberId = new
                                    {
                                        type = "INTEGER",
                                        description = "The member ID"
                                    }
                                },

                                required = new[] { "memberId" }
                            }
                        }
                    }
                }
            };

            // STEP 3: Detect question type

            var isMemberClaimsQuestion =
                question.Contains(
                    "claim",
                    StringComparison.OrdinalIgnoreCase)
                &&
                (
                    question.Contains(
                        "member",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    question.Contains(
                        "all",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    question.Contains(
                        "list",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    question.Contains(
                        "history",
                        StringComparison.OrdinalIgnoreCase)
                );

            var isClaimStatusQuestion =
                question.Contains(
                    "claim",
                    StringComparison.OrdinalIgnoreCase)
                &&
                (
                    question.Contains(
                        "status",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    question.Contains(
                        "claim id",
                        StringComparison.OrdinalIgnoreCase)
                );

            var isCoverageQuestion =
                question.Contains(
                    "coverage",
                    StringComparison.OrdinalIgnoreCase);

            // STEP 4: Configure function selection

            object? toolConfig = null;

            if (isMemberClaimsQuestion)
            {
                toolConfig = new
                {
                    function_calling_config = new
                    {
                        mode = "ANY",
                        allowed_function_names =
                            new[] { "GetMemberClaims" }
                    }
                };
            }
            else if (isClaimStatusQuestion)
            {
                toolConfig = new
                {
                    function_calling_config = new
                    {
                        mode = "ANY",
                        allowed_function_names =
                            new[] { "GetClaimStatus" }
                    }
                };
            }
            else if (isCoverageQuestion)
            {
                toolConfig = new
                {
                    function_calling_config = new
                    {
                        mode = "ANY",
                        allowed_function_names =
                            new[] { "GetMemberCoverage" }
                    }
                };
            }

            // STEP 5: Send first request to Gemini

            var requestBody = new
            {
                system_instruction = new
                {
                    parts = new[]
                    {
                        new { text = systemPrompt }
                    }
                },

                contents = conversationContents,
                tools = tools,
                tool_config = toolConfig
            };

            var firstResponse = await SendToGemini(
                url,
                apiKey,
                requestBody);

            using var firstDocument =
                JsonDocument.Parse(firstResponse);

            var candidateContent = firstDocument.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content");

            // STEP 6: Check for function call

            JsonElement functionCall = default;

            bool functionCallFound = false;

            foreach (var part in candidateContent
                .GetProperty("parts").EnumerateArray())
            {
                if (part.TryGetProperty(
                    "functionCall", out functionCall))
                {
                    functionCallFound = true;
                    break;
                }
            }

            if (!functionCallFound)
            {
                return ExtractText(candidateContent);
            }

            // STEP 7: Read function name and arguments

            var functionName = functionCall
                .GetProperty("name")
                .GetString();

            var arguments = functionCall
                .GetProperty("args");

            // STEP 8: Execute C# healthcare function

            object toolResult;

            if (functionName == "GetMemberCoverage")
            {
                var memberId = arguments
                    .GetProperty("memberId")
                    .GetInt32();

                toolResult = await _healthcareTools
                    .GetMemberCoverageAsync(memberId);
            }
            else if (functionName == "GetClaimStatus")
            {
                var claimId = arguments
                    .GetProperty("claimId")
                    .GetInt32();

                toolResult = await _healthcareTools
                    .GetClaimStatusAsync(claimId);
            }
            else if (functionName == "GetMemberClaims")
            {
                var memberId = arguments
                    .GetProperty("memberId")
                    .GetInt32();

                toolResult = await _healthcareTools
                    .GetMemberClaimsAsync(memberId);
            }
            else
            {
                throw new Exception(
                    $"Unknown function requested: {functionName}");
            }

            // STEP 9: Prepare second conversation

            var secondContents =
                new List<object>(conversationContents);

            // Preserve Gemini function call

            secondContents.Add(candidateContent.Clone());

            // Add actual database result

            secondContents.Add(new
            {
                role = "user",
                parts = new[]
                {
                    new
                    {
                        functionResponse = new
                        {
                            name = functionName,

                            response = new
                            {
                                result = toolResult
                            }
                        }
                    }
                }
            });

            // STEP 10: Send database result back to Gemini

            var secondRequestBody = new
            {
                system_instruction = new
                {
                    parts = new[]
                    {
                        new { text = systemPrompt }
                    }
                },

                contents = secondContents,
                tools = tools,

                tool_config = new
                {
                    function_calling_config = new
                    {
                        mode = "NONE"
                    }
                }
            };

            var secondResponse = await SendToGemini(
                url,
                apiKey,
                secondRequestBody);

            // STEP 11: Extract final answer

            using var secondDocument =
                JsonDocument.Parse(secondResponse);

            var finalContent = secondDocument.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content");

            return ExtractText(finalContent);
        }

        // Extract text from Gemini response

        private string ExtractText(JsonElement content)
        {
            var result = new List<string>();

            foreach (var part in content.GetProperty("parts")
                .EnumerateArray())
            {
                if (part.TryGetProperty("text", out var text))
                {
                    result.Add(text.GetString() ?? "");
                }
            }

            return result.Count > 0
                ? string.Join(" ", result)
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Trim()
                : "No response generated";
        }

        // Common HTTP request method

        private async Task<string> SendToGemini(
            string url,
            string apiKey,
            object requestBody)
        {
            using var request =
                new HttpRequestMessage(HttpMethod.Post, url);

            request.Headers.Add("x-goog-api-key", apiKey);

            request.Content = JsonContent.Create(requestBody);

            var response = await _httpClient.SendAsync(request);

            var responseContent =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"Gemini API Error: {(int)response.StatusCode} - {responseContent}");
            }

            return responseContent;
        }
    }
}
