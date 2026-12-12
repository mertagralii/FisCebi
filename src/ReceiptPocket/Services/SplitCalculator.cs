using ReceiptPocket.Models;

namespace ReceiptPocket.Services;

public static class SplitCalculator
{
    public static (IReadOnlyList<PersonBalance> Balances, IReadOnlyList<Transfer> Transfers) Calculate(SplitEvent splitEvent)
    {
        var people = splitEvent.People;
        var paid = people.ToDictionary(p => p, _ => 0L);
        var exactShare = people.ToDictionary(p => p, _ => 0m);
        var totalCents = 0L;

        foreach (var receipt in splitEvent.Receipts)
        {
            foreach (var item in receipt.Items)
            {
                var cents = ToCents(item.Price);
                var sharers = splitEvent.SharersOf(item);
                if (sharers.Count == 0)
                {
                    continue;
                }

                totalCents += cents;
                if (paid.ContainsKey(receipt.Payer))
                {
                    paid[receipt.Payer] += cents;
                }

                foreach (var sharer in sharers)
                {
                    exactShare[sharer] += (decimal)cents / sharers.Count;
                }
            }
        }

        var share = people.ToDictionary(p => p, p => (long)Math.Floor(exactShare[p]));
        var missing = totalCents - share.Values.Sum();
        foreach (var person in people.OrderByDescending(p => exactShare[p] - Math.Floor(exactShare[p])).Take((int)Math.Max(0, missing)))
        {
            share[person] += 1;
        }

        var balances = people
            .Select(p => new PersonBalance(p, paid[p] / 100m, share[p] / 100m))
            .ToList();

        var open = people.ToDictionary(p => p, p => paid[p] - share[p]);
        var transfers = new List<Transfer>();
        while (true)
        {
            var debtor = people.Where(p => open[p] < 0).OrderBy(p => open[p]).FirstOrDefault();
            var creditor = people.Where(p => open[p] > 0).OrderByDescending(p => open[p]).FirstOrDefault();
            if (debtor is null || creditor is null)
            {
                break;
            }

            var amount = Math.Min(-open[debtor], open[creditor]);
            transfers.Add(new Transfer(debtor, creditor, amount / 100m));
            open[debtor] += amount;
            open[creditor] -= amount;
        }

        return (balances, transfers);
    }

    private static long ToCents(decimal amount) => (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
}
