using Microsoft.Maui.Controls.Shapes;

namespace ReceiptPocket.Controls;

public abstract class AppPage : ContentPage
{
    protected readonly Grid Root = new()
    {
        RowDefinitions =
        {
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Star),
            new RowDefinition(GridLength.Auto)
        }
    };

    private Grid? sheet;
    private bool entered;

    protected AppPage()
    {
        NavigationPage.SetHasNavigationBar(this, false);
        BackgroundColor = Theme.PageBackground;
        Content = Root;
    }

    protected virtual bool DarkSystemBars => false;

    protected void SetLayout(View? top, View body, View? footer)
    {
        Root.Children.Clear();
        sheet = null;
        if (top is not null)
        {
            Root.Add(top, 0, 0);
        }

        Root.Add(body, 0, 1);
        if (footer is not null)
        {
            Root.Add(footer, 0, 2);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var dark = DarkSystemBars || Theme.IsDark;
        SystemBars.Apply(DarkSystemBars ? Theme.CameraBackground : Theme.PageBackground, dark);
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), () => SystemBars.Apply(DarkSystemBars ? Theme.CameraBackground : Theme.PageBackground, dark));
        if (!entered)
        {
            entered = true;
            OnFirstAppearing();
        }
    }

    protected virtual void OnFirstAppearing()
    {
    }

    protected Task PushAsync(Page page) => Navigation.PushAsync(page);

    protected async Task ReplaceWithAsync(Page page)
    {
        await Navigation.PushAsync(page);
        Navigation.RemovePage(this);
    }

    public async Task ShowSheetAsync(View content)
    {
        if (sheet is not null)
        {
            await CloseSheetAsync();
        }

        var dim = new BoxView { Color = Theme.Dim, Opacity = 0 };
        var handle = new BoxView
        {
            WidthRequest = 40,
            HeightRequest = 4,
            CornerRadius = 2,
            Color = Theme.InputBorder,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 0, 14)
        };
        var panel = new Border
        {
            BackgroundColor = Theme.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(24, 24, 0, 0) },
            Padding = new Thickness(20, 10, 20, 24),
            VerticalOptions = LayoutOptions.End,
            Content = new VerticalStackLayout { Spacing = 0, Children = { handle, content } }
        };
        var overlay = new Grid { Children = { dim, panel } };
        Ui.OnTap(dim, CloseSheetAsync, pressEffect: false);
        Grid.SetRowSpan(overlay, 3);
        Root.Add(overlay);
        sheet = overlay;

        var travel = Math.Max(600, Height);
        panel.TranslationY = travel;
        await Task.WhenAll(
            Motion.Run(dim, "dim", t => dim.Opacity = t, 200),
            Motion.Run(panel, "slide", t => panel.TranslationY = travel * (1 - t), 300));
    }

    public async Task CloseSheetAsync()
    {
        if (sheet is not { } overlay)
        {
            return;
        }

        sheet = null;
        var dim = (BoxView)overlay.Children[0];
        var panel = (Border)overlay.Children[1];
        var travel = Math.Max(600, panel.Height + 40);
        await Task.WhenAll(
            Motion.Run(dim, "dim", t => dim.Opacity = 1 - t, 180),
            Motion.Run(panel, "slide", t => panel.TranslationY = travel * t, 220, Easing.CubicIn));
        Root.Remove(overlay);
    }

    protected override bool OnBackButtonPressed()
    {
        if (sheet is not null)
        {
            _ = CloseSheetAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    protected Task AlertAsync(string title, string message) => DisplayAlertAsync(title, message, "Tamam");
}
