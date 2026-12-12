using System.Text.Json;

namespace ReceiptPocket.Services;

public enum AiFeature
{
    Scan,
    Assistant,
    Comment
}

public sealed class MonthUsage
{
    public int Requests { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public decimal CostUsd { get; set; }
    public Dictionary<string, decimal> CostByFeature { get; set; } = new();

    public long TotalTokens => InputTokens + OutputTokens;
}

public static class UsageStore
{
    private static readonly object Gate = new();

    private static string Key(DateTime month) => $"usage_{month:yyyy-MM}";

    public static MonthUsage ForMonth(DateTime month)
    {
        var json = Preferences.Default.Get(Key(month), "");
        if (string.IsNullOrEmpty(json))
        {
            return new MonthUsage();
        }

        try
        {
            return JsonSerializer.Deserialize<MonthUsage>(json) ?? new MonthUsage();
        }
        catch (JsonException)
        {
            return new MonthUsage();
        }
    }

    public static void Record(string modelId, long inputTokens, long outputTokens, AiFeature feature)
    {
        var model = AppSettings.FindModel(modelId);
        var cost = (inputTokens * model.InputPrice + outputTokens * model.OutputPrice) / 1_000_000m;
        var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        lock (Gate)
        {
            var usage = ForMonth(month);
            usage.Requests++;
            usage.InputTokens += inputTokens;
            usage.OutputTokens += outputTokens;
            usage.CostUsd += cost;
            var key = feature.ToString();
            usage.CostByFeature[key] = usage.CostByFeature.GetValueOrDefault(key) + cost;
            Preferences.Default.Set(Key(month), JsonSerializer.Serialize(usage));
        }
    }
}
