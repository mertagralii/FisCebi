using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public sealed class DemoReceiptAnalyzer : IReceiptAnalyzer
{
    public bool IsLive => false;

    public async Task<Receipt> ReadReceiptAsync(byte[] jpegImage)
    {
        await Task.Delay(2600);
        var now = DateTime.Now;
        return new Receipt
        {
            Merchant = "Migros",
            Date = now.Date.AddHours(now.Hour).AddMinutes(now.Minute),
            HasTime = true,
            Total = 312.40m,
            Category = "Market",
            Payment = "Kredi kartı",
            ReadByAi = true,
            Items =
            [
                new() { Name = "Süt 1 L", Price = 42.90m },
                new() { Name = "Tam buğday ekmek", Price = 25.00m },
                new() { Name = "Yumurta 15'li", Price = 119.50m },
                new() { Name = "Domates 1 kg", Price = 49.90m },
                new() { Name = "Beyaz peynir", Price = 75.10m }
            ]
        };
    }

    public async Task<SplitReceipt> ReadSplitReceiptAsync(byte[] jpegImage)
    {
        await Task.Delay(2600);
        return new SplitReceipt
        {
            Merchant = "Migros",
            Category = "Market",
            Items =
            [
                new() { Name = "Bira 6'lı", Price = 210.00m, SuggestedPersonal = true, AiSuggested = true },
                new() { Name = "Sigara", Price = 90.00m, SuggestedPersonal = true, AiSuggested = true },
                new() { Name = "Tavuk kanat 2 kg", Price = 480.00m },
                new() { Name = "Mangal kömürü", Price = 175.00m },
                new() { Name = "Kola 2,5 L × 3", Price = 135.00m },
                new() { Name = "Çekirdek", Price = 90.00m },
                new() { Name = "Ekmek 4 adet", Price = 60.00m }
            ]
        };
    }

    public async Task<string> SummarizeMonthAsync(IReadOnlyList<Receipt> currentMonth, IReadOnlyList<Receipt> previousMonth)
    {
        await Task.Delay(1500);
        var top = currentMonth
            .GroupBy(r => r.Category)
            .OrderByDescending(g => g.Sum(r => r.Total))
            .FirstOrDefault();
        if (top is null)
        {
            return "Bu ay henüz fiş yok. İlk fişini tarayınca yorum burada görünecek.";
        }

        var current = currentMonth.Sum(r => r.Total);
        var previous = previousMonth.Sum(r => r.Total);
        var change = previous == 0 ? 0 : (current - previous) / previous * 100;
        var direction = change <= 0 ? "daha az" : "daha fazla";
        return $"Bu ay en çok {top.Key} kategorisine harcadın ({Theme.Money(top.Sum(r => r.Total))} TL). " +
               $"Toplamda geçen aya göre %{Math.Abs(change):0} {direction} harcıyorsun. " +
               "Dışarıda yemeği haftada bir güne indirirsen ay sonunda fark belirgin olur.";
    }
}
