using System.Net;
using System.Text;
using Cartificial.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cartificial.Tests;

// Checks what happens when the AI service fails. No real request is sent.
public class GeminiClientTests
{
    private const string GoodReply = """
        { "status": "completed", "steps": [
            { "type": "thought" },
            { "type": "model_output", "content": [ { "type": "text", "text": "{\"type\":" }, { "type": "text", "text": "\"none\"}" } ] } ] }
        """;

    private class FakeServer : HttpMessageHandler
    {
        public Func<CancellationToken, Task<HttpResponseMessage>> Respond { get; set; } = null!;
        public HttpRequestMessage? Request { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(token);
            return await Respond(token);
        }
    }

    private static FakeServer Server(HttpStatusCode status, string body = "{}")
    {
        return new FakeServer
        {
            Respond = _ => Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            })
        };
    }

    private static Task<string> AskAsync(FakeServer server, string key = "test-key", bool simulateFailure = false)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ai:BaseUrl"] = "https://ai.example/",
            ["Ai:Model"] = "test-model",
            ["Ai:TimeoutSeconds"] = "1",
            ["Ai:ApiKey"] = key,
            ["Ai:SimulateFailure"] = simulateFailure.ToString()
        }).Build();
        var client = new GeminiClient(new HttpClient(server), configuration, NullLogger<GeminiClient>.Instance);
        return client.AskAsync("Be helpful", "A question");
    }

    [Fact]
    public async Task GoodReply_ReturnsTheText_AndTheKeyIsOnlyInTheHeader()
    {
        var server = Server(HttpStatusCode.OK, GoodReply);

        Assert.Equal("""{"type":"none"}""", await AskAsync(server));
        Assert.Equal("test-key", server.Request!.Headers.GetValues("x-goog-api-key").Single());
        Assert.Equal("https://ai.example/interactions", server.Request.RequestUri!.ToString());
        Assert.DoesNotContain("test-key", server.Body);
    }

    [Fact]
    public async Task Timeout_IsReportedAsTimeout()
    {
        var server = new FakeServer
        {
            Respond = async token =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30), token);
                return new HttpResponseMessage();
            }
        };

        var error = await Assert.ThrowsAsync<AiException>(() => AskAsync(server));
        Assert.True(error.IsTimeout);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "can't answer right now")]
    [InlineData(HttpStatusCode.BadRequest, "can't answer right now")]
    [InlineData(HttpStatusCode.TooManyRequests, "Give me a minute")]
    public async Task ErrorStatus_GivesAReadableMessage(HttpStatusCode status, string expected)
    {
        var error = await Assert.ThrowsAsync<AiException>(() => AskAsync(Server(status)));

        Assert.False(error.IsTimeout);
        Assert.Contains(expected, error.Message);
    }

    [Theory]
    [InlineData("<html>error</html>")]
    [InlineData("{}")]
    [InlineData("""{ "status": "failed", "steps": [] }""")]
    public async Task UnusableReply_IsAnAiError(string body)
    {
        await Assert.ThrowsAsync<AiException>(() => AskAsync(Server(HttpStatusCode.OK, body)));
    }

    [Fact]
    public async Task NoConnection_IsAnAiError()
    {
        var server = new FakeServer { Respond = _ => throw new HttpRequestException("No connection") };

        await Assert.ThrowsAsync<AiException>(() => AskAsync(server));
    }

    [Fact]
    public async Task MissingKeyOrSimulatedFailure_DoesNotCallTheAi()
    {
        var server = Server(HttpStatusCode.OK, GoodReply);

        await Assert.ThrowsAsync<AiException>(() => AskAsync(server, key: ""));
        await Assert.ThrowsAsync<AiException>(() => AskAsync(server, simulateFailure: true));
        Assert.Null(server.Request);
    }
}
