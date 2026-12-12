using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public sealed class ClaudeReceiptAnalyzer : IReceiptAnalyzer
{
    private const string Model = "claude-sonnet-5-5";

    private readonly HttpClient http;

    public ClaudeReceiptAnalyzer(string apiKey)
    {
        http = new HttpClient
        {
            BaseAddress = new Uri("https://api.anthropic.com/"),
            Timeout = TimeSpan.FromSeconds(90)
        };
        http.DefaultRequestHeaders.Add("x-api-key", apiKey);
        http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public bool IsLive => true;

    public async Task<Receipt> ReadReceiptAsync(byte[] jpegImage)
    {
        var categories = string.Join(", ", Theme.Categories);
        var instruction =
            "Bu görsel bir alışveriş fişi ya da fatura. Bilgileri oku ve SADECE şu biçimde geçerli bir JSON döndür, başka metin yazma: " +
            "{\"merchant\": \"mağaza adı\", \"date\": \"yyyy-MM-dd\", \"total\": 123.45, \"category\": \"kategori\", " +
            "\"items\": [{\"name\": \"ürün\", \"price\": 12.5}]}. " +
            $"category şunlardan biri olmalı: {categories}. Tarih okunamazsa bugünün tarihini kullan: {DateTime.Today:yyyy-MM-dd}.";

        var content = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "image",
                ["source"] = new JsonObject
                {
                    ["type"] = "base64",
                    ["media_type"] = "image/jpeg",
                    ["data"] = Convert.ToBase64String(jpegImage)
                }
            },
            new JsonObject { ["type"] = "text", ["text"] = instruction }
        };

        var text = await SendAsync(content, 1024);
        return ParseReceipt(text);
    }

    public async Task<string> SummarizeMonthAsync(IReadOnlyList<Receipt> currentMonth, IReadOnlyList<Receipt> previousMonth)
    {
        var prompt =
            "Bir kullanıcının harcama verileri aşağıda. Ona Türkçe, samimi ve kısa (en fazla 3 cümle) bir aylık yorum yaz. " +
            "En çok harcanan kategoriyi ve geçen aya göre belirgin değişimi söyle, bir pratik öneri ver. Emoji kullanma.\n\n" +
            $"Bu ay:\n{Describe(currentMonth)}\n\nGeçen ay:\n{Describe(previousMonth)}";

        var content = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = prompt } };
        return (await SendAsync(content, 400)).Trim();
    }

    private async Task<string> SendAsync(JsonArray content, int maxTokens)
    {
        var body = new JsonObject
        {
            ["model"] = Model,
            ["max_tokens"] = maxTokens,
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "user", ["content"] = content }
            }
        };

        using var response = await http.PostAsJsonAsync("v1/messages", body);
        var raw = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Yapay zekâ servisi hata verdi ({(int)response.StatusCode}).");
        }

        var json = JsonNode.Parse(raw);
        var blocks = json?["content"]?.AsArray() ?? [];
        return string.Concat(blocks
            .Where(b => b?["type"]?.GetValue<string>() == "text")
            .Select(b => b!["text"]!.GetValue<string>()));
    }

    private static Receipt ParseReceipt(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new InvalidOperationException("Fiş okunamadı. Daha net bir fotoğraf dene.");
        }

        var node = JsonNode.Parse(text[start..(end + 1)])!;
        var receipt = new Receipt
        {
            Merchant = node["merchant"]?.GetValue<string>() ?? "",
            Total = ReadDecimal(node["total"]),
            Category = node["category"]?.GetValue<string>() ?? "Diğer"
        };

        if (DateTime.TryParseExact(node["date"]?.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            receipt.Date = date;
        }

        if (!Theme.Categories.Contains(receipt.Category))
        {
            receipt.Category = "Diğer";
        }

        foreach (var item in node["items"]?.AsArray() ?? [])
        {
            receipt.Items.Add(new ReceiptItem
            {
                Name = item?["name"]?.GetValue<string>() ?? "",
                Price = ReadDecimal(item?["price"])
            });
        }

        return receipt;
    }

    private static decimal ReadDecimal(JsonNode? node)
    {
        if (node is null)
        {
            return 0m;
        }

        return node.GetValueKind() == JsonValueKind.Number
            ? node.GetValue<decimal>()
            : decimal.TryParse(node.ToString().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
                ? value
                : 0m;
    }

    private static string Describe(IReadOnlyList<Receipt> receipts)
    {
        if (receipts.Count == 0)
        {
            return "Kayıt yok.";
        }

        var lines = receipts
            .GroupBy(r => r.Category)
            .Select(g => $"- {g.Key}: {g.Sum(r => r.Total):0.00} TL ({g.Count()} fiş)");
        return string.Join("\n", lines) + $"\nToplam: {receipts.Sum(r => r.Total):0.00} TL";
    }
}
