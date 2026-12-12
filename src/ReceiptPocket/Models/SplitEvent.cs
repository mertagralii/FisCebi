namespace ReceiptPocket.Models;

public sealed class SplitEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public List<string> People { get; set; } = [];
    public List<SplitReceipt> Receipts { get; set; } = [];
    public bool Calculated { get; set; }

    public decimal Total => Receipts.Sum(r => r.Total);

    public int PersonIndex(string name) => Math.Max(0, People.IndexOf(name));

    public IReadOnlyList<string> SharersOf(SplitItem item)
    {
        var sharers = item.SharedBy.Where(People.Contains).ToList();
        return sharers.Count == 0 ? People : sharers;
    }

    public bool IsPersonal(SplitItem item) => SharersOf(item).Count == 1 && People.Count > 1;
}

public sealed class SplitReceipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Merchant { get; set; } = "";
    public string Category { get; set; } = "Market";
    public string Payer { get; set; } = "";
    public List<SplitItem> Items { get; set; } = [];

    public decimal Total => Items.Sum(i => i.Price);
}

public sealed class SplitItem
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public List<string> SharedBy { get; set; } = [];
    public bool AiSuggested { get; set; }
    public bool SuggestedPersonal { get; set; }
}

public sealed record PersonBalance(string Name, decimal Paid, decimal Share)
{
    public decimal Net => Paid - Share;
}

public sealed record Transfer(string From, string To, decimal Amount);
