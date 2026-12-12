using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SettingsView : ContentView, ITabView
{
    private static readonly Color AssistantShare = Color.FromArgb("#5FB892");
    private static readonly Color CommentShare = Color.FromArgb("#B9DCCB");

    private readonly RootPage root;
    private readonly List<VisualElement> animated = [];

    public SettingsView(RootPage root)
    {
        this.root = root;
    }

    public void Refresh()
    {
        animated.Clear();
        var stack = Ui.Stack(12, new Thickness(16, 4, 16, 48));
        stack.Add(Track(BuildProfile()));
        stack.Add(Track(BuildTheme()));
        stack.Add(Track(BuildModels()));
        stack.Add(Track(BuildEffort()));
        stack.Add(Track(BuildUsage()));

        var reset = Ui.Button("Örnek verileri yeniden yükle", "refresh", ButtonKind.Secondary, async () =>
        {
            var confirmed = await root.DisplayAlertAsync("Veriler sıfırlansın mı?",
                "Bütün fişler, fotoğraflar ve ortak hesaplar silinip örnek verilerle değiştirilecek. Bu işlem geri alınamaz.", "Sıfırla", "Vazgeç");
            if (confirmed)
            {
                AppState.ResetData();
                root.ShowTab("home");
            }
        });
        reset.Margin = new Thickness(0, 4, 0, 0);
        stack.Add(Track(reset));

        var page = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        page.Add(Ui.TopBar("Ayarlar", leading: null), 0, 0);
        page.Add(Ui.Scroll(stack), 0, 1);
        Content = page;
    }

    public void Enter() => Motion.Enter(animated);

    private T Track<T>(T view) where T : VisualElement
    {
        animated.Add(view);
        return view;
    }

    private static Label SectionTitle(string text) => Ui.Text(text, 15, medium: true);

    private View BuildProfile()
    {
        var grid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(Ui.Avatar(AppState.UserName, 0, 44), 0, 0);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 1,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Caption("Adın"), Ui.Text(AppState.UserName, 16, medium: true) }
        }, 1, 0);
        grid.Add(new IconView("edit", 20, Theme.TextSecondary), 2, 0);
        var card = Ui.Card(grid, new Thickness(16, 14));
        SemanticProperties.SetDescription(card, "Adını değiştir");
        return Ui.OnTap(card, async () =>
        {
            var name = await root.DisplayPromptAsync("Adın", "Uygulamada sana bu adla hitap edilir.", "Kaydet", "Vazgeç",
                initialValue: AppState.UserName, maxLength: 24);
            if (name is not null)
            {
                AppState.UserName = name;
                Refresh();
            }
        });
    }

    private View BuildTheme()
    {
        var segment = Segment(
            [("Açık", "sun"), ("Koyu", "moon"), ("Sistem", "phone")],
            (int)AppSettings.ThemeMode,
            selected =>
            {
                var mode = (ThemeMode)selected;
                if (mode == AppSettings.ThemeMode)
                {
                    return;
                }

                AppSettings.ThemeMode = mode;
                App.ApplyTheme("settings");
            });
        return Ui.Card(new VerticalStackLayout { Spacing = 10, Children = { SectionTitle("Görünüm"), segment } }, new Thickness(16, 14));
    }

    private View BuildModels()
    {
        var status = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        _ = FillStatus(status);
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(SectionTitle("Yapay zekâ modeli"), 0, 0);
        header.Add(status, 1, 0);

        var stack = new VerticalStackLayout { Spacing = 0, Children = { header } };
        var current = AppSettings.Model;
        for (var i = 0; i < AppSettings.Models.Length; i++)
        {
            var model = AppSettings.Models[i];
            if (i > 0)
            {
                stack.Add(Ui.Divider());
            }

            stack.Add(ModelRow(model, model.Id == current.Id));
        }

        return Ui.Card(stack, new Thickness(16, 14, 16, 6));
    }

    private View ModelRow(AiModel model, bool selected)
    {
        var radio = new Border
        {
            WidthRequest = 22,
            HeightRequest = 22,
            StrokeShape = new Ellipse(),
            Stroke = new SolidColorBrush(selected ? Theme.Primary : Theme.CheckboxBorder),
            StrokeThickness = 2,
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Center,
            Content = selected
                ? new Ellipse { Fill = new SolidColorBrush(Theme.Primary), WidthRequest = 11, HeightRequest = 11, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
                : null
        };

        var name = new HorizontalStackLayout { Spacing = 6, Children = { Ui.Text(model.Name, 15, medium: true) } };
        if (model.Id == AppSettings.RecommendedModelId)
        {
            name.Add(Ui.AiTag("Önerilen"));
        }

        var grid = new Grid
        {
            MinimumHeightRequest = 58,
            Padding = new Thickness(0, 8),
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(radio, 0, 0);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children = { name, Ui.Caption(model.Description) }
        }, 1, 0);
        SemanticProperties.SetDescription(grid, $"{model.Name} modeli{(selected ? ", seçili" : "")}");
        return Ui.OnTap(grid, () =>
        {
            if (!selected)
            {
                AppSettings.Model = model;
                AppState.MonthComments.Clear();
                Refresh();
            }
        }, pressEffect: false);
    }

    private static async Task FillStatus(HorizontalStackLayout target)
    {
        var analyzer = await AnalyzerProvider.GetAsync();
        var color = analyzer.IsLive ? Theme.Primary : Theme.TextSecondary;
        if (analyzer.IsLive)
        {
            target.Add(new IconView("check", 14, color, 2.6f));
        }

        target.Add(Ui.Text(analyzer.IsLive ? "Bağlı" : "Demo modu", 12, color, medium: true));
    }

    private View BuildEffort()
    {
        var efforts = AppSettings.Efforts;
        var current = Array.FindIndex(efforts, e => e.Id == AppSettings.Effort.Id);
        var segment = Segment(efforts.Select(e => (e.Name, (string?)null)).ToArray(), current, selected =>
        {
            AppSettings.Effort = efforts[selected];
            Refresh();
        });
        var caption = Ui.Caption("Yüksek efor daha doğru ama daha yavaş ve pahalı.");
        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { new VerticalStackLayout { Spacing = 2, Children = { SectionTitle("Düşünme eforu"), caption } }, segment }
        }, new Thickness(16, 14));
    }

    private View BuildUsage()
    {
        var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var usage = UsageStore.ForMonth(month);

        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(SectionTitle("Bu ay kullanım"), 0, 0);
        header.Add(Ui.Caption(Theme.MonthTitle(month)), 1, 0);

        var stats = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        stats.Add(Stat("İstek", usage.Requests.ToString(Theme.Culture)), 0, 0);
        stats.Add(Stat("Token", FormatTokens(usage.TotalTokens)), 1, 0);
        stats.Add(Stat("Tahmini", "$" + usage.CostUsd.ToString(usage.CostUsd < 1 ? "0.000" : "0.00", Theme.Culture)), 2, 0);

        var stack = new VerticalStackLayout { Spacing = 10, Children = { header, stats } };
        var shares = new (AiFeature Feature, string Name, Color Color)[]
        {
            (AiFeature.Scan, "Fiş okuma", Theme.Primary),
            (AiFeature.Assistant, "Asistan", AssistantShare),
            (AiFeature.Comment, "Yorum", CommentShare)
        };

        if (usage.CostUsd > 0)
        {
            var bar = new Grid { HeightRequest = 6, ColumnSpacing = 0 };
            var legend = new HorizontalStackLayout { Spacing = 14 };
            var column = 0;
            foreach (var (feature, name, color) in shares)
            {
                var cost = usage.CostByFeature.GetValueOrDefault(feature.ToString());
                if (cost <= 0)
                {
                    continue;
                }

                var fraction = (double)(cost / usage.CostUsd);
                bar.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(fraction, GridUnitType.Star)));
                bar.Add(new BoxView { Color = color }, column++, 0);
                legend.Add(Ui.Text($"{name} %{fraction * 100:0}", 12, Theme.TextSecondary));
            }

            stack.Add(new Border
            {
                HeightRequest = 6,
                StrokeThickness = 0,
                StrokeShape = Ui.Rounded(3),
                BackgroundColor = Theme.Divider,
                Content = bar
            });
            stack.Add(legend);
        }
        else
        {
            stack.Add(Ui.Caption("Bu ay henüz yapay zekâ isteği yapılmadı."));
        }

        stack.Add(Ui.Text("Tutar, model fiyatlarına göre yaklaşık hesaplanır.", 12, Theme.TextMuted));
        return Ui.Card(stack, new Thickness(16, 14));
    }

    private static View Stat(string label, string value) => new VerticalStackLayout
    {
        Spacing = 1,
        Children = { Ui.Caption(label), Ui.MonoText(value, 18, bold: true) }
    };

    private static string FormatTokens(long tokens) => tokens switch
    {
        >= 1_000_000 => (tokens / 1_000_000d).ToString("0.0", Theme.Culture) + " M",
        >= 1_000 => (tokens / 1_000d).ToString("0.0", Theme.Culture) + " B",
        _ => tokens.ToString(Theme.Culture)
    };

    private static View Segment((string Text, string? Icon)[] options, int selected, Action<int> onSelect)
    {
        var grid = new Grid { ColumnSpacing = 4 };
        for (var i = 0; i < options.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var active = i == selected;
            var color = active ? Theme.Text : Theme.TextSecondary;
            var row = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            if (options[i].Icon is { } icon)
            {
                row.Add(new IconView(icon, 18, color, 2f));
            }

            row.Add(Ui.Text(options[i].Text, 14, color, medium: active));
            var button = new Border
            {
                HeightRequest = 40,
                BackgroundColor = active ? Theme.Surface : Colors.Transparent,
                StrokeThickness = 0,
                StrokeShape = Ui.Rounded(10),
                Content = row
            };
            if (active)
            {
                button.Shadow = new Shadow { Brush = new SolidColorBrush(Colors.Black), Opacity = 0.12f, Radius = 3, Offset = new Point(0, 1) };
            }

            SemanticProperties.SetDescription(button, options[i].Text + (active ? ", seçili" : ""));
            var index = i;
            grid.Add(Ui.OnTap(button, () => onSelect(index), pressEffect: false), i, 0);
        }

        return new Border
        {
            Padding = new Thickness(4),
            BackgroundColor = Theme.NeutralTint,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(13),
            Content = grid
        };
    }
}
