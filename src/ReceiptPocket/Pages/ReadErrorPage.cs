using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;

namespace ReceiptPocket.Pages;

public sealed class ReadErrorPage : AppPage
{
    private readonly ScanTarget target;
    private readonly List<VisualElement> animated = [];
    private readonly Border errorMark;

    public ReadErrorPage(byte[] photo, ScanTarget target, string? message)
    {
        this.target = target;

        var thumb = Ui.PhotoThumb(photo, 150, 206);
        thumb.Opacity = 0.45;
        thumb.Margin = new Thickness(12, 12, 12, 0);
        var backdrop = new Border
        {
            BackgroundColor = Color.FromArgb("#EDEDED"),
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(8),
            Margin = new Thickness(12, 12, 12, 0)
        };
        errorMark = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            BackgroundColor = Theme.Danger,
            Stroke = new SolidColorBrush(Colors.White),
            StrokeThickness = 4,
            StrokeShape = new Ellipse(),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Content = new IconView("close", 18, Colors.White, 3f)
        };
        var preview = new Grid
        {
            WidthRequest = 174,
            HeightRequest = 218,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 0, 10),
            Children = { backdrop, thumb, errorMark }
        };

        var title = Ui.Text("Fiş okunamadı", 20, medium: true);
        title.HorizontalOptions = LayoutOptions.Center;
        var description = Ui.Text(message ?? (target.IsSplit ? "Yapay zekâ fişte kalem bulamadı." : "Yapay zekâ mağaza adını ve toplam tutarı bulamadı."), 14, Theme.TextSecondary);
        description.HorizontalTextAlignment = TextAlignment.Center;

        var hero = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { preview, title, description }
        }, new Thickness(20, 22));

        var tips = new VerticalStackLayout { Spacing = 0 };
        tips.Add(new Label
        {
            Text = "Olası nedenler",
            FontSize = 13,
            FontFamily = Theme.SansMedium,
            TextColor = Theme.TextSecondary,
            Margin = new Thickness(0, 4, 0, 2)
        });
        var reasons = new[]
        {
            ("blur", "Fotoğraf bulanık", "Telefonu sabit tut ve odaklanmasını bekle."),
            ("sun", "Işık yetersiz", "Aydınlık bir yerde ya da flaşla çek."),
            ("crop", "Toplam satırı görünmüyor", "Fişin tamamı çerçeveye sığsın.")
        };
        for (var i = 0; i < reasons.Length; i++)
        {
            var (icon, heading, detail) = reasons[i];
            if (i > 0)
            {
                tips.Add(Ui.Divider());
            }

            var row = new Grid
            {
                Padding = new Thickness(0, 12),
                ColumnSpacing = 12,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            row.Add(Ui.IconTile(icon, Theme.NeutralIcon, Color.FromArgb("#F4F4F4")), 0, 0);
            row.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children = { Ui.Text(heading, 15, medium: true), Ui.Caption(detail) }
            }, 1, 0);
            tips.Add(row);
        }

        var tipsCard = Ui.Card(tips, new Thickness(16, 10, 16, 4));

        var body = Ui.Stack(16, new Thickness(16, 4, 16, 20));
        body.Add(hero);
        body.Add(tipsCard);
        animated.Add(hero);
        animated.Add(tipsCard);

        if (!target.IsSplit)
        {
            var manualGrid = new Grid
            {
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            manualGrid.Add(Ui.IconTile("pen", Theme.Primary, Theme.PrimaryTint), 0, 0);
            manualGrid.Add(Ui.Text("Bilgileri elle gir", 15, medium: true), 1, 0);
            manualGrid.Add(new IconView("chevR", 20, Theme.TextSecondary), 2, 0);
            var manual = new Border
            {
                BackgroundColor = Theme.Surface,
                Stroke = new SolidColorBrush(Color.FromArgb("#C9C9C9")),
                StrokeThickness = 1,
                StrokeDashArray = [4, 3],
                StrokeShape = Ui.Rounded(16),
                Padding = new Thickness(16, 14),
                Content = manualGrid
            };
            Ui.OnTap(manual, () => ReplaceWithAsync(new ReceiptEditPage(null)));
            body.Add(manual);
            animated.Add(manual);
        }

        SetLayout(
            Ui.TopBar("Fiş ekle", leading: "close", onLeading: () => Navigation.PopAsync()),
            Ui.Scroll(body),
            Ui.Footer(
                (Ui.Button("Galeri", "image", ButtonKind.Secondary, () => RetryAsync(fromCamera: false)), 124),
                (Ui.Button("Tekrar çek", "camera", ButtonKind.Primary, () => RetryAsync(fromCamera: true)), 0)));
    }

    protected override void OnFirstAppearing()
    {
        Motion.Enter(animated);
        _ = Motion.Pop(errorMark, 420);
    }

    private async Task RetryAsync(bool fromCamera)
    {
        var photo = await ScanFlow.GetPhotoAsync(this, fromCamera);
        if (photo is not null)
        {
            await ScanFlow.StartReadingAsync(this, photo, target);
        }
    }
}
