using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ArchivePage : AppPage
{
    private readonly DateTime month;
    private string? category;
    private readonly List<VisualElement> animated = [];

    public ArchivePage(DateTime month, string? category)
    {
        this.month = month;
        this.category = category;
    }

    protected override void OnAppearing()
    {
        Build();
        base.OnAppearing();
    }

    protected override void OnFirstAppearing() => Motion.Enter(animated);

    private void Build()
    {
        animated.Clear();
        var all = ReceiptStore.Instance.ForMonth(month);
        if (category is not null && all.All(r => r.Category != category))
        {
            category = null;
        }

        var shown = all.Where(r => category is null || r.Category == category).ToList();
        var isCurrentMonth = month.Year == DateTime.Today.Year && month.Month == DateTime.Today.Month;
        var title = category is not null ? $"{category} fişleri" : isCurrentMonth ? "Bu ayın fişleri" : $"{Theme.MonthTitle(month)} fişleri";
        var subtitle = $"{Theme.MonthTitle(month)} · {shown.Count} fiş · {Theme.Money(shown.Sum(r => r.Total))} TL";

        var chips = new HorizontalStackLayout { Spacing = 0, Padding = new Thickness(16, 0, 8, 4) };
        chips.Add(Ui.Chip("Tümü", null, null, category is null, () => Select(null)));
        foreach (var group in all.GroupBy(r => r.Category).OrderByDescending(g => g.Sum(r => r.Total)))
        {
            var key = group.Key;
            chips.Add(Ui.Chip($"{key} {group.Count()}", Theme.CategoryIcon(key), Theme.CategoryColor(key), category == key, () => Select(key)));
        }

        var chipScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = chips
        };

        var grid = new Grid
        {
            ColumnSpacing = 12,
            RowSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        for (var i = 0; i < shown.Count; i++)
        {
            if (i % 2 == 0)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            var card = Card(shown, i);
            animated.Add(card);
            grid.Add(card, i % 2, i / 2);
        }

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));
        if (shown.Count == 0)
        {
            body.Add(Ui.Text("Bu ay kayıtlı fiş yok.", 15, Theme.TextSecondary));
        }
        else
        {
            body.Add(grid);
        }

        if (BuildHint(all) is { } hint)
        {
            animated.Add(hint);
            body.Add(hint);
        }

        var header = new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                Ui.TopBar(title, subtitle, onLeading: () => Navigation.PopAsync()),
                chipScroll
            }
        };
        SetLayout(header, Ui.Scroll(body), null);
    }

    private Task Select(string? key)
    {
        category = key;
        Build();
        Motion.Enter(animated, 40);
        return Task.CompletedTask;
    }

    private View Card(IReadOnlyList<Receipt> list, int index)
    {
        var receipt = list[index];
        var amount = Ui.Money(receipt.Total, 15);
        amount.HorizontalOptions = LayoutOptions.Start;
        amount.Margin = new Thickness(0, 4, 0, 0);
        var name = Ui.Text(receipt.Merchant, 15, medium: true);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        var info = new VerticalStackLayout
        {
            Spacing = 2,
            Padding = new Thickness(12, 10, 12, 12),
            Children = { name, Ui.Caption($"{receipt.Category} · {Theme.ShortDate(receipt.Date)}"), amount }
        };
        var content = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { ReceiptVisual.Frame(receipt, 196, 128, 7.4, 0, alignTop: true, zoomBadge: true), info }
        };
        var card = Ui.Card(content, new Thickness(0));
        SemanticProperties.SetDescription(card, $"{receipt.Merchant} fişi");
        return Ui.OnTap(card, () => PushAsync(new PhotoViewerPage(list, index)));
    }

    private View? BuildHint(IReadOnlyList<Receipt> current)
    {
        var previous = ReceiptStore.Instance.ForMonth(month.AddMonths(-1));
        var now = current.Where(r => category is null || r.Category == category).Sum(r => r.Total);
        var before = previous.Where(r => category is null || r.Category == category).Sum(r => r.Total);
        if (now == 0 || before == 0)
        {
            return null;
        }

        var percent = (now - before) / before * 100;
        var subject = category is null ? "Harcamaların" : $"{category} fişlerin";
        var direction = percent >= 0 ? "arttı" : "azaldı";
        var sentence = $"{subject} geçen aya göre %{Math.Abs(percent):0} {direction}.";
        var monthName = Theme.MonthTitle(month);
        var question = category is null
            ? $"{monthName} harcamalarım bir önceki aya göre neden farklı?"
            : $"{monthName} {category} harcamalarım bir önceki aya göre neden değişti?";

        var text = new Label
        {
            FontSize = 14,
            VerticalOptions = LayoutOptions.Center,
            FormattedText = new FormattedString
            {
                Spans =
                {
                    new Span { Text = sentence + " ", TextColor = Theme.PrimaryTintBody, FontFamily = Theme.Sans },
                    new Span { Text = "Asistana sor", TextColor = Theme.Primary, FontFamily = Theme.SansMedium }
                }
            }
        };
        var row = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        row.Add(new IconView("sparkle", 20, Theme.Primary, 2f), 0, 0);
        row.Add(text, 1, 0);
        var panel = Ui.Panel(row, Theme.PrimaryTint, new Thickness(14, 12), 14);
        return Ui.OnTap(panel, () => PushAsync(new AssistantPage(question)));
    }
}
