using System.Globalization;

namespace ReceiptPocket;

public static class Theme
{
    public static readonly Color Primary = Color.FromArgb("#0B6B4B");
    public static readonly Color PrimaryTint = Color.FromArgb("#E8F3EE");
    public static readonly Color Surface = Color.FromArgb("#FFFFFF");
    public static readonly Color SurfaceAlt = Color.FromArgb("#F5F5F5");
    public static readonly Color Text = Color.FromArgb("#111111");
    public static readonly Color TextSecondary = Color.FromArgb("#5E5E5E");
    public static readonly Color Border = Color.FromArgb("#E4E4E4");
    public static readonly Color Danger = Color.FromArgb("#B42318");

    public const string MonoFont = "monospace";
    public const string MediumFont = "sans-serif-medium";

    public static readonly CultureInfo Culture = new("tr-TR");

    public static readonly string[] Categories = ["Market", "Yemek", "Ulaşım", "Fatura", "Giyim", "Diğer"];

    public static Color CategoryColor(string category) => category switch
    {
        "Market" => Color.FromArgb("#0B6B4B"),
        "Yemek" => Color.FromArgb("#B4561F"),
        "Ulaşım" => Color.FromArgb("#2F5D9B"),
        "Fatura" => Color.FromArgb("#7A4E8C"),
        "Giyim" => Color.FromArgb("#8A6D1F"),
        _ => Color.FromArgb("#6B6B6B")
    };

    public static string Money(decimal amount) => amount.ToString("N2", Culture);

    public static string MonthTitle(DateTime month) => month.ToString("MMMM yyyy", Culture);

    public static Button PrimaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Primary,
        TextColor = Colors.White,
        FontFamily = MediumFont,
        FontSize = 16,
        CornerRadius = 6,
        HeightRequest = 52
    };

    public static Button SecondaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Surface,
        TextColor = Text,
        BorderColor = Border,
        BorderWidth = 1,
        FontFamily = MediumFont,
        FontSize = 15,
        CornerRadius = 6,
        HeightRequest = 52
    };

    public static Label Caption(string text) => new()
    {
        Text = text,
        FontSize = 13,
        TextColor = TextSecondary
    };
}
