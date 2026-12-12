using System.Globalization;

namespace ReceiptPocket;

public static class Theme
{
    public static readonly Color Primary = Color.FromArgb("#0B6B4B");
    public static readonly Color PrimaryDark = Color.FromArgb("#0A4D37");
    public static readonly Color PrimaryTint = Color.FromArgb("#E8F3EE");
    public static readonly Color PrimaryTintText = Color.FromArgb("#2E5A48");
    public static readonly Color Mint = Color.FromArgb("#5FE0A5");
    public static readonly Color MintSoft = Color.FromArgb("#BFF0D6");
    public static readonly Color Peach = Color.FromArgb("#FFD3BF");
    public static readonly Color OnDarkMuted = Color.FromArgb("#B9DCCB");
    public static readonly Color OnDarkSoft = Color.FromArgb("#CFE6DB");
    public static readonly Color OnDarkGlass = Color.FromRgba(255, 255, 255, 31);
    public static readonly Color OnDarkLine = Color.FromRgba(255, 255, 255, 36);
    public static readonly Color OnDarkBubble = Color.FromRgba(255, 255, 255, 15);
    public static readonly Color PageBackground = Color.FromArgb("#F6F7F6");
    public static readonly Color Surface = Colors.White;
    public static readonly Color Text = Color.FromArgb("#111111");
    public static readonly Color TextSecondary = Color.FromArgb("#5E5E5E");
    public static readonly Color TextMuted = Color.FromArgb("#8A8A8A");
    public static readonly Color CardBorder = Color.FromArgb("#ECECEC");
    public static readonly Color Divider = Color.FromArgb("#F0F0F0");
    public static readonly Color InputBorder = Color.FromArgb("#D6D6D6");
    public static readonly Color Danger = Color.FromArgb("#B42318");
    public static readonly Color DangerTint = Color.FromArgb("#FDECEA");
    public static readonly Color WarningTint = Color.FromArgb("#FFF1E6");
    public static readonly Color WarningText = Color.FromArgb("#6B300A");
    public static readonly Color WarningStrong = Color.FromArgb("#8A3F0E");
    public static readonly Color WarningIcon = Color.FromArgb("#B4561F");
    public static readonly Color NeutralTint = Color.FromArgb("#F2F2F2");
    public static readonly Color NeutralIcon = Color.FromArgb("#444444");
    public static readonly Color CameraBackground = Color.FromArgb("#0E100F");
    public static readonly Color CameraFrame = Color.FromArgb("#1C1F1D");
    public static readonly Color CameraButton = Color.FromArgb("#2A2D2B");
    public static readonly Color Dim = Color.FromRgba(17, 17, 17, 128);

    public const string Sans = "sans-serif";
    public const string SansMedium = "sans-serif-medium";
    public const string Mono = "PlexMono";
    public const string MonoBold = "PlexMonoBold";

    public static readonly CultureInfo Culture = new("tr-TR");

    public static readonly string[] Categories = ["Market", "Yemek", "Ulaşım", "Fatura", "Giyim", "Diğer"];

    public static readonly string[] SplitCategories = ["Market", "Manav", "Şarküteri", "Yemek", "Diğer"];

    private static readonly Dictionary<string, (string Foreground, string Background)> CategoryPalette = new()
    {
        ["Market"] = ("#0B6B4B", "#E6F2EC"),
        ["Yemek"] = ("#B4561F", "#FBEDE4"),
        ["Ulaşım"] = ("#2F5D9B", "#E8EFF8"),
        ["Fatura"] = ("#7A4E8C", "#F2EAF5"),
        ["Giyim"] = ("#8A6D1F", "#F6F0E0"),
        ["Manav"] = ("#3F7A1E", "#ECF4E4"),
        ["Şarküteri"] = ("#A23B5A", "#F8E7ED"),
        ["Diğer"] = ("#5E5E5E", "#F0F0F0")
    };

    private static readonly (string Foreground, string Background)[] PersonPalette =
    [
        ("#0B6B4B", "#DDEFE6"),
        ("#2F5D9B", "#E1EAF6"),
        ("#B4561F", "#FBE6D8"),
        ("#7A4E8C", "#EFE3F3"),
        ("#7A5F14", "#F3EBD3"),
        ("#A23B5A", "#F6E0E7")
    ];

    public static Color CategoryColor(string category) =>
        Color.FromArgb(CategoryPalette.GetValueOrDefault(category, CategoryPalette["Diğer"]).Foreground);

    public static Color CategoryTint(string category) =>
        Color.FromArgb(CategoryPalette.GetValueOrDefault(category, CategoryPalette["Diğer"]).Background);

    public static string CategoryIcon(string category) =>
        CategoryPalette.ContainsKey(category) ? category : "Diğer";

    public static (Color Foreground, Color Background) PersonColors(int index)
    {
        var entry = PersonPalette[Math.Abs(index) % PersonPalette.Length];
        return (Color.FromArgb(entry.Foreground), Color.FromArgb(entry.Background));
    }

    public static string Money(decimal amount) => amount.ToString("N2", Culture);

    public static string MonthTitle(DateTime month) => month.ToString("MMMM yyyy", Culture);

    public static string ShortDate(DateTime date) => date.ToString("d MMMM", Culture);

    public static string LongDate(DateTime date, bool hasTime) =>
        hasTime ? date.ToString("d MMMM yyyy, HH:mm", Culture) : date.ToString("d MMMM yyyy", Culture);

    public static string DayLabel(DateTime date, bool hasTime)
    {
        var time = hasTime ? " " + date.ToString("HH:mm", Culture) : "";
        if (date.Date == DateTime.Today)
        {
            return "Bugün" + time;
        }

        if (date.Date == DateTime.Today.AddDays(-1))
        {
            return "Dün" + time;
        }

        return date.ToString("d MMM", Culture);
    }

    public static bool TryParseAmount(string? text, out decimal amount)
    {
        amount = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var cleaned = text.Trim().Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "");
        var lastDot = cleaned.LastIndexOf('.');
        if (!cleaned.Contains(',') && lastDot >= 0 && cleaned.Length - lastDot - 1 <= 2)
        {
            cleaned = cleaned[..lastDot].Replace(".", "") + "," + cleaned[(lastDot + 1)..];
        }

        return decimal.TryParse(cleaned, NumberStyles.Number, Culture, out amount) && amount >= 0;
    }

    public static string Dative(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return trimmed;
        }

        const string backVowels = "aıouAIOU";
        const string frontVowels = "eiöüEİÖÜ";
        var suffixVowel = 'e';
        for (var i = trimmed.Length - 1; i >= 0; i--)
        {
            if (backVowels.Contains(trimmed[i]))
            {
                suffixVowel = 'a';
                break;
            }

            if (frontVowels.Contains(trimmed[i]))
            {
                suffixVowel = 'e';
                break;
            }
        }

        var endsWithVowel = backVowels.Contains(trimmed[^1]) || frontVowels.Contains(trimmed[^1]);
        return $"{trimmed}'{(endsWithVowel ? "y" : "")}{suffixVowel}";
    }
}
