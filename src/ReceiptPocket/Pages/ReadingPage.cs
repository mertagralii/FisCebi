using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ReadingPage : AppPage
{
    private readonly byte[] photo;
    private readonly ScanTarget target;
    private readonly List<StepRow> steps = [];
    private readonly BoxView scanLine = Ui.ScanLine(Theme.Primary);
    private readonly List<VisualElement> animated = [];
    private bool cancelled;
    private bool started;

    public ReadingPage(byte[] photo, ScanTarget target)
    {
        this.photo = photo;
        this.target = target;

        var thumb = Ui.PhotoThumb(photo, 150, 210);
        scanLine.Margin = new Thickness(-4, 0);
        var preview = new Grid
        {
            WidthRequest = 158,
            HeightRequest = 210,
            HorizontalOptions = LayoutOptions.Center,
            Children = { thumb, scanLine }
        };
        thumb.HorizontalOptions = LayoutOptions.Center;

        var title = Ui.Text("Yapay zekâ fişi okuyor", 18, medium: true);
        title.HorizontalOptions = LayoutOptions.Center;
        var subtitle = Ui.Caption("Genelde 3-5 saniye sürer");
        subtitle.HorizontalOptions = LayoutOptions.Center;

        var headerCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 16,
            Children = { preview, new VerticalStackLayout { Spacing = 4, Children = { title, subtitle } } }
        }, new Thickness(22));

        var labels = target.IsSplit
            ? new[] { "Fotoğraf yüklendi", "Mağaza ve tutarlar okunuyor", "Kalemler çıkarılıyor", "Kişisel kalemler ayrılıyor" }
            : new[] { "Fotoğraf yüklendi", "Mağaza ve tutar okunuyor", "Kalemler çıkarılıyor", "Kategori belirleniyor" };
        var stepStack = new VerticalStackLayout { Spacing = 0 };
        foreach (var label in labels)
        {
            var row = new StepRow(label);
            steps.Add(row);
            stepStack.Add(row.View);
        }

        var stepsCard = Ui.Card(stepStack, new Thickness(18, 8));
        animated.Add(headerCard);
        animated.Add(stepsCard);

        var body = Ui.Stack(22, new Thickness(16, 4, 16, 16));
        body.Add(headerCard);
        body.Add(stepsCard);

        SetLayout(
            Ui.TopBar("Fiş okunuyor", leading: "close", onLeading: CancelAsync),
            Ui.Scroll(body),
            Ui.Footer((Ui.Button("Vazgeç", null, ButtonKind.Secondary, CancelAsync), 0)));
    }

    protected override void OnFirstAppearing()
    {
        Motion.Enter(animated);
        Ui.AnimateScanLine(scanLine, 206);
        if (!started)
        {
            started = true;
            _ = RunAsync();
        }
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CancelAsync();
        return true;
    }

    private async Task CancelAsync()
    {
        if (cancelled)
        {
            return;
        }

        cancelled = true;
        Motion.Stop(scanLine, "scan");
        await Navigation.PopAsync();
    }

    private async Task RunAsync()
    {
        steps[0].SetState(StepState.Done);
        steps[1].SetState(StepState.Running);
        var progress = AdvanceStepsAsync();

        Page? next = null;
        SplitReceipt? splitReceipt = null;
        try
        {
            var analyzer = await AnalyzerProvider.GetAsync();
            if (target.IsSplit)
            {
                splitReceipt = await analyzer.ReadSplitReceiptAsync(photo);
            }
            else
            {
                var receipt = await analyzer.ReadReceiptAsync(photo);
                next = new ReviewPage(receipt, photo);
            }
        }
        catch (Exception ex)
        {
            next = new ReadErrorPage(photo, target, ex is ReceiptUnreadableException ? null : ex.Message);
        }

        if (cancelled)
        {
            return;
        }

        if (splitReceipt is not null)
        {
            try
            {
                next = SaveSplitReceipt(splitReceipt);
            }
            catch (Exception ex)
            {
                next = new ReadErrorPage(photo, target, ex.Message);
            }
        }

        next ??= new ReadErrorPage(photo, target, null);
        await progress;
        if (next is not ReadErrorPage)
        {
            foreach (var step in steps)
            {
                step.SetState(StepState.Done);
                await Task.Delay(140);
            }

            await Task.Delay(250);
        }

        if (cancelled)
        {
            return;
        }

        Motion.Stop(scanLine, "scan");
        await ReplaceWithAsync(next);
    }

    private async Task AdvanceStepsAsync()
    {
        await Task.Delay(900);
        if (cancelled)
        {
            return;
        }

        steps[1].SetState(StepState.Done);
        steps[2].SetState(StepState.Running);
    }

    private Page SaveSplitReceipt(SplitReceipt receipt)
    {
        var splitEvent = SplitStore.Instance.Find(target.EventId!.Value)
                         ?? throw new InvalidOperationException("Ortak hesap bulunamadı.");
        receipt.Payer = target.Payer ?? splitEvent.People.First();
        foreach (var item in receipt.Items)
        {
            item.SharedBy = item.SuggestedPersonal ? [receipt.Payer] : [];
        }

        splitEvent.Receipts.Add(receipt);
        splitEvent.Calculated = false;
        SplitStore.Instance.Save();
        return new SplitAssignPage(splitEvent.Id, receipt.Id);
    }

    private enum StepState
    {
        Waiting,
        Running,
        Done
    }

    private sealed class StepRow
    {
        private readonly ContentView indicator = new() { WidthRequest = 26, HeightRequest = 26, VerticalOptions = LayoutOptions.Center };
        private readonly Label label;

        public StepRow(string text)
        {
            label = Ui.Text(text, 15, Theme.TextMuted);
            View = new Grid
            {
                HeightRequest = 42,
                ColumnSpacing = 12,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            ((Grid)View).Add(indicator, 0, 0);
            ((Grid)View).Add(label, 1, 0);
            SetState(StepState.Waiting);
        }

        public View View { get; }

        public void SetState(StepState state)
        {
            switch (state)
            {
                case StepState.Done:
                    var check = new Border
                    {
                        BackgroundColor = Theme.Primary,
                        StrokeThickness = 0,
                        StrokeShape = new Ellipse(),
                        Content = new IconView("check", 15, Colors.White, 3f)
                    };
                    indicator.Content = check;
                    _ = Motion.Pop(check);
                    label.TextColor = Theme.Text;
                    label.FontFamily = Theme.SansMedium;
                    break;
                case StepState.Running:
                    indicator.Content = new ActivityIndicator { Color = Theme.Primary, IsRunning = true, WidthRequest = 24, HeightRequest = 24 };
                    label.TextColor = Theme.Text;
                    label.FontFamily = Theme.SansMedium;
                    break;
                default:
                    indicator.Content = new Border
                    {
                        Stroke = new SolidColorBrush(Color.FromArgb("#DADADA")),
                        StrokeThickness = 2,
                        StrokeShape = new Ellipse()
                    };
                    label.TextColor = Theme.TextMuted;
                    label.FontFamily = Theme.Sans;
                    break;
            }
        }
    }
}
