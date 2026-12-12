using Microsoft.Maui.Controls.Shapes;

namespace ReceiptPocket.Controls;

public enum ButtonKind
{
    Primary,
    Secondary,
    DangerOutline,
    Danger
}

public static class Ui
{
    public const double PageInset = 16;

    public static RoundRectangle Rounded(double radius) => new() { CornerRadius = new CornerRadius(radius) };

    public static Label Text(string text, double size = 15, Color? color = null, bool medium = false, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        TextColor = color ?? Theme.Text,
        FontFamily = medium || bold ? Theme.SansMedium : Theme.Sans,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        VerticalOptions = LayoutOptions.Center
    };

    public static Label Caption(string text, Color? color = null) => Text(text, 13, color ?? Theme.TextSecondary);

    public static Label Title(string text, double size = 20) => Text(text, size, medium: true);

    public static Label Money(decimal amount, double size = 16, Color? color = null, bool bold = false, bool currency = true)
    {
        var amountColor = color ?? Theme.Text;
        var formatted = new FormattedString();
        formatted.Spans.Add(new Span
        {
            Text = Theme.Money(amount),
            FontFamily = bold ? Theme.MonoBold : Theme.Mono,
            FontSize = size,
            TextColor = amountColor
        });
        if (currency)
        {
            formatted.Spans.Add(new Span
            {
                Text = " TL",
                FontFamily = Theme.SansMedium,
                FontSize = Math.Max(11, Math.Round(size * 0.62)),
                TextColor = color ?? Theme.TextSecondary
            });
        }

        return new Label
        {
            FormattedText = formatted,
            LineBreakMode = LineBreakMode.NoWrap,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End
        };
    }

    public static Label MonoText(string text, double size = 15, Color? color = null, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        FontFamily = bold ? Theme.MonoBold : Theme.Mono,
        TextColor = color ?? Theme.Text,
        LineBreakMode = LineBreakMode.NoWrap,
        VerticalOptions = LayoutOptions.Center
    };

    public static Border Card(View content, Thickness? padding = null, double radius = 18) => new()
    {
        BackgroundColor = Theme.Surface,
        Stroke = new SolidColorBrush(Theme.CardBorder),
        StrokeThickness = 1,
        StrokeShape = Rounded(radius),
        Padding = padding ?? new Thickness(16),
        Content = content
    };

    public static Border Panel(View content, Color background, Thickness? padding = null, double radius = 16) => new()
    {
        BackgroundColor = background,
        StrokeThickness = 0,
        StrokeShape = Rounded(radius),
        Padding = padding ?? new Thickness(14, 12),
        Content = content
    };

    public static BoxView Divider(double leftInset = 0) => new()
    {
        HeightRequest = 1,
        Color = Theme.Divider,
        Margin = new Thickness(leftInset, 0, 0, 0)
    };

    public static Border Tile(string category, double size = 44, double radius = 14, double iconSize = 22) => new()
    {
        WidthRequest = size,
        HeightRequest = size,
        BackgroundColor = Theme.CategoryTint(category),
        StrokeThickness = 0,
        StrokeShape = Rounded(radius),
        VerticalOptions = LayoutOptions.Center,
        HorizontalOptions = LayoutOptions.Center,
        Content = new IconView(Theme.CategoryIcon(category), iconSize, Theme.CategoryColor(category))
    };

    public static Border IconTile(string icon, Color foreground, Color background, double size = 36, double radius = 12, double iconSize = 20) => new()
    {
        WidthRequest = size,
        HeightRequest = size,
        BackgroundColor = background,
        StrokeThickness = 0,
        StrokeShape = Rounded(radius),
        VerticalOptions = LayoutOptions.Center,
        HorizontalOptions = LayoutOptions.Center,
        Content = new IconView(icon, iconSize, foreground, 2f)
    };

    public static Border Avatar(string name, int index, double size = 36, bool ring = false)
    {
        var (foreground, background) = Theme.PersonColors(index);
        return new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            BackgroundColor = background,
            Stroke = ring ? new SolidColorBrush(Theme.Surface) : null,
            StrokeThickness = ring ? 2 : 0,
            StrokeShape = new Ellipse(),
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = name.Length > 0 ? name[..1].ToUpper(Theme.Culture) : "?",
                FontFamily = Theme.SansMedium,
                FontSize = Math.Round(size * 0.4),
                TextColor = foreground,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
    }

    public static View AvatarStack(IReadOnlyList<string> names, double size = 28)
    {
        var stack = new HorizontalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center };
        for (var i = 0; i < names.Count; i++)
        {
            var avatar = Avatar(names[i], i, size, ring: true);
            avatar.Margin = new Thickness(i == 0 ? 0 : -8, 0, 0, 0);
            stack.Add(avatar);
        }

