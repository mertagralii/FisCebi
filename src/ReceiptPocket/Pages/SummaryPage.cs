using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SummaryPage : ContentPage
{
    private readonly Label commentLabel = new() { FontSize = 15, TextColor = Theme.Text, LineHeight = 1.3 };
    private readonly ActivityIndicator spinner = new() { Color = Theme.Primary, IsRunning = true };
    private readonly DateTime month = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public SummaryPage()
    {
        Title = "Aylık özet";
        BackgroundColor = Theme.Surface;

        var current = ReceiptStore.Instance.ForMonth(month);
        var total = current.Sum(r => r.Total);

        var categories = new VerticalStackLayout { Spacing = 14 };
        foreach (var group in current.GroupBy(r => r.Category).OrderByDescending(g => g.Sum(r => r.Total)))
        {
            var amount = group.Sum(r => r.Total);
            var share = total == 0 ? 0 : (double)(amount / total);
            categories.Children.Add(CategoryRow(group.Key, amount, share));
        }

        var refreshButton = Theme.SecondaryButton("Yorumu yenile");
        refreshButton.Clicked += async (_, _) => await LoadCommentAsync();

        var commentCard = new Border
        {
            Stroke = Theme.Border,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            BackgroundColor = Theme.PrimaryTint,
            Padding = new Thickness(16),
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    new Label { Text = "Yapay zekâ yorumu", FontFamily = Theme.MediumFont, FontSize = 14, TextColor = Theme.Primary },
                    spinner,
                    commentLabel
                }
            }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 32),
                Spacing = 18,
                Children =
                {
                    new VerticalStackLayout
                    {
                        Spacing = 2,
                        Children =
                        {
                            Theme.Caption(Theme.MonthTitle(month)),
                            new Label { Text = $"{Theme.Money(total)} TL", FontFamily = Theme.MonoFont, FontSize = 30, TextColor = Theme.Text },
                            Theme.Caption($"{current.Count} fiş")
                        }
                    },
                    categories,
                    commentCard,
                    refreshButton
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadCommentAsync();
    }

    private async Task LoadCommentAsync()
    {
        spinner.IsRunning = true;
        spinner.IsVisible = true;
        commentLabel.Text = "";
        try
        {
            var analyzer = await AnalyzerProvider.GetAsync();
            commentLabel.Text = await analyzer.SummarizeMonthAsync(
                ReceiptStore.Instance.ForMonth(month),
                ReceiptStore.Instance.ForMonth(month.AddMonths(-1)));
        }
        catch (Exception ex)
        {
            commentLabel.Text = $"Yorum alınamadı: {ex.Message}";
        }
        finally
        {
            spinner.IsRunning = false;
            spinner.IsVisible = false;
        }
    }

    private static View CategoryRow(string category, decimal amount, double share)
    {
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(new Label { Text = $"{category}  ·  %{share * 100:0}", FontSize = 15, TextColor = Theme.Text }, 0, 0);
        header.Add(new Label { Text = Theme.Money(amount), FontFamily = Theme.MonoFont, FontSize = 15, TextColor = Theme.Text }, 1, 0);

        var filled = Math.Clamp(share, 0.02, 1.0);
        var fill = new Grid { HeightRequest = 8 };
        fill.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(filled, GridUnitType.Star)));
        fill.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Math.Max(1 - filled, 0.0001), GridUnitType.Star)));
        fill.Add(new BoxView { Color = Theme.CategoryColor(category), CornerRadius = 4 }, 0, 0);

        var bar = new Grid { HeightRequest = 8 };
        bar.Add(new BoxView { Color = Theme.SurfaceAlt, CornerRadius = 4 });
        bar.Add(fill);

        return new VerticalStackLayout { Spacing = 6, Children = { header, bar } };
    }
}
