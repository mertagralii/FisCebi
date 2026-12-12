namespace ReceiptPocket.Controls;

public static class Motion
{
    public static Task Run(VisualElement view, string name, Action<double> step, uint length = 300, Easing? easing = null)
    {
        var completion = new TaskCompletionSource();
        view.AbortAnimation(name);
        view.Animate(name, step, 0, 1, 16, length, easing ?? Easing.CubicOut, (_, _) => completion.TrySetResult());
        return completion.Task;
    }

    public static void Loop(VisualElement view, string name, Action<double> step, uint length)
    {
        view.AbortAnimation(name);
        view.Animate(name, step, 0, 1, 16, length, Easing.Linear, null, () => true);
    }

    public static void Stop(VisualElement view, string name) => view.AbortAnimation(name);

    public static void Enter(IEnumerable<VisualElement> views, int stagger = 60, int startDelay = 0)
    {
        var index = 0;
        foreach (var view in views)
        {
            view.Opacity = 0;
            view.TranslationY = 18;
            _ = EnterOne(view, startDelay + index * stagger);
            index++;
        }
    }

    private static async Task EnterOne(VisualElement view, int delay)
    {
        if (delay > 0)
        {
            await Task.Delay(delay);
        }

        await Run(view, "enter", t =>
        {
            view.Opacity = t;
            view.TranslationY = 18 * (1 - t);
        }, 380);
    }

    public static Task FadeIn(VisualElement view, uint length = 220)
    {
        view.Opacity = 0;
        return Run(view, "fade", t => view.Opacity = t, length);
    }

    public static Task Pop(VisualElement view, uint length = 320)
    {
        view.Scale = 0.6;
        view.Opacity = 0;
        return Run(view, "pop", t =>
        {
            view.Scale = 0.6 + 0.4 * t;
            view.Opacity = t;
        }, length, Easing.SpringOut);
    }

    public static async Task Press(VisualElement view)
    {
        await Run(view, "press", t => view.Scale = 1 - 0.04 * t, 70, Easing.CubicOut);
        await Run(view, "press", t => view.Scale = 0.96 + 0.04 * t, 110, Easing.CubicOut);
    }

    public static void CountUp(Label label, decimal target, Func<decimal, string> format, uint length = 700)
    {
        _ = Run(label, "count", t => label.Text = format(Math.Round(target * (decimal)t, 2)), length);
    }

    public static void Pulse(VisualElement view, string name = "pulse")
    {
        Loop(view, name, t => view.Opacity = 0.45 + 0.55 * (0.5 + 0.5 * Math.Cos(2 * Math.PI * t)), 1200);
    }
}
