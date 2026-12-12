using ReceiptPocket.Controls;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SettingsView : ContentView, ITabView
{
    private readonly RootPage root;
    private readonly List<VisualElement> animated = [];

    public SettingsView(RootPage root)
    {
        this.root = root;
    }

    public void Refresh()
    {
        animated.Clear();
        var stack = Ui.Stack(14, new Thickness(16, 0, 16, 48));

        var nameEntry = Ui.Entry(AppState.UserName, "Adın");
        nameEntry.Unfocused += (_, _) => AppState.UserName = nameEntry.Text ?? "";
        nameEntry.Completed += (_, _) => AppState.UserName = nameEntry.Text ?? "";
        var profile = Ui.Card(Ui.Field("Adın", Ui.InputBox(nameEntry)), new Thickness(16));
        animated.Add(profile);
        stack.Add(profile);

        var aiStatus = new VerticalStackLayout { Spacing = 4 };
        var aiCard = Ui.Card(new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            Children = { Ui.IconTile("sparkle", Theme.Primary, Theme.PrimaryTint, 40, 12, 22), aiStatus }
        }, new Thickness(16));
        Grid.SetColumn(aiStatus, 1);
        animated.Add(aiCard);
        stack.Add(aiCard);
        _ = FillAiStatus(aiStatus);

        var reset = Ui.Button("Örnek verileri yeniden yükle", "refresh", ButtonKind.Secondary, async () =>
        {
            var confirmed = await root.DisplayAlertAsync("Veriler sıfırlansın mı?",
                "Bütün fişler ve ortak hesaplar silinip örnek verilerle değiştirilecek. Bu işlem geri alınamaz.", "Sıfırla", "Vazgeç");
            if (confirmed)
            {
                AppState.ResetData();
                root.ShowTab("home");
            }
        });
        animated.Add(reset);
        stack.Add(reset);

        var page = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        page.Add(Ui.TopBar("Ayarlar", leading: null), 0, 0);
        page.Add(Ui.Scroll(stack), 0, 1);
        Content = page;
    }

    public void Enter() => Motion.Enter(animated);

    private static async Task FillAiStatus(VerticalStackLayout target)
    {
        var analyzer = await AnalyzerProvider.GetAsync();
        target.Add(Ui.Text(analyzer.IsLive ? "Yapay zekâ bağlı" : "Demo modu", 16, medium: true));
        target.Add(Ui.Caption(analyzer.IsLive
            ? "Fişler Claude ile okunuyor ve aylık yorum Claude ile yazılıyor."
            : "API anahtarı bulunamadı. Fiş okuma ve yorumlar örnek verilerle çalışıyor."));
    }
}