        return stack;
    }

    public static Border Badge(string text, Color foreground, Color background, string? icon = null, double height = 26)
    {
        var row = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        if (icon is not null)
        {
            row.Add(new IconView(icon, 14, foreground, 2.6f));
        }

        row.Add(new Label
        {
            Text = text,
            FontFamily = Theme.SansMedium,
            FontSize = 12,
            TextColor = foreground,
            VerticalOptions = LayoutOptions.Center
        });

        return new Border
        {
            HeightRequest = height,
            Padding = new Thickness(10, 0),
            BackgroundColor = background,
            StrokeThickness = 0,
            StrokeShape = Rounded(height / 2),
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Content = row
        };
    }

    public static Border AiTag(string text = "AI") => new()
    {
        Padding = new Thickness(6, 2),
        BackgroundColor = Theme.PrimaryTint,
        StrokeThickness = 0,
        StrokeShape = Rounded(6),
        VerticalOptions = LayoutOptions.Center,
        Content = new Label
        {
            Text = text,
            FontFamily = Theme.SansMedium,
            FontSize = 11,
            TextColor = Theme.Primary
        }
    };

    public static T OnTap<T>(T view, Func<Task> action, bool pressEffect = true) where T : View
    {
        var busy = false;
        var gesture = new TapGestureRecognizer();
        gesture.Tapped += async (_, _) =>
        {
            if (busy || !view.IsEnabled)
            {
                return;
            }

            busy = true;
            try
            {
                if (pressEffect)
                {
                    await Motion.Press(view);
                }

                await action();
            }
            catch (Exception ex)
            {
                if (view.Window?.Page is { } page)
                {
                    await page.DisplayAlertAsync("Bir sorun oluştu", ex.Message, "Tamam");
                }
            }
            finally
            {
                busy = false;
            }
        };
        view.GestureRecognizers.Add(gesture);
        return view;
    }

    public static T OnTap<T>(T view, Action action, bool pressEffect = true) where T : View =>
        OnTap(view, () =>
        {
            action();
            return Task.CompletedTask;
        }, pressEffect);

    public static Border IconButton(string icon, Func<Task> action, Color? color = null, double size = 48, double iconSize = 24)
    {
        var button = new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            VerticalOptions = LayoutOptions.Center,
            Content = new IconView(icon, iconSize, color ?? Theme.Text)
        };
        SemanticProperties.SetDescription(button, icon);
        return OnTap(button, action);
    }

    public static Border Button(string text, string? icon, ButtonKind kind, Func<Task> action, double height = 52)
    {
        var (background, foreground, stroke) = kind switch
        {
            ButtonKind.Primary => (Theme.Primary, Colors.White, (Color?)null),
            ButtonKind.Danger => (Theme.Danger, Colors.White, null),
            ButtonKind.DangerOutline => (Theme.Surface, Theme.Danger, Theme.InputBorder),
            _ => (Theme.Surface, Theme.Text, Theme.InputBorder)
        };

        var row = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        if (icon is not null)
        {
            row.Add(new IconView(icon, 20, foreground, 2.2f));
        }

        row.Add(new Label
        {
            Text = text,
            FontFamily = Theme.SansMedium,
            FontSize = 16,
            TextColor = foreground,
            VerticalOptions = LayoutOptions.Center
        });

        var button = new Border
        {
            HeightRequest = height,
            BackgroundColor = background,
            Stroke = stroke is null ? null : new SolidColorBrush(stroke),
            StrokeThickness = stroke is null ? 0 : 1,
            StrokeShape = Rounded(14),
            Padding = new Thickness(14, 0),
            Content = row
        };
        SemanticProperties.SetDescription(button, text);
        button.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(VisualElement.IsEnabled))
            {
                button.Opacity = button.IsEnabled ? 1 : 0.45;
            }
        };
        return OnTap(button, action);
    }

    public static View Footer(params (View View, double Width)[] items)
    {
        var grid = new Grid { ColumnSpacing = 12, Padding = new Thickness(20, 12, 20, 20) };
        for (var i = 0; i < items.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(items[i].Width > 0 ? new GridLength(items[i].Width) : GridLength.Star));
            grid.Add(items[i].View, i, 0);
        }

        return new VerticalStackLayout
        {
            BackgroundColor = Theme.Surface,
            Spacing = 0,
            Children =
            {
                new BoxView { HeightRequest = 1, Color = Theme.CardBorder },
                grid
            }
        };
    }

    public static View TopBar(string title, string? subtitle = null, string? leading = "back", Func<Task>? onLeading = null,
        string? trailing = null, Func<Task>? onTrailing = null, Color? foreground = null, bool centerTitle = false)
    {
        var color = foreground ?? Theme.Text;
        var grid = new Grid
        {
            HeightRequest = 60,
            Padding = new Thickness(leading is null ? 20 : 4, 0, 8, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        if (leading is not null && onLeading is not null)
        {
            grid.Add(IconButton(leading, onLeading, color), 0, 0);
        }

        View titleView;
        if (subtitle is null)
        {
            var label = Text(title, 19, color, medium: true);
            label.LineBreakMode = LineBreakMode.TailTruncation;
            label.HorizontalTextAlignment = centerTitle ? TextAlignment.Center : TextAlignment.Start;
            titleView = label;
        }
        else
        {
            var label = Text(title, 17, color, medium: true);
            label.LineBreakMode = LineBreakMode.TailTruncation;
            titleView = new VerticalStackLayout
            {
                Spacing = 1,
                VerticalOptions = LayoutOptions.Center,
                Children = { label, Caption(subtitle) }
            };
        }

        titleView.Margin = new Thickness(leading is null ? 0 : 8, 0, 0, 0);
        grid.Add(titleView, 1, 0);

        if (trailing is not null && onTrailing is not null)
        {
            grid.Add(IconButton(trailing, onTrailing, color, iconSize: 22), 2, 0);
        }
        else if (centerTitle)
        {
            grid.Add(new BoxView { WidthRequest = 48, Color = Colors.Transparent }, 2, 0);
        }

        return grid;
    }

    public static View SectionHeader(string title, string? actionText = null, Func<Task>? action = null, string? actionIcon = null)
    {
        var grid = new Grid
        {
            Padding = new Thickness(20, 18, 20, 8),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(Text(title, 15, medium: true), 0, 0);
        if (actionText is not null && action is not null)
        {
            var row = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
            if (actionIcon is not null)
            {
                row.Add(new IconView(actionIcon, 18, Theme.Primary, 2.4f));
            }

            row.Add(Text(actionText, 14, Theme.Primary, medium: true));
            grid.Add(OnTap(new ContentView { Content = row, Padding = new Thickness(8, 6, 0, 6) }, action), 1, 0);
        }

        return grid;
    }

    public static Border InputBox(View input, string? trailingIcon = null, double height = 50)
    {
        View content = input;
        if (trailingIcon is not null)
        {
            var grid = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
            };
            grid.Add(input, 0, 0);
            grid.Add(new IconView(trailingIcon, 22, Theme.TextSecondary), 1, 0);
            content = grid;
        }

        return new Border
        {
            HeightRequest = height,
            BackgroundColor = Theme.Surface,
            Stroke = new SolidColorBrush(Theme.InputBorder),
            StrokeThickness = 1,
            StrokeShape = Rounded(12),
            Padding = new Thickness(14, 0, 12, 0),
            Content = content
        };
    }

    public static Entry Entry(string text, string placeholder = "", bool mono = false, Keyboard? keyboard = null) => new()
    {
        Text = text,
        Placeholder = placeholder,
        PlaceholderColor = Theme.TextMuted,
        FontFamily = mono ? Theme.Mono : Theme.Sans,
        FontSize = 16,
        TextColor = Theme.Text,
        Keyboard = keyboard ?? Keyboard.Text,
        VerticalOptions = LayoutOptions.Center
    };

    public static View FieldLabel(string text, bool ai)
    {
        var row = new HorizontalStackLayout { Spacing = 6, Margin = new Thickness(0, 0, 0, 6) };
        row.Add(Text(text, 13, Theme.TextSecondary, medium: true));
        if (ai)
        {
            row.Add(AiTag());
        }

        return row;
    }

    public static Label ErrorLabel() => new()
    {
        FontSize = 13,
        TextColor = Theme.Danger,
        IsVisible = false,
        Margin = new Thickness(0, 6, 0, 0)
    };

    public static View Field(string label, Border box, bool ai = false, Label? error = null)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        stack.Add(FieldLabel(label, ai));
        stack.Add(box);
        if (error is not null)
        {
            stack.Add(error);
        }

        return stack;
    }

    public static void SetError(Border box, Label error, string? message)
    {
        var hasError = message is not null;
        box.Stroke = new SolidColorBrush(hasError ? Theme.Danger : Theme.InputBorder);
        box.StrokeThickness = hasError ? 2 : 1;
        error.Text = message ?? "";
        error.IsVisible = hasError;
    }

    public static Border Chip(string text, string? icon, Color? iconColor, bool selected, Func<Task> action)
    {
        var row = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
        if (icon is not null)
        {
            row.Add(new IconView(icon, 18, iconColor ?? Theme.Text));
        }

        row.Add(Text(text, 14, selected ? Theme.Primary : Theme.Text, medium: true));
        var chip = new Border
        {
            HeightRequest = 36,
            Padding = new Thickness(12, 0),
            BackgroundColor = selected ? Theme.PrimaryTint : Theme.Surface,
            Stroke = new SolidColorBrush(selected ? Theme.Primary : Theme.InputBorder),
            StrokeThickness = 1,
            StrokeShape = Rounded(18),
            Margin = new Thickness(0, 0, 8, 8),
            Content = row
        };
        return OnTap(chip, action);
    }

    public static ScrollView Scroll(View content) => new()
    {
        Content = content,
        VerticalScrollBarVisibility = ScrollBarVisibility.Never
    };

    public static VerticalStackLayout Stack(double spacing = 14, Thickness? padding = null) => new()
    {
        Spacing = spacing,
        Padding = padding ?? new Thickness(PageInset, 4, PageInset, 24)
    };

    public static Border DarkHero(View content, Thickness? padding = null)
    {
        var layers = new Grid();
        layers.Add(new Ellipse
        {
            Fill = new SolidColorBrush(Theme.OnDarkBubble),
            WidthRequest = 200,
            HeightRequest = 200,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, -70, -60, 0),
            InputTransparent = true
        });
        layers.Add(new Ellipse
        {
            Fill = new SolidColorBrush(Color.FromRgba(255, 255, 255, 12)),
            WidthRequest = 120,
            HeightRequest = 120,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 40, 30, 0),
            InputTransparent = true
        });
        content.Margin = padding ?? new Thickness(20, 18);
        layers.Add(content);
        return new Border
        {
            BackgroundColor = Theme.PrimaryDark,
            StrokeThickness = 0,
            StrokeShape = Rounded(22),
            Padding = new Thickness(0),
            Content = layers
        };
    }

    public static Border PhotoThumb(byte[] photo, double width, double height, double radius = 8) => new()
    {
        WidthRequest = width,
        HeightRequest = height,
        StrokeThickness = 1,
        Stroke = new SolidColorBrush(Color.FromArgb("#E4E4E4")),
        StrokeShape = Rounded(radius),
        BackgroundColor = Color.FromArgb("#FBFBF8"),
        Content = new Image
        {
            Source = ImageSource.FromStream(() => new MemoryStream(photo)),
            Aspect = Aspect.AspectFill
        }
    };

    public static Border MiniReceipt(double width, double height, double scale = 1)
    {
        var inner = width - 2 * Math.Round(7 * scale);
        var lineHeight = Math.Max(2, Math.Round(3 * scale));
        var stack = new VerticalStackLayout { Spacing = Math.Round(4 * scale) };
        stack.Add(new BoxView
        {
            HeightRequest = Math.Max(3, Math.Round(6 * scale)),
            WidthRequest = inner * 0.5,
            Color = Color.FromArgb("#4A4A4A"),
            CornerRadius = 2,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 0, Math.Round(4 * scale))
        });
        foreach (var fraction in new[] { 0.55, 0.8, 0.7, 0.85, 0.6, 0.75 })
        {
            stack.Add(new BoxView
            {
                HeightRequest = lineHeight,
                WidthRequest = inner * fraction,
                Color = Color.FromArgb("#BDBDBD"),
                CornerRadius = 2,
                HorizontalOptions = LayoutOptions.Start
            });
        }

        stack.Add(new BoxView
        {
            HeightRequest = Math.Max(3, Math.Round(5 * scale)),
            WidthRequest = inner * 0.9,
            Color = Color.FromArgb("#4A4A4A"),
            CornerRadius = 2,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, Math.Round(4 * scale), 0, 0)
        });

        return new Border
        {
            WidthRequest = width,
            HeightRequest = height,
            BackgroundColor = Color.FromArgb("#FBFBF8"),
            Stroke = new SolidColorBrush(Color.FromArgb("#E4E4E4")),
            StrokeThickness = 1,
            StrokeShape = Rounded(8),
            Padding = new Thickness(Math.Round(7 * scale), Math.Round(8 * scale)),
            Content = stack
        };
    }

    public static BoxView ScanLine(Color color, double height = 3) => new()
    {
        HeightRequest = height,
        Color = color,
        VerticalOptions = LayoutOptions.Start,
        InputTransparent = true,
        Shadow = new Shadow { Brush = new SolidColorBrush(color), Radius = 12, Opacity = 0.6f, Offset = new Point(0, 0) }
    };

    public static void AnimateScanLine(BoxView line, double travel, string name = "scan")
    {
        Motion.Loop(line, name, t => line.TranslationY = travel * (0.5 - 0.5 * Math.Cos(2 * Math.PI * t)), 2400);
    }
}
