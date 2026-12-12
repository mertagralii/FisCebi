using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SummaryView : ContentView, ITabView
{
    private readonly RootPage root;
    private readonly List<VisualElement> animated = [];
    private readonly List<BoxView> bars = [];
    private DonutView? donut;
    private VerticalStackLayout? commentBody;
    private Label? commentTitle;
    private int requestVersion;

    public SummaryView(RootPage root)
    {
        this.root = root;
    }

    public void Refresh()
    {
        StopPulses();
        animated.Clear();
        bars.Clear();
        var month = AppState.Month;
        var current = ReceiptStore.Instance.ForMonth(month);
        var previous = ReceiptStore.Instance.ForMonth(month.AddMonths(-1));

        var stack = Ui.Stack(14, new Thickness(16, 0, 16, 48));
        stack.Add(Track(BuildOverview(current, previous)));
        if (current.Count > 0)
        {
            stack.Add(Track(BuildStrip(current)));
        }

        stack.Add(Track(BuildComment()));
        stack.Add(Track(BuildCategories(current, previous)));

        var page = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        page.Add(BuildHeader(), 0, 0);
        page.Add(Ui.Scroll(stack), 0, 1);
        Content = page;

        donut?.ShowComplete();
        LoadComment(month, current, previous, force: false);
    }

    public void Enter()
    {
        Motion.Enter(animated);
        donut?.AnimateIn();
        for (var i = 0; i < bars.Count; i++)
        {
            var bar = bars[i];
            bar.ScaleX = 0;
            _ = AnimateBar(bar, 250 + i * 70);
        }
    }

    private static async Task AnimateBar(BoxView bar, int delay)
    {
        await Task.Delay(delay);
        await Motion.Run(bar, "grow", t => bar.ScaleX = t, 600);
    }

    private T Track<T>(T view) where T : VisualElement
    {
        animated.Add(view);
        return view;
    }

    private View BuildHeader()
    {
        var grid = new Grid
        {
            HeightRequest = 60,
            Padding = new Thickness(20, 0, 16, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(Ui.Text("Aylık özet", 19, medium: true), 0, 0);
        var pill = new Border
        {
            HeightRequest = 34,
            Padding = new Thickness(12, 0, 10, 0),
            BackgroundColor = Theme.Surface,
            Stroke = new SolidColorBrush(Theme.InputBorder),
            StrokeThickness = 1,
            StrokeShape = Ui.Rounded(17),
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Text(Theme.MonthTitle(AppState.Month), 13, medium: true), new IconView("chevD", 16) }
            }
        };
        grid.Add(Ui.OnTap(pill, root.PickMonthAsync), 1, 0);
        return grid;
    }

    private View BuildOverview(IReadOnlyList<Receipt> current, IReadOnlyList<Receipt> previous)
    {
        var total = current.Sum(r => r.Total);
        var previousTotal = previous.Sum(r => r.Total);
        var segments = total == 0
            ? new List<(Color, double)>()
            : current.GroupBy(r => r.Category)
                .OrderByDescending(g => g.Sum(r => r.Total))
                .Select(g => (Theme.CategoryColor(g.Key), (double)(g.Sum(r => r.Total) / total)))
                .ToList();

        donut = new DonutView(segments);
        var center = new VerticalStackLayout
        {
            Spacing = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Centered(Ui.Caption("Toplam")),
                Centered(Ui.MonoText(Theme.Money(total), total >= 10000 ? 17 : 20, bold: true)),
                Centered(Ui.Caption($"TL · {current.Count} fiş"))
            }
        };
        var chart = new Grid { WidthRequest = 168, HeightRequest = 168, Children = { donut, center } };

        var days = AppState.Month.Year == DateTime.Today.Year && AppState.Month.Month == DateTime.Today.Month
            ? DateTime.Today.Day
            : DateTime.DaysInMonth(AppState.Month.Year, AppState.Month.Month);

        View change;
        if (previousTotal == 0)
        {
            change = Ui.Text("-", 15, medium: true);
        }
        else
        {
            var percent = (total - previousTotal) / previousTotal * 100;
            var up = percent > 0;
            var color = up ? Theme.Danger : Theme.Primary;
            change = new HorizontalStackLayout
            {
                Spacing = 3,
                Children = { new IconView(up ? "up" : "down", 14, color, 2.6f), Ui.Text($"%{Math.Abs(percent):0}", 15, color, medium: true) }
            };
        }

        var stats = new VerticalStackLayout
        {
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                StatBlock("Geçen ay", Left(Ui.Money(previousTotal, 15))),
                StatBlock("Değişim", change),
                StatBlock("Günlük ort.", Left(Ui.Money(total / Math.Max(1, days), 15)))
            }
        };

        var grid = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(chart, 0, 0);
        grid.Add(stats, 1, 0);
        return Ui.Card(grid, new Thickness(14, 16));
    }

    private static View Centered(Label label)
    {
        label.HorizontalOptions = LayoutOptions.Center;
        return label;
    }

    private static Label Left(Label label)
    {
        label.HorizontalOptions = LayoutOptions.Start;
        return label;
    }

    private static View StatBlock(string title, View value) => new VerticalStackLayout
    {
        Spacing = 1,
        Children = { Ui.Caption(title), value }
    };

    private View BuildComment()
    {
        commentTitle = Ui.Text("Yapay zekâ yorumu", 14, Theme.PrimaryStrongText, medium: true);
        var header = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        header.Add(Ui.IconTile("bulb", Colors.White, Theme.Primary, 32, 10, 18), 0, 0);
        header.Add(commentTitle, 1, 0);
        header.Add(Ui.IconButton("refresh", () =>
        {
            var month = AppState.Month;
            LoadComment(month, ReceiptStore.Instance.ForMonth(month), ReceiptStore.Instance.ForMonth(month.AddMonths(-1)), force: true);
            return Task.CompletedTask;
        }, Theme.Primary, 36, 20), 2, 0);

        commentBody = new VerticalStackLayout { Spacing = 8 };
        return Ui.Panel(new VerticalStackLayout { Spacing = 10, Children = { header, commentBody } }, Theme.PrimaryTint,
            new Thickness(16, 12, 10, 16), 18);
    }

    private void LoadComment(DateTime month, IReadOnlyList<Receipt> current, IReadOnlyList<Receipt> previous, bool force)
    {
        if (!force && AppState.MonthComments.TryGetValue(month, out var cached))
        {
            ShowComment(cached);
            return;
        }

        ShowCommentLoading();
        var version = ++requestVersion;
        _ = FetchComment(month, current, previous, version);
    }

    private async Task FetchComment(DateTime month, IReadOnlyList<Receipt> current, IReadOnlyList<Receipt> previous, int version)
    {
        string text;
        try
        {
            var analyzer = await AnalyzerProvider.GetAsync();
            text = await analyzer.SummarizeMonthAsync(current, previous);
            AppState.MonthComments[month] = text;
        }
        catch (Exception ex)
        {
            text = ex.Message;
        }

        if (version == requestVersion && AppState.Month == month)
        {
            ShowComment(text);
        }
    }

    private void ShowCommentLoading()
    {
        if (commentBody is null || commentTitle is null)
        {
            return;
        }

        commentTitle.Text = "Yorum hazırlanıyor…";
        StopPulses();
        commentBody.Clear();
        foreach (var width in new[] { 1.0, 0.92, 0.6 })
        {
            var line = new BoxView
            {
                HeightRequest = 13,
                CornerRadius = 6,
                Color = Theme.PrimaryTintLine,
                HorizontalOptions = LayoutOptions.Start,
                WidthRequest = 300 * width
            };
            commentBody.Add(line);
            Motion.Pulse(line);
        }
    }

    private void ShowComment(string text)
    {
        if (commentBody is null || commentTitle is null)
        {
            return;
        }

        commentTitle.Text = "Yapay zekâ yorumu";
        StopPulses();
        commentBody.Clear();
        var label = Ui.Text(text, 15, Theme.PrimaryTintBody);
        label.LineHeight = 1.3;
        commentBody.Add(label);
        _ = Motion.FadeIn(label, 300);
    }

    private void StopPulses()
    {
        foreach (var child in commentBody?.Children.OfType<VisualElement>() ?? [])
        {
            Motion.Stop(child, "pulse");
        }
    }

    private View BuildStrip(IReadOnlyList<Receipt> current)
    {
        var header = new Grid
        {
            Padding = new Thickness(0, 0, 16, 10),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var isCurrentMonth = AppState.Month.Year == DateTime.Today.Year && AppState.Month.Month == DateTime.Today.Month;
        var stripTitle = isCurrentMonth ? "Bu ayın fişleri" : $"{Theme.MonthTitle(AppState.Month)} fişleri";
        header.Add(Ui.Text($"{stripTitle} · {current.Count}", 13, Theme.TextSecondary, medium: true), 0, 0);
        var all = Ui.Text("Tümü", 13, Theme.Primary, medium: true);
        header.Add(Ui.OnTap(new ContentView { Content = all, Padding = new Thickness(12, 4, 0, 4) },
            () => root.OpenAsync(new ArchivePage(AppState.Month, null))), 1, 0);

        var row = new HorizontalStackLayout { Spacing = 10, Padding = new Thickness(0, 0, 16, 0) };
        for (var i = 0; i < current.Count; i++)
        {
            var receipt = current[i];
            var index = i;
            var name = Ui.Text(receipt.Merchant, 13, medium: true);
            name.LineBreakMode = LineBreakMode.TailTruncation;
            var amount = Ui.Money(receipt.Total, 12, Theme.TextSecondary);
            amount.HorizontalOptions = LayoutOptions.Start;
            var item = new VerticalStackLayout
            {
                WidthRequest = 96,
                Spacing = 6,
                Children = { ReceiptVisual.Frame(receipt, 118, 84, 5.6, 12), name, amount }
            };
            SemanticProperties.SetDescription(item, $"{receipt.Merchant} fişi");
            row.Add(Ui.OnTap(new ContentView { Content = item }, () => root.OpenAsync(new PhotoViewerPage(current, index))));
        }

        var scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = row
        };
        return Ui.Card(new VerticalStackLayout { Spacing = 0, Children = { header, scroll } }, new Thickness(16, 14, 0, 14));
    }

    private View BuildCategories(IReadOnlyList<Receipt> current, IReadOnlyList<Receipt> previous)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        stack.Add(new Label
        {
            Text = "Kategoriler · dokun, fişleri gör",
            FontSize = 13,
            FontFamily = Theme.SansMedium,
            TextColor = Theme.TextSecondary,
            Margin = new Thickness(0, 0, 0, 4)
        });

        var groups = current.GroupBy(r => r.Category)
            .Select(g => (Category: g.Key, Total: g.Sum(r => r.Total)))
            .OrderByDescending(g => g.Total)
            .ToList();

        if (groups.Count == 0)
        {
            stack.Add(Ui.Text("Bu ay kayıtlı fiş yok.", 15, Theme.TextSecondary));
            return Ui.Card(stack, new Thickness(16, 14));
        }

        var max = groups.Max(g => g.Total);
        for (var i = 0; i < groups.Count; i++)
        {
            var (category, amount) = groups[i];
            var previousAmount = previous.Where(r => r.Category == category).Sum(r => r.Total);
            if (i > 0)
            {
                stack.Add(Ui.Divider());
            }

            stack.Add(CategoryRow(category, amount, max == 0 ? 0 : (double)(amount / max), previousAmount));
        }

        return Ui.Card(stack, new Thickness(16, 14, 16, 6));
    }

    private View CategoryRow(string category, decimal amount, double fraction, decimal previousAmount)
    {
        var fill = new BoxView { Color = Theme.CategoryColor(category), CornerRadius = 3, HeightRequest = 5, AnchorX = 0 };
        bars.Add(fill);
        var track = new Grid
        {
            HeightRequest = 5,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(Math.Max(0.02, fraction), GridUnitType.Star)),
                new ColumnDefinition(new GridLength(Math.Max(0, 1 - fraction), GridUnitType.Star))
            }
        };
        var background = new BoxView { Color = Theme.Divider, CornerRadius = 3, HeightRequest = 5 };
        Grid.SetColumnSpan(background, 2);
        track.Add(background);
        track.Add(fill, 0, 0);

        string deltaText;
        Color deltaColor;
        string? deltaIcon = null;
        if (previousAmount == 0)
        {
            deltaText = "Yeni";
            deltaColor = Theme.Danger;
        }
        else
        {
            var percent = (amount - previousAmount) / previousAmount * 100;
            var up = percent > 0;
            deltaText = $"{(up ? "+" : "-")}%{Math.Abs(percent):0}";
            deltaColor = up ? Theme.Danger : Theme.Primary;
            deltaIcon = up ? "up" : "down";
        }

        var delta = new HorizontalStackLayout { Spacing = 2, HorizontalOptions = LayoutOptions.End };
        if (deltaIcon is not null)
        {
            delta.Add(new IconView(deltaIcon, 12, deltaColor, 2.6f));
        }

        delta.Add(Ui.Text(deltaText, 12, deltaColor, medium: true));

        var grid = new Grid
        {
            HeightRequest = 58,
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(96)),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(Ui.Tile(category, 38, 12, 20), 0, 0);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text(category, 15, medium: true), track }
        }, 1, 0);
        var amountLabel = Ui.Money(amount, 15, currency: false);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End,
            Children = { amountLabel, delta }
        }, 2, 0);
        grid.Add(new IconView("chevR", 18, Theme.ChevronMuted, 2f), 3, 0);
        SemanticProperties.SetDescription(grid, $"{category} fişleri");
        return Ui.OnTap(grid, () => root.OpenAsync(new ArchivePage(AppState.Month, category)));
    }
}
