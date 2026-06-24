using Microsoft.AspNetCore.Mvc;
using System.Text;
using Anthropic;
using Anthropic.Models.Messages;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;

namespace ClaudeLearning.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClaudeController : ControllerBase
    {
        private readonly string _anthropicApiKey;

        public ClaudeController(IConfiguration configuration)
        {
            _anthropicApiKey = configuration["Anthropic:ApiKey"] ?? string.Empty;
        }

        public record ReviewRequest(string Code, string? Model = null, int? MaxTokens = 1024, string? System = null);
        public record ReviewResponse(string Text);

        // POST: api/Claude/review
        // Body: { "code": "...", "model": "claude-opus-4-8" }
        [HttpPost("review")]
        public async Task<IActionResult> Review([FromBody] ReviewRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
                return BadRequest("code is required");

            if (string.IsNullOrEmpty(_anthropicApiKey))
                return StatusCode(StatusCodes.Status500InternalServerError, "Anthropic API key not configured (Anthropic:ApiKey)");

            var model = request.Model ?? "claude-opus-4-8";
            var maxTokens = request.MaxTokens ?? 1024;
            var systemPrompt = request.System ?? "You are a terse senior code reviewer. Give feedback in one paragraph.";

            var userPrompt = $"Review this code:\n```\n{request.Code}\n```";

            var client = new AnthropicClient { ApiKey = _anthropicApiKey };

            var parameters = new MessageCreateParams()
            {
                Model = model,
                MaxTokens = maxTokens,
                System = systemPrompt,
                Messages = [new MessageParam { Role = "user", Content = userPrompt }],
            };

            var message = await client.Messages.Create(parameters);

            // Concatenate the text from every text block in the response.
            var sb = new StringBuilder();
            foreach (var block in message.Content)
            {
                if (block.TryPickText(out var textBlock))
                {
                    sb.Append(textBlock.Text);
                }
            }

            return Ok(new ReviewResponse(sb.ToString()));
        }
    }
}
