using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ReviewPage : AppPage
{
    private readonly Receipt draft;
    private readonly byte[] photo;
    private readonly ReceiptForm form;
    private readonly List<VisualElement> animated = [];

    public ReviewPage(Receipt draft, byte[] photo)
    {
        this.draft = draft;
        this.photo = photo;
        form = new ReceiptForm(draft, aiTags: true, editableItems: false);

        var thumb = Ui.PhotoThumb(photo, 44, 60, 6);
        var bannerGrid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        bannerGrid.Add(thumb, 0, 0);
        bannerGrid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Text("Yapay zekâ doldurdu", 15, Theme.PrimaryStrongText, medium: true),
                Ui.Text("AI etiketli alanları kontrol et.", 13, Theme.PrimaryTintText)
            }
        }, 1, 0);
        var banner = Ui.Panel(bannerGrid, Theme.PrimaryTint);

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));
        body.Add(banner);
        animated.Add(banner);
        foreach (var section in form.Sections)
        {
            body.Add(section);
            animated.Add(section);
        }

        SetLayout(
            Ui.TopBar("Fişi kontrol et", leading: "close", onLeading: () => Navigation.PopAsync()),
            Ui.Scroll(body),
            Ui.Footer((Ui.Button("Kaydet", "check", ButtonKind.Primary, SaveAsync), 0)));
    }

    protected override void OnFirstAppearing() => Motion.Enter(animated);

    private async Task SaveAsync()
    {
        if (!form.TryApply(draft))
        {
            return;
        }

        PhotoStore.Save(draft.Id, photo);
        ReceiptStore.Instance.Add(draft);
        AppState.Month = new DateTime(draft.Date.Year, draft.Date.Month, 1);
        AppState.ShowHomeOnReturn = true;
        await Navigation.PopToRootAsync();
    }
}
