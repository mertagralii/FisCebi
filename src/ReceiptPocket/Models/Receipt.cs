namespace ReceiptPocket.Models;

public sealed class Receipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Merchant { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public decimal Total { get; set; }
    public string Category { get; set; } = "Diğer";
    public List<ReceiptItem> Items { get; set; } = [];

    public string Subtitle => $"{Category} · {Date.ToString("d MMM", Theme.Culture)}";
    public string TotalText => Theme.Money(Total);
}

public sealed class ReceiptItem
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
