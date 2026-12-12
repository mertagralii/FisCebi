using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ReceiptEditPage : AppPage
{
    private readonly Receipt working;
    private readonly bool isNew;
    private readonly ReceiptForm form;
    private readonly List<VisualElement> animated = [];

    private readonly Func<Receipt, Task>? onDraftSaved;

    public ReceiptEditPage(Guid? receiptId)
        : this(receiptId is { } id ? ReceiptStore.Instance.Find(id)?.Clone() : null, null, false)
    {
    }

    public ReceiptEditPage(Receipt draft, Func<Receipt, Task> onSaved)
        : this(draft.Clone(), onSaved, true)
    {
    }

    private ReceiptEditPage(Receipt? existing, Func<Receipt, Task>? onSaved, bool isDraft)
    {
        onDraftSaved = onSaved;
        isNew = existing is null || isDraft;
        working = existing ?? new Receipt { Date = DateTime.Today, Category = "Market" };
        form = new ReceiptForm(working, aiTags: false, editableItems: true);

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));
        foreach (var section in form.Sections)
        {
            body.Add(section);
            animated.Add(section);
        }

        SetLayout(
            Ui.TopBar(onSaved is not null ? "Fişi düzelt" : isNew ? "Elle fiş ekle" : "Fişi düzenle", leading: "close", onLeading: () => Navigation.PopAsync()),
            Ui.Scroll(body),
            Ui.Footer(
                (Ui.Button("Vazgeç", null, ButtonKind.Secondary, () => Navigation.PopAsync()), 0),
                (Ui.Button("Kaydet", "check", ButtonKind.Primary, SaveAsync), 0)));
    }

    protected override void OnFirstAppearing() => Motion.Enter(animated);

    private async Task SaveAsync()
    {
        if (!form.TryApply(working))
        {
            return;
        }

        if (onDraftSaved is not null)
        {
            await onDraftSaved(working);
            await Navigation.PopAsync();
        }
        else if (isNew)
        {
            ReceiptStore.Instance.Add(working);
            AppState.Month = new DateTime(working.Date.Year, working.Date.Month, 1);
            AppState.ShowHomeOnReturn = true;
            await Navigation.PopToRootAsync();
        }
        else
        {
            ReceiptStore.Instance.Update(working);
            await Navigation.PopAsync();
        }
    }
}
