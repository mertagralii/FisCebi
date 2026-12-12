using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class AssistantPage : AppPage
{
    private static readonly string[] Suggestions =
    [
        "Bu ay en çok neye harcadım?",
        "Kahveye ne kadar verdim?",
        "Fiş ekle",
        "Geçen ayla karşılaştır"
    ];

    private static readonly string[] SuggestionIcons = ["chart", "Yemek", "plus", "calendar"];

    private readonly AssistantService service = new();
    private readonly string? initialPrompt;
    private readonly VerticalStackLayout thread = new() { Spacing = 12, Padding = new Thickness(16, 12, 16, 14) };
    private readonly ScrollView scroll;
    private readonly Entry input;
    private readonly IconView actionIcon;
    private readonly View composer;
    private bool busy;
    private bool started;
    private SpeechSession? speech;
    private View? voicePanel;

    public AssistantPage(string? initialPrompt = null)
    {
        this.initialPrompt = initialPrompt;
        scroll = Ui.Scroll(thread);
        input = Ui.Entry("", "Bir şey sor ya da yaz…");
        input.ReturnType = ReturnType.Send;
        input.Completed += (_, _) => _ = SendTypedAsync();
        actionIcon = new IconView("mic", 22, Colors.White, 2.1f);
        input.TextChanged += (_, _) => actionIcon.SetIcon(string.IsNullOrWhiteSpace(input.Text) ? "mic" : "send");
        composer = BuildComposer();
        ShowEmptyState();
        SetLayout(BuildTopBar(), scroll, composer);
    }

    protected override void OnFirstAppearing()
    {
        if (!string.IsNullOrWhiteSpace(initialPrompt))
        {
            _ = SendAsync(initialPrompt);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (speech is { } session && voicePanel is { } panel)
        {
            session.Cancel();
            CloseVoice(panel);
        }
    }

    private View BuildTopBar()
    {
        var grid = new Grid
        {
            HeightRequest = 60,
            Padding = new Thickness(4, 0, 8, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            }
        };
        grid.Add(Ui.IconButton("close", () => Navigation.PopAsync()), 0, 0);
        var tile = Ui.IconTile("sparkle", Colors.White, Theme.Primary, 34, 11, 18);
        tile.Margin = new Thickness(4, 0, 0, 0);
        grid.Add(tile, 1, 0);
        var subtitle = Ui.Caption($"{AppSettings.Model.Name} · fişlerinle konuşur");
        _ = SetDemoSubtitle(subtitle);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 1,
            Margin = new Thickness(10, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text("Asistan", 17, medium: true), subtitle }
        }, 2, 0);
        return grid;
    }

    private static async Task SetDemoSubtitle(Label subtitle)
    {
        var analyzer = await AnalyzerProvider.GetAsync();
        if (!analyzer.IsLive)
        {
            subtitle.Text = "Demo modu · API anahtarı yok";
        }
    }

    private View BuildComposer()
    {
        var camera = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            BackgroundColor = Theme.NeutralTint,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = new IconView("camera", 22, Theme.Text)
        };
        SemanticProperties.SetDescription(camera, "Fiş fotoğrafı ekle");
        Ui.OnTap(camera, SendPhotoAsync);

        var field = new Border
        {
            HeightRequest = 46,
            BackgroundColor = Theme.Surface,
            Stroke = new SolidColorBrush(Theme.InputBorder),
            StrokeThickness = 1,
            StrokeShape = Ui.Rounded(23),
            Padding = new Thickness(16, 0, 12, 0),
            Content = input
        };

        var action = new Border
        {
            WidthRequest = 46,
            HeightRequest = 46,
            BackgroundColor = Theme.Primary,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = actionIcon
        };
        SemanticProperties.SetDescription(action, "Gönder ya da sesle konuş");
        Ui.OnTap(action, () => string.IsNullOrWhiteSpace(input.Text) ? StartVoiceAsync() : SendTypedAsync());

        var grid = new Grid
        {
            ColumnSpacing = 8,
            Padding = new Thickness(12, 10, 12, 16),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(camera, 0, 0);
        grid.Add(field, 1, 0);
        grid.Add(action, 2, 0);
        return new VerticalStackLayout
        {
            Spacing = 0,
            BackgroundColor = Theme.Surface,
            Children = { new BoxView { HeightRequest = 1, Color = Theme.CardBorder }, grid }
        };
    }

    private void ShowEmptyState()
    {
        var animated = new List<VisualElement>();
        var hero = new VerticalStackLayout { Spacing = 8, Margin = new Thickness(0, 12, 0, 18) };
        hero.Add(Ui.IconTile("sparkle", Theme.Mint, Theme.PrimaryDark, 64, 20, 32));
        var hello = Ui.Text($"Merhaba {AppState.UserName}", 22, medium: true);
        hello.HorizontalOptions = LayoutOptions.Center;
        hello.Margin = new Thickness(0, 8, 0, 0);
        hero.Add(hello);
        var lead = Ui.Text("Harcamalarını sor, fiş ekle ya da düzelt. Yazabilir veya konuşabilirsin.", 15, Theme.TextSecondary);
        lead.HorizontalTextAlignment = TextAlignment.Center;
        lead.HorizontalOptions = LayoutOptions.Center;
        lead.MaximumWidthRequest = 290;
        hero.Add(lead);
        animated.Add(hero);
        thread.Add(hero);

        var label = Ui.Text("Hızlı başla", 13, Theme.TextSecondary, medium: true);
        label.Margin = new Thickness(4, 0, 4, -2);
        animated.Add(label);
        thread.Add(label);
        for (var i = 0; i < Suggestions.Length; i++)
        {
            var text = Suggestions[i];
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
            grid.Add(Ui.IconTile(SuggestionIcons[i], Theme.Primary, Theme.PrimaryTint, 36, 11, 19), 0, 0);
            grid.Add(Ui.Text(text, 15, medium: true), 1, 0);
            grid.Add(new IconView("chevR", 18, Theme.ChevronMuted, 2f), 2, 0);
            var card = Ui.Card(grid, new Thickness(16, 14), 16);
            animated.Add(card);
            thread.Add(Ui.OnTap(card, () => SendAsync(text)));
        }

        Motion.Enter(animated);
    }

    private Task SendTypedAsync()
    {
        var text = input.Text?.Trim() ?? "";
        if (text.Length == 0 || busy)
        {
            return Task.CompletedTask;
        }

        input.Text = "";
        return SendAsync(text);
    }

    private async Task SendAsync(string text)
    {
        if (busy)
        {
            return;
        }

        busy = true;
        if (!started)
        {
            started = true;
            thread.Clear();
        }

        AddView(UserBubble(new Label
        {
            Text = text,
            FontSize = 15,
            FontFamily = Theme.Sans,
            TextColor = Colors.White,
            LineHeight = 1.25
        }));
        var typing = TypingBubble();
        AddView(typing);
        try
        {
            var reply = await service.SendAsync(text);
            thread.Remove(typing);
            AddView(AssistantBubble(reply.Text, reply.Receipts, reply.Proposals));
        }
        catch (Exception ex)
        {
            thread.Remove(typing);
            AddView(ErrorBubble(ex.Message));
        }
        finally
        {
            busy = false;
        }
    }

    private async Task SendPhotoAsync()
    {
        if (busy)
        {
            return;
        }

        byte[]? photo;
        try
        {
            photo = await PhotoService.CaptureAsync();
        }
        catch (PermissionException)
        {
            await AlertAsync("Kamera izni gerekli", "Fiş fotoğrafı çekmek için kamera iznini açman gerekiyor.");
            return;
        }

        if (photo is null)
        {
            return;
        }

        busy = true;
        if (!started)
        {
            started = true;
            thread.Clear();
        }

        AddView(UserBubble(Ui.PhotoThumb(photo, 120, 160, 12)));
        var typing = TypingBubble();
        AddView(typing);
        try
        {
            var analyzer = await AnalyzerProvider.GetAsync();
            var draft = await analyzer.ReadReceiptAsync(photo);
            thread.Remove(typing);
            var proposal = new ReceiptProposal { Kind = ProposalKind.Add, Draft = draft, Photo = photo };
            AddView(AssistantBubble("Fişi okudum. Bunu ekleyeyim mi?", [], [proposal]));
            service.AddNote($"Kullanıcı bir fiş fotoğrafı gönderdi; {draft.Merchant} {Theme.Money(draft.Total)} TL olarak okundu ve onay kartı gösterildi.");
        }
        catch (ReceiptUnreadableException)
        {
            thread.Remove(typing);
            AddView(ErrorBubble("Bu fotoğrafta fiş okuyamadım. Daha net bir fotoğraf dene ya da fişi yazarak anlat."));
        }
        catch (Exception ex)
        {
            thread.Remove(typing);
            AddView(ErrorBubble(ex.Message));
        }
        finally
        {
            busy = false;
        }
    }

    private void AddView(View view)
    {
        thread.Add(view);
        _ = Motion.FadeIn(view, 220);
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () => _ = scroll.ScrollToAsync(thread, ScrollToPosition.End, true));
    }

    private static View UserBubble(View content) => new Border
    {
        BackgroundColor = Theme.Primary,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18, 18, 18, 6) },
        Padding = content is Label ? new Thickness(14, 10) : new Thickness(6),
        HorizontalOptions = LayoutOptions.End,
        MaximumWidthRequest = 300,
        Content = content
    };

    private static View AiRow(View bubble)
    {
        var grid = new Grid
        {
            ColumnSpacing = 8,
            HorizontalOptions = LayoutOptions.Start,
            MaximumWidthRequest = 350,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        var avatar = Ui.IconTile("sparkle", Theme.Primary, Theme.PrimaryTint, 28, 9, 16);
        avatar.VerticalOptions = LayoutOptions.Start;
        avatar.Margin = new Thickness(0, 2, 0, 0);
        grid.Add(avatar, 0, 0);
        grid.Add(bubble, 1, 0);
        return grid;
    }

    private static Border AiBubble(View content) => new()
    {
        BackgroundColor = Theme.Surface,
        Stroke = new SolidColorBrush(Theme.CardBorder),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6, 18, 18, 18) },
        Padding = new Thickness(14, 10),
        HorizontalOptions = LayoutOptions.Start,
        Content = content
    };

    private static View TypingBubble()
    {
        var dots = new HorizontalStackLayout { Spacing = 5, Padding = new Thickness(2, 6) };
        for (var i = 0; i < 3; i++)
        {
            var dot = new BoxView { WidthRequest = 7, HeightRequest = 7, CornerRadius = 4, Color = Theme.TextMuted };
            dots.Add(dot);
            var delay = i * 160;
            Motion.Loop(dot, "typing", t =>
            {
                var phase = (t * 1100 - delay) / 1100;
                dot.Opacity = 0.3 + 0.7 * Math.Max(0, Math.Sin(Math.PI * 2 * phase));
            }, 1100);
        }

        return AiRow(AiBubble(dots));
    }

    private static View ErrorBubble(string message)
    {
        var row = new HorizontalStackLayout { Spacing = 8 };
        row.Add(new IconView("alert", 18, Theme.Danger, 2.2f));
        var label = Ui.Text(message, 15, Theme.Danger);
        label.MaximumWidthRequest = 260;
        row.Add(label);
        return AiRow(AiBubble(row));
    }

    private View AssistantBubble(string text, IReadOnlyList<Receipt> receipts, IReadOnlyList<ReceiptProposal> proposals)
    {
        var stack = new VerticalStackLayout { Spacing = 10 };
        if (text.Length > 0 || (receipts.Count == 0 && proposals.Count == 0))
        {
            var label = Ui.Text(text.Length > 0 ? text : "Bir cevap üretemedim. Soruyu farklı sorar mısın?", 15);
            label.LineHeight = 1.25;
            stack.Add(label);
        }

        if (receipts.Count > 0)
        {
            var list = new VerticalStackLayout { Spacing = 0 };
            for (var i = 0; i < receipts.Count; i++)
            {
                if (i > 0)
                {
                    list.Add(Ui.Divider());
                }

                list.Add(ReceiptRow(receipts[i]));
            }

            stack.Add(list);
        }

        foreach (var proposal in proposals)
        {
            stack.Add(ProposalCard(proposal));
        }

        return AiRow(AiBubble(stack));
    }

    private View ReceiptRow(Receipt receipt)
    {
        var grid = new Grid
        {
            ColumnSpacing = 10,
            Padding = new Thickness(0, 6),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(Ui.Tile(receipt.Category, 30, 9, 16), 0, 0);
        var name = Ui.Text(receipt.Merchant, 14);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        grid.Add(new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children = { name, Ui.Caption(Theme.ShortDate(receipt.Date)) }
        }, 1, 0);
        grid.Add(Ui.Money(receipt.Total, 14), 2, 0);
        return Ui.OnTap(grid, async () =>
        {
            if (ReceiptStore.Instance.Find(receipt.Id) is not null)
            {
                await PushAsync(new ReceiptDetailPage(receipt.Id));
            }
        });
    }

    private View ProposalCard(ReceiptProposal proposal)
    {
        var draft = proposal.Draft;
        var isDelete = proposal.Kind == ProposalKind.Delete;
        var accent = isDelete ? Theme.Danger : Theme.Primary;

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
        header.Add(Ui.Tile(draft.Category, 38, 12, 20), 0, 0);
        var merchant = Ui.Text(draft.Merchant, 15, medium: true);
        merchant.LineBreakMode = LineBreakMode.TailTruncation;
        var title = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children = { merchant, Ui.Caption($"{draft.Category} · {Theme.LongDate(draft.Date, draft.HasTime)}") }
        };
        header.Add(title, 1, 0);
        header.Add(Ui.Money(draft.Total, 17, bold: true), 2, 0);

        var content = new VerticalStackLayout { Spacing = 10 };
        var kindLabel = proposal.Kind switch
        {
            ProposalKind.Update => "Değişiklik önerisi",
            ProposalKind.Delete => "Silinecek fiş",
            _ => null
        };
        if (kindLabel is not null)
        {
            content.Add(Ui.Text(kindLabel, 12, accent, medium: true));
        }

        content.Add(header);
        if (draft.Items.Count > 0)
        {
            content.Add(Ui.Caption($"{draft.Items.Count} kalem: " + string.Join(", ", draft.Items.Take(3).Select(i => i.Name)) +
                                   (draft.Items.Count > 3 ? "…" : "")));
        }

        var actions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        content.Add(actions);

        var handled = false;

        bool Claim()
        {
            if (handled)
            {
                return false;
            }

            handled = true;
            actions.IsEnabled = false;
            actions.Opacity = 0.5;
            return true;
        }

        void Release()
        {
            handled = false;
            actions.IsEnabled = true;
            actions.Opacity = 1;
        }

        Receipt? Fresh()
        {
            if (proposal.TargetId is not { } id || ReceiptStore.Instance.Find(id) is not { } current)
            {
                return null;
            }

            return proposal.Patch is { } changes ? AssistantService.ApplyPatch(changes, current.Clone()) : current.Clone();
        }

        void Done(string status, string icon)
        {
            content.Remove(actions);
            content.Add(Ui.Badge(status, accent, isDelete ? Theme.DangerTint : Theme.PrimaryTint, icon));
        }

        Task Confirm(Receipt final)
        {
            switch (proposal.Kind)
            {
                case ProposalKind.Add:
                    if (proposal.Photo is { } photo)
                    {
                        PhotoStore.Save(final.Id, photo);
                    }

                    ReceiptStore.Instance.Add(final);
                    AppState.Month = new DateTime(final.Date.Year, final.Date.Month, 1);
                    service.AddNote($"{final.Merchant} fişi ({Theme.Money(final.Total)} TL, {final.Date:yyyy-MM-dd}, {final.Category}) kaydedildi, kimliği {AssistantService.ShortId(final.Id)}.");
                    Done("Eklendi", "check");
                    break;
                case ProposalKind.Update:
                    if (ReceiptStore.Instance.Find(final.Id) is null)
                    {
                        Done("Fiş artık yok", "alert");
                        break;
                    }

                    ReceiptStore.Instance.Update(final);
                    service.AddNote($"{AssistantService.ShortId(final.Id)} fişi güncellendi: {final.Merchant}, {Theme.Money(final.Total)} TL, {final.Date:yyyy-MM-dd}, {final.Category}.");
                    Done("Güncellendi", "check");
                    break;
                case ProposalKind.Delete:
                    if (ReceiptStore.Instance.Find(final.Id) is null)
                    {
                        Done("Fiş artık yok", "alert");
                        break;
                    }

                    ReceiptStore.Instance.Delete(final.Id);
                    PhotoStore.Delete(final.Id);
                    service.AddNote($"{AssistantService.ShortId(final.Id)} fişi silindi.");
                    Done("Silindi", "trash");
                    break;
            }

            return Task.CompletedTask;
        }

        if (isDelete)
        {
            actions.Add(Ui.Button("Vazgeç", null, ButtonKind.Secondary, () =>
            {
                if (!Claim())
                {
                    return Task.CompletedTask;
                }

                service.AddNote($"Kullanıcı {AssistantService.ShortId(draft.Id)} fişini silmekten vazgeçti.");
                Done("Vazgeçildi", "close");
                return Task.CompletedTask;
            }, 40), 0, 0);
            actions.Add(Ui.Button("Sil", "trash", ButtonKind.Danger, () => Claim() ? Confirm(draft) : Task.CompletedTask, 40), 1, 0);
        }
        else
        {
            actions.Add(Ui.Button("Düzelt", null, ButtonKind.Secondary, async () =>
            {
                if (!Claim())
                {
                    return;
                }

                var start = proposal.Kind == ProposalKind.Update ? Fresh() : draft;
                if (start is null)
                {
                    Done("Fiş artık yok", "alert");
                    return;
                }

                var saved = false;
                var editor = new ReceiptEditPage(start, final =>
                {
                    saved = true;
                    return Confirm(final);
                });
                editor.Disappearing += (_, _) => Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () =>
                {
                    if (!saved && content.Contains(actions))
                    {
                        Release();
                    }
                });
                await PushAsync(editor);
            }, 40), 0, 0);
            actions.Add(Ui.Button(proposal.Kind == ProposalKind.Add ? "Ekle" : "Onayla", "check", ButtonKind.Primary, () =>
            {
                if (!Claim())
                {
                    return Task.CompletedTask;
                }

                if (proposal.Kind == ProposalKind.Update)
                {
                    if (Fresh() is not { } fresh)
                    {
                        Done("Fiş artık yok", "alert");
                        return Task.CompletedTask;
                    }

                    return Confirm(fresh);
                }

                return Confirm(draft);
            }, 40), 1, 0);
        }

        return new Border
        {
            BackgroundColor = Theme.Surface,
            Stroke = new SolidColorBrush(accent),
            StrokeThickness = 1.5,
            StrokeShape = Ui.Rounded(14),
            Padding = new Thickness(12),
            WidthRequest = 280,
            Content = content
        };
    }

    private async Task StartVoiceAsync()
    {
        if (busy || speech is not null)
        {
            return;
        }

        if (!SpeechSession.IsAvailable)
        {
            await AlertAsync("Ses tanıma yok", "Bu cihazda ses tanıma servisi bulunamadı. Sorunu yazarak sorabilirsin.");
            return;
        }

        var status = await Permissions.RequestAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
        {
            await AlertAsync("Mikrofon izni gerekli", "Sesle konuşmak için mikrofon iznini açman gerekiyor.");
            return;
        }

        var session = new SpeechSession();
        speech = session;
        var panel = BuildVoicePanel(session, out var transcript, out var bars);
        voicePanel = panel;
        SetLayout(BuildTopBar(), scroll, panel);
        var level = 0.15;
        session.Level += rms => level = Math.Clamp((rms + 2) / 12, 0.12, 1);
        session.PartialText += text => MainThread.BeginInvokeOnMainThread(() =>
        {
            transcript.Text = text;
            transcript.TextColor = Theme.Text;
        });
        session.Finished += text => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (speech != session)
            {
                return;
            }

            CloseVoice(panel);
            if (!string.IsNullOrWhiteSpace(text))
            {
                if (busy)
                {
                    input.Text = text.Trim();
                }
                else
                {
                    _ = SendAsync(text.Trim());
                }
            }
        });
        session.Failed += message => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (speech != session)
            {
                return;
            }

            CloseVoice(panel);
            _ = AlertAsync("Ses anlaşılamadı", message);
        });

        Motion.Loop(panel, "wave", t =>
        {
            for (var i = 0; i < bars.Count; i++)
            {
                var wave = 0.5 + 0.5 * Math.Sin(Math.PI * 2 * (t * 2 + i * 0.13));
                bars[i].HeightRequest = 8 + 34 * level * (0.35 + 0.65 * wave) * (0.6 + 0.4 * Math.Sin(i * 1.7 + 1));
            }
        }, 1000);
        try
        {
            session.Start();
        }
        catch (Exception ex)
        {
            session.Cancel();
            CloseVoice(panel);
            await AlertAsync("Ses tanıma başlatılamadı", ex.Message);
            return;
        }

        _ = Motion.Run(panel, "slide", t => panel.TranslationY = 200 * (1 - t), 260);
    }

    private View BuildVoicePanel(SpeechSession session, out Label transcript, out List<BoxView> bars)
    {
        var dot = new BoxView { WidthRequest = 8, HeightRequest = 8, CornerRadius = 4, Color = Theme.Danger, VerticalOptions = LayoutOptions.Center };
        Motion.Pulse(dot);
        var status = new HorizontalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.Center,
            Children = { dot, Ui.Text("Dinliyorum…", 13, Theme.Primary, medium: true) }
        };

        bars = [];
        var wave = new HorizontalStackLayout { Spacing = 4, HeightRequest = 44, HorizontalOptions = LayoutOptions.Center };
        for (var i = 0; i < 14; i++)
        {
            var bar = new BoxView { WidthRequest = 4, HeightRequest = 10, CornerRadius = 2, Color = Theme.Primary, VerticalOptions = LayoutOptions.Center };
            bars.Add(bar);
            wave.Add(bar);
        }

        transcript = Ui.Text("Konuşmaya başla…", 17, Theme.TextMuted);
        transcript.HorizontalTextAlignment = TextAlignment.Center;
        transcript.HorizontalOptions = LayoutOptions.Center;

        var cancel = new Border
        {
            WidthRequest = 48,
            HeightRequest = 48,
            BackgroundColor = Theme.NeutralTint,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = new IconView("close", 22, Theme.Text)
        };
        SemanticProperties.SetDescription(cancel, "Vazgeç");
        var finish = new Border
        {
            WidthRequest = 84,
            HeightRequest = 84,
            BackgroundColor = Theme.PrimaryTint,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = new Border
            {
                WidthRequest = 68,
                HeightRequest = 68,
                BackgroundColor = Theme.Primary,
                StrokeThickness = 0,
                StrokeShape = new Ellipse(),
                Content = new IconView("check", 30, Colors.White, 2.4f)
            }
        };
        SemanticProperties.SetDescription(finish, "Bitir ve gönder");
        var buttons = new HorizontalStackLayout
        {
            Spacing = 20,
            HorizontalOptions = LayoutOptions.Center,
            Children = { cancel, finish, new BoxView { WidthRequest = 48, Color = Colors.Transparent } }
        };

        var panel = new Border
        {
            BackgroundColor = Theme.Surface,
            Stroke = new SolidColorBrush(Theme.CardBorder),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(24, 24, 0, 0) },
            Padding = new Thickness(20, 18, 20, 18),
            Content = new VerticalStackLayout { Spacing = 12, Children = { status, wave, transcript, buttons } }
        };
        Ui.OnTap(cancel, () =>
        {
            session.Cancel();
            CloseVoice(panel);
        });
        Ui.OnTap(finish, () => session.Stop());
        return panel;
    }

    private void CloseVoice(View panel)
    {
        Motion.Stop(panel, "wave");
        speech = null;
        voicePanel = null;
        SetLayout(BuildTopBar(), scroll, composer);
    }
}
