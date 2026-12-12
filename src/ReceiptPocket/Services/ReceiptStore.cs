using System.Text.Json;
using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public sealed class ReceiptStore
{
    public static ReceiptStore Instance { get; } = new();

    private readonly string filePath = Path.Combine(FileSystem.AppDataDirectory, "receipts.json");
    private List<Receipt>? receipts;

    public IReadOnlyList<Receipt> All
    {
        get
        {
            receipts ??= Load();
            return receipts.OrderByDescending(r => r.Date).ToList();
        }
    }

    public IReadOnlyList<Receipt> ForMonth(DateTime month) =>
        All.Where(r => r.Date.Year == month.Year && r.Date.Month == month.Month).ToList();

    public void Add(Receipt receipt)
    {
        receipts ??= Load();
        receipts.Add(receipt);
        Save();
    }

    private List<Receipt> Load()
    {
        if (File.Exists(filePath))
        {
            var json = File.ReadAllText(filePath);
            var loaded = JsonSerializer.Deserialize<List<Receipt>>(json);
            if (loaded is { Count: > 0 })
            {
                return loaded;
            }
        }

        var seeded = SeedData();
        receipts = seeded;
        Save();
        return seeded;
    }

    private void Save()
    {
        File.WriteAllText(filePath, JsonSerializer.Serialize(receipts));
    }

    private static List<Receipt> SeedData()
    {
        var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var previous = month.AddMonths(-1);
        return
        [
            new() { Merchant = "A101", Date = month.AddDays(1), Total = 486.75m, Category = "Market" },
            new() { Merchant = "Kahve Dünyası", Date = month.AddDays(2), Total = 145.00m, Category = "Yemek" },
            new() { Merchant = "İstanbulkart Dolum", Date = month.AddDays(3), Total = 500.00m, Category = "Ulaşım" },
            new() { Merchant = "Turkcell Fatura", Date = month.AddDays(4), Total = 389.90m, Category = "Fatura" },
            new() { Merchant = "Burger King", Date = month.AddDays(6), Total = 289.00m, Category = "Yemek" },
            new() { Merchant = "LC Waikiki", Date = month.AddDays(8), Total = 749.99m, Category = "Giyim" },
            new() { Merchant = "Migros", Date = previous.AddDays(3), Total = 612.40m, Category = "Market" },
            new() { Merchant = "Dominos", Date = previous.AddDays(7), Total = 420.00m, Category = "Yemek" },
            new() { Merchant = "Starbucks", Date = previous.AddDays(12), Total = 210.00m, Category = "Yemek" },
            new() { Merchant = "Shell", Date = previous.AddDays(15), Total = 900.00m, Category = "Ulaşım" },
            new() { Merchant = "Enerjisa Fatura", Date = previous.AddDays(20), Total = 455.30m, Category = "Fatura" }
        ];
    }
}
