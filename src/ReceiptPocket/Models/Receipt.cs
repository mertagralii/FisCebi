namespace ReceiptPocket.Models;

public sealed class Receipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Merchant { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public bool HasTime { get; set; }
    public decimal Total { get; set; }
    public string Category { get; set; } = "Diğer";
    public string Payment { get; set; } = "";
    public bool ReadByAi { get; set; }
    public List<ReceiptItem> Items { get; set; } = [];

    public Receipt Clone() => new()
    {
        Id = Id,
        Merchant = Merchant,
        Date = Date,
        HasTime = HasTime,
        Total = Total,
        Category = Category,
        Payment = Payment,
        ReadByAi = ReadByAi,
        Items = Items.Select(i => new ReceiptItem { Name = i.Name, Price = i.Price }).ToList()
    };
}

public sealed class ReceiptItem
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
