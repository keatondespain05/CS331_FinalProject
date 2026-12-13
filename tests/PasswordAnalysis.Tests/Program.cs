using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using System.Text.Json;
using CS331_FinalProject.Services;
using Microsoft.Extensions.Configuration;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}
static IConfiguration Settings(bool configured = true, string? model = null) => new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["OPENAI_API_KEY"] = configured ? "test-key-not-real" : null, ["OPENAI_MODEL"] = model }).Build();
static string Envelope(object advice, string status = "completed") => JsonSerializer.Serialize(new
{
    status,
    output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = JsonSerializer.Serialize(advice) } } } }
});
static HttpResponseMessage Response(string content, HttpStatusCode code = HttpStatusCode.OK) =>
    new(code) { Content = new StringContent(content, Encoding.UTF8, "application/json") };
var signals = new PasswordIndicators { Length = 10, Score = 1, HasCommonWords = true };
var validAdvice = new { rating = "Weak", summary = "This password appears predictable.",
    tips = new[] { "Use at least 15 characters.", "Choose unrelated random words." } };

var noCalls = new FakeHandler((_, _) => throw new Exception("An unconfigured service must not call AI."));
using (var client = new HttpClient(noCalls))
{
    Check(await new PasswordAdviceService(client, Settings(false)).AnalyzeAsync(signals, default) == null, "No-key fallback");
}
Console.WriteLine("PASS: Missing key returns unavailable without a network request.");

var capture = new FakeHandler(async (request, token) =>
{
    Check(request.RequestUri!.AbsoluteUri == "https://api.openai.com/v1/responses", "Official endpoint");
    Check(request.Headers.Authorization?.Parameter == "test-key-not-real", "Server-side key");
    using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
    var root = payload.RootElement;
    Check(!root.GetProperty("store").GetBoolean(), "Storage disabled");
    Check(root.GetProperty("model").GetString() == "gpt-5.4-mini", "Default model");
    using var input = JsonDocument.Parse(root.GetProperty("input").GetString()!);
    Check(input.RootElement.EnumerateObject().All(property => property.Value.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False), "Only numeric and boolean indicators");
    Check(input.RootElement.EnumerateObject().Count() == 8, "Exact indicator allowlist");
    Check(root.GetProperty("text").GetProperty("format").GetProperty("strict").GetBoolean(), "Structured output");
    return Response(Envelope(validAdvice));
});
using (var client = new HttpClient(capture))
{
    var advice = await new PasswordAdviceService(client, Settings()).AnalyzeAsync(signals, default);
    Check(advice?.Rating == "Weak" && advice.Tips.Length == 2, "Valid AI feedback");
}
Console.WriteLine("PASS: Valid feedback uses authenticated, non-stored, structured requests with only anonymous indicators.");

foreach (var code in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests, HttpStatusCode.InternalServerError })
{
    using var client = new HttpClient(new FakeHandler((_, _) => Task.FromResult(Response("Provider error", code))));
    Check(await new PasswordAdviceService(client, Settings()).AnalyzeAsync(signals, default) == null, "Upstream failure fallback");
}
Console.WriteLine("PASS: Provider authentication, rate-limit, and server errors fall back safely.");

foreach (var body in new[] {
    "not json", "{}", Envelope(validAdvice, "incomplete"),
    "{\"status\":\"completed\",\"output\":[{\"type\":\"message\",\"content\":[{\"type\":\"refusal\",\"refusal\":\"No\"}]}]}",
    Envelope(new { rating = "Uncrackable", summary = "Unsafe claim", tips = new[] { "Tip" } }),
    Envelope(new { rating = "Weak", summary = "", tips = new[] { "Tip" } }),
    Envelope(new { rating = "Weak", summary = "Text", tips = Array.Empty<string>() }),
    Envelope(new { rating = "Weak", summary = "Text", tips = new[] { (string?)null } })
})
{
    using var client = new HttpClient(new FakeHandler((_, _) => Task.FromResult(Response(body))));
    Check(await new PasswordAdviceService(client, Settings()).AnalyzeAsync(signals, default) == null, "Malformed feedback rejected");
}
Console.WriteLine("PASS: Malformed, refused, incomplete, and invalid advice is rejected.");

using (var client = new HttpClient(new FakeHandler((_, _) => throw new TaskCanceledException())))
{
    Check(await new PasswordAdviceService(client, Settings()).AnalyzeAsync(signals, default) == null, "Timeout fallback");
}
using (var cancellation = new CancellationTokenSource())
using (var client = new HttpClient(new FakeHandler((_, token) => { token.ThrowIfCancellationRequested(); throw new Exception("Expected cancellation"); })))
{
    cancellation.Cancel();
    try { await new PasswordAdviceService(client, Settings()).AnalyzeAsync(signals, cancellation.Token); throw new Exception("Cancellation was swallowed"); }
    catch (OperationCanceledException) { }
}
Console.WriteLine("PASS: Timeouts fall back; caller cancellation is respected.");

try
{
    JsonSerializer.Deserialize<PasswordIndicators>("{\"length\":10,\"score\":1,\"password\":\"never-forward-this\"}", JsonSerializerOptions.Web);
    throw new Exception("Raw password field must be rejected");
}
catch (JsonException) { }
var errors = new List<ValidationResult>();
var missing = new PasswordIndicators();
Check(!Validator.TryValidateObject(missing, new ValidationContext(missing), errors, true), "Required indicators");
var invalid = new PasswordIndicators { Length = 5000, Score = 8 };
Check(!Validator.TryValidateObject(invalid, new ValidationContext(invalid), [], true), "Indicator ranges");
Console.WriteLine("PASS: Unknown fields, missing indicators, and out-of-range values are rejected.");
Console.WriteLine("All password AI service checks passed; no real AI requests were made.");

sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request, cancellationToken);
}
