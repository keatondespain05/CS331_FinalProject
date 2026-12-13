using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CS331_FinalProject.Services;

// Only typed indicators cross the AI boundary; passwords and account details
// are deliberately absent. Reject extra properties rather than forwarding them.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PasswordIndicators
{
    [Required, Range(1, 4096)]
    public int? Length { get; set; }
    [Required, Range(0, 4)]
    public int? Score { get; set; }
    public bool HasCommonWords { get; set; }
    public bool HasKeyboardPattern { get; set; }
    public bool HasRepeatedPattern { get; set; }
    public bool HasSequence { get; set; }
    public bool HasDate { get; set; }
    public bool ContainsPersonalInfo { get; set; }
}

public sealed record PasswordAdvice(string Rating, string Summary, string[] Tips);

public sealed class PasswordAdviceService(HttpClient client, IConfiguration configuration)
{
    private static readonly string[] Ratings = ["Very weak", "Weak", "Fair", "Strong", "Very strong"];

    public async Task<PasswordAdvice?> AnalyzeAsync(PasswordIndicators indicators, CancellationToken cancellationToken)
    {
        var apiKey = configuration["OPENAI_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey)) return null;
        var payload = new
        {
            model = configuration["OPENAI_MODEL"] ?? "gpt-5.4-mini",
            store = false,
            max_output_tokens = 600,
            instructions = """
                You are a password-strength coach. Evaluate only the anonymous indicators provided.
                score is a local zxcvbn estimate from 0 (very weak) to 4 (very strong), not a guarantee.
                Explain the main strength or weakness and give 2 or 3 short, actionable tips.
                Favor at least 15 characters (preferably 16+), randomly chosen unrelated words or a
                password-manager-generated password, and unique passwords for each account.
                Do not require arbitrary uppercase/number/symbol combinations or routine rotation.
                Recognize common words, keyboard walks, repetition, dates and personal information
                as predictable patterns. Long passwords with those patterns can still be weak.
                Several independently chosen random words can be strong even if they are dictionary words.
                Do not claim to know the password, that it is breach-checked, uncrackable, or safe.
                Do not request, generate, or reconstruct a password or personal information.
                Return plain text inside the JSON fields, no HTML or Markdown.
                """,
            input = JsonSerializer.Serialize(indicators, JsonSerializerOptions.Web),
            text = new
            {
                format = new
                {
                    type = "json_schema",
                    name = "password_advice",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        properties = new
                        {
                            rating = new { type = "string", @enum = Ratings },
                            summary = new { type = "string" },
                            tips = new { type = "array", items = new { type = "string" } }
                        },
                        required = new[] { "rating", "summary", "tips" },
                        additionalProperties = false
                    }
                }
            }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(payload);
        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("status", out var status) || status.GetString() != "completed" ||
                !root.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array) return null;
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("type", out var type) || type.GetString() != "message" ||
                    !item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) continue;
                foreach (var part in content.EnumerateArray())
                {
                    if (!part.TryGetProperty("type", out var partType) || partType.GetString() != "output_text") continue;
                    if (!part.TryGetProperty("text", out var text) || text.ValueKind != JsonValueKind.String ||
                        string.IsNullOrWhiteSpace(text.GetString()) || text.GetString()!.Length > 4000) return null;
                    var advice = JsonSerializer.Deserialize<PasswordAdvice>(text.GetString()!, JsonSerializerOptions.Web);
                    if (advice == null || !Ratings.Contains(advice.Rating) ||
                        string.IsNullOrWhiteSpace(advice.Summary) || advice.Summary.Length > 500 ||
                        advice.Tips == null || advice.Tips.Length is < 1 or > 3 ||
                        advice.Tips.Any(tip => string.IsNullOrWhiteSpace(tip) || tip.Length > 300)) return null;
                    return advice;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        catch (HttpRequestException) { }
        catch (JsonException) { }
        catch (InvalidOperationException) { }
        catch (KeyNotFoundException) { }
        return null;
    }
}
