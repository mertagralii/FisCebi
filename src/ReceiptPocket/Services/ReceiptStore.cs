using System.Text.Json;
using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public sealed class ReceiptStore
{
    public static ReceiptStore Instance { get; } = new();

    private readonly string filePath = Path.Combine(FileSystem.AppDataDirectory, "receipts.json");
    private List<Receipt>? receipts;

    private List<Receipt> Items => receipts ??= Load();

    public IReadOnlyList<Receipt> All => Items.OrderByDescending(r => r.Date).ToList();

    public IReadOnlyList<Receipt> ForMonth(DateTime month) =>
        All.Where(r => r.Date.Year == month.Year && r.Date.Month == month.Month).ToList();

    public Receipt? Find(Guid id) => Items.FirstOrDefault(r => r.Id == id);

    public void Add(Receipt receipt)
    {
        if (Items.Any(r => r.Id == receipt.Id))
        {
            Update(receipt);
            return;
        }

        Items.Add(receipt);
        Save();
    }

    public void Update(Receipt receipt)
    {
        var index = Items.FindIndex(r => r.Id == receipt.Id);
        if (index < 0)
        {
            Items.Add(receipt);
        }
        else
        {
            Items[index] = receipt;
        }

        Save();
    }

    public void Delete(Guid id)
    {
        Items.RemoveAll(r => r.Id == id);
        Save();
    }

    public void Reset()
    {
        receipts = SeedData();
        Save();
    }

    private List<Receipt> Load()
    {
        if (File.Exists(filePath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<Receipt>>(File.ReadAllText(filePath));
                if (loaded is not null)
                {
                    return loaded;
                }
            }
            catch (JsonException)
            {
                File.Copy(filePath, filePath + ".corrupt", overwrite: true);
            }
        }

        var seeded = SeedData();
        receipts = seeded;
        Save();
        return seeded;
    }

    private void Save()
    {
        var tempPath = filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(receipts));
        File.Move(tempPath, filePath, overwrite: true);
    }

    private static List<Receipt> SeedData()
    {
        var today = DateTime.Today;
        var month = new DateTime(today.Year, today.Month, 1);
        var previous = month.AddMonths(-1);
        DateTime Day(int day) => month.AddDays(Math.Min(day, today.Day) - 1);

        return
        [
            new()
            {
                Merchant = "Migros", Date = today.AddHours(10).AddMinutes(42), HasTime = true, Total = 312.40m,
                Category = "Market", Payment = "Kredi kartı", ReadByAi = true,
                Items =
                [
                    new() { Name = "Süt 1 L", Price = 42.90m },
                    new() { Name = "Tam buğday ekmek", Price = 25.00m },
                    new() { Name = "Yumurta 15'li", Price = 119.50m },
                    new() { Name = "Domates 1 kg", Price = 49.90m },
                    new() { Name = "Beyaz peynir", Price = 75.10m }
                ]
            },
            new() { Merchant = "LC Waikiki", Date = Day(9), Total = 749.99m, Category = "Giyim", Payment = "Kredi kartı" },
            new() { Merchant = "Burger King", Date = Day(7), Total = 289.00m, Category = "Yemek", Payment = "Kredi kartı" },
            new() { Merchant = "Turkcell", Date = Day(5), Total = 389.90m, Category = "Fatura" },
            new() { Merchant = "İstanbulkart", Date = Day(4), Total = 500.00m, Category = "Ulaşım", Payment = "Nakit" },
            new() { Merchant = "Kahve Dünyası", Date = Day(3), Total = 145.00m, Category = "Yemek", Payment = "Kredi kartı" },
            new() { Merchant = "A101", Date = Day(2), Total = 486.75m, Category = "Market", Payment = "Nakit" },
            new() { Merchant = "Migros", Date = previous.AddDays(3), Total = 612.40m, Category = "Market" },
            new() { Merchant = "Dominos", Date = previous.AddDays(7), Total = 420.00m, Category = "Yemek" },
            new() { Merchant = "Starbucks", Date = previous.AddDays(12), Total = 210.00m, Category = "Yemek" },
            new() { Merchant = "Shell", Date = previous.AddDays(15), Total = 900.00m, Category = "Ulaşım" },
            new() { Merchant = "Enerjisa", Date = previous.AddDays(20), Total = 455.30m, Category = "Fatura" }
        ];
    }
}
