using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ReceiptPocket.Services;

public sealed class ClaudeClient
{
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private readonly HttpClient http;

    public ClaudeClient(string apiKey)
    {
        http = new HttpClient
        {
            BaseAddress = new Uri("https://api.anthropic.com/"),
            Timeout = TimeSpan.FromSeconds(150)
        };
        http.DefaultRequestHeaders.Add("x-api-key", apiKey);
        http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<JsonNode> SendAsync(JsonObject body, AiFeature feature)
    {
        var model = AppSettings.Model;
        body["model"] = model.Id;
        body["output_config"] = new JsonObject { ["effort"] = AppSettings.Effort.Id };
        var useFallback = !model.Id.StartsWith("claude-haiku", StringComparison.Ordinal);
        if (useFallback)
        {
            body["fallbacks"] = "default";
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/messages") { Content = JsonContent.Create(body) };
        if (useFallback)
        {
            request.Headers.Add("anthropic-beta", FallbackBeta);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("İnternet bağlantısı kurulamadı. Bağlantını kontrol edip tekrar dene.");
        }
        catch (TaskCanceledException)
        {
            throw new InvalidOperationException("Yapay zekâ zamanında cevap vermedi. Tekrar dene.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Yapay zekâ servisi hata verdi ({(int)response.StatusCode}).");
            }

            JsonNode? json;
            try
            {
                json = JsonNode.Parse(await response.Content.ReadAsStringAsync());
            }
            catch (TaskCanceledException)
            {
                throw new InvalidOperationException("Yapay zekâ zamanında cevap vermedi. Tekrar dene.");
            }
            catch (HttpRequestException)
            {
                throw new InvalidOperationException("İnternet bağlantısı kesildi. Tekrar dene.");
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Yapay zekâ servisinden anlaşılmayan bir cevap geldi. Tekrar dene.");
            }

            if (json is null)
            {
                throw new InvalidOperationException("Yapay zekâ servisinden boş cevap geldi. Tekrar dene.");
            }

            RecordUsage(json, model.Id, feature);

            var stopReason = json["stop_reason"]?.GetValue<string>();
            if (stopReason == "refusal")
            {
                throw new InvalidOperationException("Yapay zekâ bu isteği yanıtlamadı. Farklı bir şekilde sormayı dene.");
            }

            if (stopReason == "max_tokens")
            {
                throw new InvalidOperationException("Cevap çok uzun olduğu için yarıda kaldı. Daha kısa bir istekle tekrar dene.");
            }

            return json;
        }
    }

    public static string TextOf(JsonNode response)
    {
        var blocks = response["content"] as JsonArray ?? [];
        return string.Concat(blocks
            .Where(b => b?["type"]?.GetValue<string>() == "text")
            .Select(b => b!["text"]?.GetValue<string>() ?? ""));
    }

    private static void RecordUsage(JsonNode json, string requestedModel, AiFeature feature)
    {
        var usage = json["usage"];
        if (usage is null)
        {
            return;
        }

        long Read(string name) => usage[name] is JsonValue value && value.TryGetValue<long>(out var number) ? number : 0;
        var input = Read("input_tokens") + Read("cache_creation_input_tokens") + Read("cache_read_input_tokens");
        var output = Read("output_tokens");
        var servedModel = json["model"]?.GetValue<string>() ?? requestedModel;
        UsageStore.Record(servedModel, input, output, feature);
    }
}
