using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public interface IReceiptAnalyzer
{
    bool IsLive { get; }

    Task<Receipt> ReadReceiptAsync(byte[] jpegImage);

    Task<SplitReceipt> ReadSplitReceiptAsync(byte[] jpegImage);

    Task<string> SummarizeMonthAsync(IReadOnlyList<Receipt> currentMonth, IReadOnlyList<Receipt> previousMonth);
}

public static class AnalyzerProvider
{
    private static IReceiptAnalyzer? analyzer;

    public static ClaudeClient? Client { get; private set; }

    public static async Task<IReceiptAnalyzer> GetAsync()
    {
        if (analyzer is not null)
        {
            return analyzer;
        }

        var apiKey = await ReadApiKeyAsync();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            analyzer = new DemoReceiptAnalyzer();
        }
        else
        {
            Client = new ClaudeClient(apiKey);
            analyzer = new ClaudeReceiptAnalyzer(Client);
        }

        return analyzer;
    }

    private static async Task<string?> ReadApiKeyAsync()
    {
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync("ai.env");
            using var reader = new StreamReader(stream);
            while (await reader.ReadLineAsync() is { } line)
            {
                var parts = line.Split('=', 2);
                if (parts.Length == 2 && parts[0].Trim() == "ANTHROPIC_API_KEY")
                {
                    return parts[1].Trim();
                }
            }
        }
        catch (Exception)
        {
        }

        return null;
    }
}
