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
            "{\"merchant\": \"mağaza adı\", \"date\": \"yyyy-MM-dd\", \"time\": \"HH:mm\", \"total\": 123.45, \"category\": \"kategori\", " +
            "\"payment\": \"Kredi kartı\", \"items\": [{\"name\": \"ürün\", \"price\": 12.5}]}. " +
            $"category şunlardan biri olmalı: {categories}. payment \"Kredi kartı\", \"Nakit\" ya da boş metin olsun. " +
            $"Saat okunamazsa time boş olsun. Tarih okunamazsa bugünün tarihini kullan: {DateTime.Today:yyyy-MM-dd}. " +
            "Görsel bir fiş değilse ya da okunamıyorsa merchant boş ve total 0 olsun.";

        var node = ParseObject(await SendAsync(ImageContent(jpegImage, instruction), 4096));
        var receipt = new Receipt
        {
            Merchant = node["merchant"]?.ToString().Trim() ?? "",
            Total = ReadDecimal(node["total"]),
            Category = node["category"]?.ToString() ?? "Diğer",
            Payment = node["payment"]?.ToString().Trim() ?? "",
            ReadByAi = true
        };

        if (DateTime.TryParseExact(node["date"]?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            receipt.Date = date;
        }

        if (TimeSpan.TryParseExact(node["time"]?.ToString(), @"hh\:mm", CultureInfo.InvariantCulture, out var time))
        {
            receipt.Date = receipt.Date.Date + time;
            receipt.HasTime = true;
        }

        if (!Theme.Categories.Contains(receipt.Category))
        {
            receipt.Category = "Diğer";
        }

        if (receipt.Payment is not ("Kredi kartı" or "Nakit"))
        {
            receipt.Payment = "";
        }

        foreach (var item in (node["items"] as JsonArray ?? []))
        {
            receipt.Items.Add(new ReceiptItem
            {
                Name = item?["name"]?.ToString() ?? "",
                Price = ReadDecimal(item?["price"])
            });
        }

        if (string.IsNullOrWhiteSpace(receipt.Merchant) && receipt.Total == 0)
        {
            throw new ReceiptUnreadableException();
        }

        return receipt;
    }

    public async Task<SplitReceipt> ReadSplitReceiptAsync(byte[] jpegImage)
    {
        var categories = string.Join(", ", Theme.SplitCategories);
        var instruction =
            "Bu görsel, bir arkadaş grubunun ortak etkinliği (ör. mangal, piknik) için yapılmış bir alışverişin fişi. " +
            "Kalemleri satır satır oku ve SADECE şu biçimde geçerli bir JSON döndür, başka metin yazma: " +
            "{\"merchant\": \"mağaza adı\", \"category\": \"kategori\", \"items\": [{\"name\": \"ürün\", \"price\": 12.5, \"personal\": false}]}. " +
            $"category şunlardan biri olmalı: {categories}. price o satırın toplam tutarı olsun. " +
            "personal alanı: genelde tek bir kişinin kendisi için aldığı ürünlerde true olsun (sigara, tek kişilik alkol, kişisel bakım ürünü, " +
            "kişisel atıştırmalık gibi); gruba ait yiyecek, içecek ve malzemelerde false olsun. Emin değilsen false yaz. " +
            "Görsel bir fiş değilse items boş liste olsun.";

        var node = ParseObject(await SendAsync(ImageContent(jpegImage, instruction), 4096));
        var receipt = new SplitReceipt
        {
            Merchant = node["merchant"]?.ToString().Trim() ?? "",
            Category = node["category"]?.ToString() ?? "Market"
        };

        if (!Theme.SplitCategories.Contains(receipt.Category))
        {
            receipt.Category = "Diğer";
        }

        foreach (var item in (node["items"] as JsonArray ?? []))
        {
            var personal = item?["personal"] is JsonValue value && value.GetValueKind() == JsonValueKind.True;
            receipt.Items.Add(new SplitItem
            {
                Name = item?["name"]?.ToString() ?? "",
                Price = ReadDecimal(item?["price"]),
                SuggestedPersonal = personal,
                AiSuggested = personal
            });
        }

        if (receipt.Items.Count == 0)
        {
            throw new ReceiptUnreadableException();
        }

        if (string.IsNullOrWhiteSpace(receipt.Merchant))
        {
            receipt.Merchant = "Fiş";
        }

        return receipt;
    }

    public async Task<string> SummarizeMonthAsync(IReadOnlyList<Receipt> currentMonth, IReadOnlyList<Receipt> previousMonth)
    {
        var prompt =
            "Bir kullanıcının harcama verileri aşağıda. Ona Türkçe, samimi ve kısa (en fazla 3 cümle) bir aylık yorum yaz. " +
            "En çok harcanan kategoriyi ve geçen aya göre belirgin değişimi söyle, bir pratik öneri ver. Emoji ve markdown kullanma.\n\n" +
            $"Bu ay:\n{Describe(currentMonth)}\n\nGeçen ay:\n{Describe(previousMonth)}";

        var content = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = prompt } };
        return (await SendAsync(content, 400)).Trim();
    }

    private static JsonArray ImageContent(byte[] jpegImage, string instruction) =>
    [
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
    ];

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

        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("v1/messages", body);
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

            if (json?["stop_reason"]?.GetValue<string>() == "max_tokens")
            {
                throw new InvalidOperationException("Fiş çok uzun olduğu için okuma yarıda kaldı. Bilgileri elle girebilirsin.");
            }

            var blocks = json?["content"] as JsonArray ?? [];
            return string.Concat(blocks
                .Where(b => b?["type"]?.GetValue<string>() == "text")
                .Select(b => b!["text"]!.GetValue<string>()));
        }
    }

    private static JsonNode ParseObject(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new ReceiptUnreadableException();
        }

        try
        {
            return JsonNode.Parse(text[start..(end + 1)]) ?? throw new ReceiptUnreadableException();
        }
        catch (JsonException)
        {
            throw new ReceiptUnreadableException();
        }
    }

    private static decimal ReadDecimal(JsonNode? node)
    {
        if (node is null)
        {
            return 0m;
        }

        if (node.GetValueKind() == JsonValueKind.Number)
        {
            return node.GetValue<decimal>();
        }

        return decimal.TryParse(node.ToString().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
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

public sealed class ReceiptUnreadableException() : Exception("Yapay zekâ mağaza adını ve toplam tutarı bulamadı.");
