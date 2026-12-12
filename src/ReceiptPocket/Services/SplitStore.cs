using System.Text.Json;
using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public sealed class SplitStore
{
    public static SplitStore Instance { get; } = new();

    private readonly string filePath = Path.Combine(FileSystem.AppDataDirectory, "splits.json");
    private List<SplitEvent>? events;

    private List<SplitEvent> Items => events ??= Load();

    public IReadOnlyList<SplitEvent> All => Items.OrderByDescending(e => e.Date).ToList();

    public SplitEvent? Find(Guid id) => Items.FirstOrDefault(e => e.Id == id);

    public void Add(SplitEvent splitEvent)
    {
        Items.Add(splitEvent);
        Save();
    }

    public void Delete(Guid id)
    {
        Items.RemoveAll(e => e.Id == id);
        Save();
    }

    public void Save()
    {
        var tempPath = filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(Items));
        File.Move(tempPath, filePath, overwrite: true);
    }

    public void Reset()
    {
        events = SeedData();
        Save();
    }

    private List<SplitEvent> Load()
    {
        if (File.Exists(filePath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<SplitEvent>>(File.ReadAllText(filePath));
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
        events = seeded;
        Save();
        return seeded;
    }

    private static SplitItem Shared(string name, decimal price, params string[] sharedBy) =>
        new() { Name = name, Price = price, SharedBy = sharedBy.ToList() };

    private static SplitItem Personal(string name, decimal price, string owner) =>
        new() { Name = name, Price = price, SharedBy = [owner], AiSuggested = true, SuggestedPersonal = true };

    private static List<SplitEvent> SeedData()
    {
        var me = AppState.UserName;
        return
        [
            new()
            {
                Name = "Mangal · Belgrad Ormanı",
                Date = DateTime.Today,
                People = [me, "Ali", "Veli", "Ayşe", "Can", "Zeynep"],
                Calculated = true,
                Receipts =
                [
                    new()
                    {
                        Merchant = "Migros", Category = "Market", Payer = "Ali",
                        Items =
                        [
                            Personal("Bira 6'lı", 210.00m, "Ali"),
                            Personal("Sigara", 90.00m, "Ali"),
                            Shared("Tavuk kanat 2 kg", 480.00m),
                            Shared("Mangal kömürü", 175.00m),
                            Shared("Kola 2,5 L × 3", 135.00m),
                            Shared("Çekirdek", 90.00m),
                            Shared("Ekmek 4 adet", 60.00m)
                        ]
                    },
                    new()
                    {
                        Merchant = "Manav", Category = "Manav", Payer = "Veli",
                        Items =
                        [
                            Shared("Domates 1,5 kg", 90.00m),
                            Shared("Sivri biber", 75.00m),
                            Shared("Soğan", 45.00m),
                            Shared("Mısır 4 adet", 150.00m),
                            Personal("Çilek", 60.00m, "Veli")
                        ]
                    },
                    new()
                    {
                        Merchant = "Şarküteri", Category = "Şarküteri", Payer = "Ayşe",
                        Items =
                        [
                            Shared("Rakı 70 cl", 560.00m, me, "Ali", "Veli", "Can"),
                            Shared("Beyaz peynir ve meze", 140.00m)
                        ]
                    }
                ]
            },
            new()
            {
                Name = "Kapadokya gezisi",
                Date = DateTime.Today.AddDays(-14),
                People = [me, "Ayşe", "Can", "Zeynep"],
                Calculated = true,
                Receipts =
                [
                    new() { Merchant = "Otel", Category = "Diğer", Payer = me, Items = [Shared("2 gece konaklama", 6000.00m)] },
                    new() { Merchant = "Akşam yemeği", Category = "Yemek", Payer = "Ayşe", Items = [Shared("Testi kebabı ve içecekler", 2140.00m)] },
                    new() { Merchant = "Shell", Category = "Diğer", Payer = "Can", Items = [Shared("Benzin", 800.00m)] }
                ]
            }
        ];
    }
}
