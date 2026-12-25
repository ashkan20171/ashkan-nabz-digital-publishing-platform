using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Nabz.Api.Services;

public interface IAiContentService
{
    Task<string?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken);
    Task<float[]?> CreateEmbeddingAsync(string input, CancellationToken cancellationToken);
}

public sealed class AiContentService(HttpClient http, IConfiguration configuration) : IAiContentService
{
    public async Task<string?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken)
    {
        var key = configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) return null;
        var endpoint = configuration["AI:ChatCompletionsUrl"] ?? "https://api.openai.com/v1/chat/completions";
        var model = configuration["AI:Model"] ?? "gpt-4o-mini";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Content = JsonContent.Create(new { model, temperature = 0.2, messages = new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = userPrompt } } });
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        { return null; }
    }

    public async Task<float[]?> CreateEmbeddingAsync(string input, CancellationToken cancellationToken)
    {
        var key = configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(input)) return null;
        var endpoint = configuration["AI:EmbeddingsUrl"] ?? "https://api.openai.com/v1/embeddings";
        var model = configuration["AI:EmbeddingModel"] ?? "text-embedding-3-small";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Content = JsonContent.Create(new { model, input = input.Length > 24000 ? input[..24000] : input });
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return json.RootElement.GetProperty("data")[0].GetProperty("embedding").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        { return null; }
    }
}
