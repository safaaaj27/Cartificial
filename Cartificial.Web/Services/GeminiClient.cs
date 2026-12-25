using System.Text.Json;

namespace Cartificial.Web.Services;

// Sends one question to the Google Gemini API ("Interactions" endpoint).
// Documentation: https://ai.google.dev/gemini-api/docs/structured-output
public class GeminiClient : IAiClient
{
    private const string Unavailable = "Carti is not available right now. Please try again later. "
        + "You can keep shopping as usual.";

    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiClient> _logger;

    public GeminiClient(HttpClient http, IConfiguration configuration, ILogger<GeminiClient> logger)
    {
        _http = http;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> AskAsync(string instructions, string input)
    {
        if (_configuration.GetValue<bool>("Ai:SimulateFailure"))
        {
            _logger.LogWarning("Ai:SimulateFailure is on, so the AI was not called.");
            throw new AiException(Unavailable);
        }

        var apiKey = _configuration["Ai:ApiKey"]; // from user-secrets, never from a committed file
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogError("Ai:ApiKey is missing. See README.md.");
            throw new AiException(Unavailable);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _configuration["Ai:BaseUrl"] + "interactions");
        request.Headers.Add("x-goog-api-key", apiKey); // in a header, so it never appears in a logged address
        request.Headers.Add("Api-Revision", "2026-05-20");
        request.Content = JsonContent.Create(BuildBody(instructions, input));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(_configuration.GetValue("Ai:TimeoutSeconds", 15)));
        try
        {
            using var response = await _http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("The AI API answered with status {Status}.", (int)response.StatusCode);
                throw new AiException((int)response.StatusCode == 429
                    ? "Carti is getting too many questions. Please wait a minute and try again."
                    : Unavailable);
            }

            var reply = await response.Content.ReadFromJsonAsync<GeminiReply>(timeout.Token);
            return FindText(reply);
        }
        catch (OperationCanceledException)
        {
            _logger.LogError("The AI API did not answer in time.");
            throw new AiException("Carti took too long to answer. Please try again.", isTimeout: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            _logger.LogError(ex, "The AI API could not be used.");
            throw new AiException(Unavailable);
        }
    }

    private object BuildBody(string instructions, string input)
    {
        return new
        {
            model = _configuration["Ai:Model"],
            system_instruction = instructions,
            input,
            store = false, // Google should not keep this conversation for later
            generation_config = new { thinking_level = "medium" },
            response_format = new
            {
                type = "text",
                mime_type = "application/json",
                schema = new // the answer must have exactly this shape
                {
                    type = "object",
                    properties = new
                    {
                        type = new { type = "string", @enum = new[] { "recommend", "compare", "answer", "none" } },
                        productIds = new { type = "array", items = new { type = "integer" } },
                        message = new { type = "string" }
                    },
                    required = new[] { "type", "productIds", "message" }
                }
            }
        };
    }

    // The answer is in the last "model_output" step.
    private static string FindText(GeminiReply? reply)
    {
        var output = reply?.Steps?.LastOrDefault(s => s.Type == "model_output");
        if (reply?.Status != "completed" || output?.Content == null)
        {
            throw new AiException(Unavailable);
        }
        return string.Concat(output.Content.Where(c => c.Type == "text").Select(c => c.Text));
    }

    // Only the parts of Gemini's reply that we need.
    private record GeminiReply(string? Status, List<GeminiStep>? Steps);
    private record GeminiStep(string? Type, List<GeminiContent>? Content);
    private record GeminiContent(string? Type, string? Text);
}
