using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public enum ProposalKind
{
    Add,
    Update,
    Delete
}

public sealed class ReceiptProposal
{
    public ProposalKind Kind { get; init; }
    public Receipt Draft { get; set; } = new();
    public Guid? TargetId { get; init; }
    public byte[]? Photo { get; init; }
    public JsonObject? Patch { get; init; }
}

public sealed class AssistantReply
{
    public string Text { get; set; } = "";
    public List<Receipt> Receipts { get; } = [];
    public List<ReceiptProposal> Proposals { get; } = [];
}

public sealed class AssistantService
{
    private const int MaxToolRounds = 6;

    private readonly JsonArray messages = [];
    private readonly List<string> pendingNotes = [];
    private readonly string systemPrompt;

    public AssistantService()
    {
        systemPrompt = BuildSystemPrompt();
    }

    public void AddNote(string note) => pendingNotes.Add(note);

    public async Task<AssistantReply> SendAsync(string userText)
    {
        await AnalyzerProvider.GetAsync();
        if (AnalyzerProvider.Client is not { } client)
        {
            return DemoReply(userText);
        }

        var content = new JsonArray();
        var sentNotes = pendingNotes.ToList();
        if (sentNotes.Count > 0)
        {
            content.Add(new JsonObject
            {
                ["type"] = "text",
                ["text"] = "Uygulamadan not: " + string.Join(" ", sentNotes)
            });
        }

        content.Add(new JsonObject { ["type"] = "text", ["text"] = userText });
        var turnStart = messages.Count;
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = content });

        var reply = new AssistantReply();
        var text = new StringBuilder();
        var finalText = "";
        try
        {
            for (var round = 0; round < MaxToolRounds; round++)
            {
                var body = new JsonObject
                {
                    ["max_tokens"] = 8000,
                    ["system"] = systemPrompt,
                    ["tools"] = Tools(),
                    ["tool_choice"] = new JsonObject { ["type"] = round == MaxToolRounds - 1 ? "none" : "auto" },
                    ["messages"] = messages.DeepClone()
                };
                var response = await client.SendAsync(body, AiFeature.Assistant);
                var blocks = response["content"] as JsonArray ?? [];
                messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = blocks.DeepClone() });

                var results = new JsonArray();
                var roundText = new StringBuilder();
                foreach (var block in blocks)
                {
                    var type = block?["type"]?.GetValue<string>();
                    if (type == "text")
                    {
                        roundText.Append(block!["text"]?.GetValue<string>());
                    }
                    else if (type == "tool_use")
                    {
                        results.Add(new JsonObject
                        {
                            ["type"] = "tool_result",
                            ["tool_use_id"] = block!["id"]?.GetValue<string>(),
                            ["content"] = SafeRunTool(block, reply)
                        });
                    }
                }

                text.Append(roundText);
                if (response["stop_reason"]?.GetValue<string>() != "tool_use" || results.Count == 0)
                {
                    finalText = roundText.ToString();
                    break;
                }

                messages.Add(new JsonObject { ["role"] = "user", ["content"] = results });
            }
        }
        catch
        {
            while (messages.Count > turnStart)
            {
                messages.RemoveAt(messages.Count - 1);
            }

            throw;
        }

        pendingNotes.RemoveRange(0, sentNotes.Count);
        reply.Text = (finalText.Trim().Length > 0 ? finalText : text.ToString()).Trim();
        return reply;
    }

    private static string SafeRunTool(JsonNode block, AssistantReply reply)
    {
        try
        {
            return RunTool(block, reply);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            return "Araç girdisi okunamadı; alan türlerini kontrol edip tekrar dene.";
        }
    }

    private static string RunTool(JsonNode block, AssistantReply reply)
    {
        var name = block["name"]?.GetValue<string>();
        var input = block["input"] as JsonObject ?? new JsonObject();
        switch (name)
        {
            case "show_receipts":
            {
                var found = (input["ids"] as JsonArray ?? [])
                    .Select(id => Find(id?.GetValue<string>()))
                    .OfType<Receipt>()
                    .Where(r => reply.Receipts.All(x => x.Id != r.Id))
                    .ToList();
                reply.Receipts.AddRange(found);
                return found.Count == 0 ? "Bu kimliklerle fiş bulunamadı." : $"{found.Count} fiş kullanıcıya kart olarak gösterildi.";
            }
            case "propose_add_receipt":
            {
                var draft = ApplyPatch(input, new Receipt { Date = DateTime.Today, Category = "Diğer" });
                if (string.IsNullOrWhiteSpace(draft.Merchant) || draft.Total <= 0)
                {
                    return "Mağaza adı ve tutar gerekli. Kullanıcıya sor.";
                }

                reply.Proposals.Add(new ReceiptProposal { Kind = ProposalKind.Add, Draft = draft });
                return "Onay kartı gösterildi. Kullanıcı 'Ekle' derse kaydedilecek; henüz kaydedilmedi.";
            }
            case "propose_update_receipt":
            {
                if (Find(input["id"]?.GetValue<string>()) is not { } existing)
                {
                    return "Bu kimlikle fiş bulunamadı.";
                }

                var draft = ApplyPatch(input, existing.Clone());
                reply.Proposals.Add(new ReceiptProposal
                {
                    Kind = ProposalKind.Update,
                    Draft = draft,
                    TargetId = existing.Id,
                    Patch = (JsonObject)input.DeepClone()
                });
                return "Değişiklik için onay kartı gösterildi; kullanıcı onaylarsa kaydedilecek.";
            }
            case "propose_delete_receipt":
            {
                if (Find(input["id"]?.GetValue<string>()) is not { } existing)
                {
                    return "Bu kimlikle fiş bulunamadı.";
                }

                reply.Proposals.Add(new ReceiptProposal { Kind = ProposalKind.Delete, Draft = existing.Clone(), TargetId = existing.Id });
                return "Silme için onay kartı gösterildi; kullanıcı onaylarsa silinecek.";
            }
            default:
                return "Bilinmeyen araç.";
        }
    }

    public static Receipt ApplyPatch(JsonObject input, Receipt draft)
    {
        if (input["merchant"]?.GetValue<string>() is { Length: > 0 } merchant)
        {
            draft.Merchant = merchant.Trim();
        }

        if (input["date"]?.GetValue<string>() is { } date &&
            DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) &&
            parsed.Date != draft.Date.Date)
        {
            draft.Date = parsed;
            draft.HasTime = false;
        }

        if (input["total"] is JsonValue total && total.TryGetValue<decimal>(out var amount))
        {
            draft.Total = Math.Round(amount, 2);
        }

        if (input["category"]?.GetValue<string>() is { } category && Theme.Categories.Contains(category))
        {
            draft.Category = category;
        }

        if (input["payment"]?.GetValue<string>() is { } payment)
        {
            draft.Payment = payment is "Kredi kartı" or "Nakit" ? payment : "";
        }

        if (input["items"] is JsonArray items)
        {
            draft.Items = items.OfType<JsonObject>()
                .Select(i => new ReceiptItem
                {
                    Name = i["name"]?.GetValue<string>() ?? "",
                    Price = i["price"] is JsonValue p && p.TryGetValue<decimal>(out var price) ? Math.Round(price, 2) : 0
                })
                .Where(i => i.Name.Length > 0)
                .ToList();
        }

        return draft;
    }

    public static string ShortId(Guid id) => id.ToString("N")[..8];

    private static Receipt? Find(string? shortId) =>
        string.IsNullOrWhiteSpace(shortId)
            ? null
            : ReceiptStore.Instance.All.FirstOrDefault(r => ShortId(r.Id) == shortId.Trim().ToLowerInvariant());

    private static string BuildSystemPrompt()
    {
        var today = DateTime.Today;
        var since = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
        var lines = ReceiptStore.Instance.All
            .Where(r => r.Date >= since)
            .Select(r =>
            {
                var items = r.Items.Count == 0 ? "" : " | kalemler: " + string.Join("; ", r.Items.Select(i => $"{i.Name} {Theme.Money(i.Price)}"));
                var payment = string.IsNullOrWhiteSpace(r.Payment) ? "" : $" | {r.Payment}";
                return $"- [{ShortId(r.Id)}] {r.Date:yyyy-MM-dd} | {r.Merchant} | {r.Category} | {Theme.Money(r.Total)} TL{payment}{items}";
            });

        return $"""
            Sen FişCebi uygulamasının harcama asistanısın. Kullanıcının adı {AppState.UserName}. Bugün {today:yyyy-MM-dd} ({today.ToString("dddd", Theme.Culture)}).
            Kullanıcının son 6 aydaki fişleri aşağıda; köşeli parantezdeki kısa kimlikle araçlara verebilirsin:
            {string.Join("\n", lines)}

            Kurallar:
            - Türkçe, kısa ve samimi cevap ver; en fazla 3-4 cümle. Markdown başlık, tablo ya da yıldızlı kalın yazı kullanma.
            - Tutarları "1.234,50 TL" biçiminde yaz. Hesapları yukarıdaki verilere dayanarak yap; veride olmayan bir şeyi uydurma.
            - Cevabında belirli fişlerden söz ediyorsan show_receipts ile en fazla 4 fişi göster.
            - Araç çağırmadan önce açıklama yazma; cevabını araçlardan sonra tek seferde yaz.
            - Kullanıcı fiş eklemek, düzeltmek ya da silmek isterse ilgili propose_ aracını çağır. Bu araçlar yalnızca onay kartı gösterir; kullanıcı kartta onaylamadan hiçbir şey kaydedilmez. Kaydettim deme; "onaylarsan eklerim" gibi konuş.
            - Fiş eklerken tarih verilmemişse bugünü, kategori açık değilse en uygun kategoriyi seç. Mağaza adı ya da tutar eksikse önce sor.
            - Kategoriler: {string.Join(", ", Theme.Categories)}.
            - Mesajın başında "Uygulamadan not" varsa bu, kullanıcının kartlarda yaptığı onay ve değişikliklerdir; verileri buna göre güncel kabul et.
            """;
    }

    private static JsonArray Tools()
    {
        JsonObject Prop(string type, string description) => new() { ["type"] = type, ["description"] = description };

        var categories = new JsonArray(Theme.Categories.Select(c => (JsonNode?)JsonValue.Create(c)).ToArray());
        JsonObject ReceiptFields(bool withId)
        {
            var props = new JsonObject();
            if (withId)
            {
                props["id"] = Prop("string", "Fişin kısa kimliği, örn. 3fa85f64");
            }

            props["merchant"] = Prop("string", "Mağaza adı");
            props["date"] = Prop("string", "Tarih, yyyy-MM-dd");
            props["total"] = Prop("number", "Toplam tutar, TL");
            props["category"] = new JsonObject { ["type"] = "string", ["enum"] = categories.DeepClone() };
            props["payment"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("Kredi kartı", "Nakit", "") };
            props["items"] = new JsonObject
            {
                ["type"] = "array",
                ["items"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["name"] = Prop("string", "Kalem adı"), ["price"] = Prop("number", "Fiyat, TL") },
                    ["required"] = new JsonArray("name", "price")
                }
            };
            return props;
        }

        return
        [
            new JsonObject
            {
                ["name"] = "show_receipts",
                ["description"] = "Cevabın altında fişleri kart olarak gösterir. Kısa kimlikleri ver.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["ids"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } } },
                    ["required"] = new JsonArray("ids")
                }
            },
            new JsonObject
            {
                ["name"] = "propose_add_receipt",
                ["description"] = "Yeni fiş için kullanıcıya onay kartı gösterir. Kullanıcı onaylamadan kaydedilmez.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = ReceiptFields(false),
                    ["required"] = new JsonArray("merchant", "total", "category", "date")
                }
            },
            new JsonObject
            {
                ["name"] = "propose_update_receipt",
                ["description"] = "Var olan bir fişte değişiklik için onay kartı gösterir. Sadece değişen alanları ver.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = ReceiptFields(true),
                    ["required"] = new JsonArray("id")
                }
            },
            new JsonObject
            {
                ["name"] = "propose_delete_receipt",
                ["description"] = "Bir fişi silmek için onay kartı gösterir.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["id"] = Prop("string", "Fişin kısa kimliği") },
                    ["required"] = new JsonArray("id")
                }
            }
        ];
    }

    private static AssistantReply DemoReply(string userText)
    {
        var month = ReceiptStore.Instance.ForMonth(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        var top = month.GroupBy(r => r.Category).OrderByDescending(g => g.Sum(r => r.Total)).FirstOrDefault();
        var reply = new AssistantReply
        {
            Text = top is null
                ? "Demo modundayım. API anahtarı eklenince fişlerin hakkında gerçek cevaplar veririm."
                : $"Demo modundayım. Bu ay en çok {top.Key} kategorisine {Theme.Money(top.Sum(r => r.Total))} TL harcadın. API anahtarı eklenince sorularını gerçekten yanıtlarım."
        };
        reply.Receipts.AddRange(top?.OrderByDescending(r => r.Total).Take(2) ?? []);
        return reply;
    }
}
