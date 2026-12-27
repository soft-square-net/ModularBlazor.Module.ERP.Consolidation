namespace ModularBlazor.Module.ERP.Consolidation.Core.Translation;

/// <summary>An elimination rule's two accounts, for the calculation.</summary>
public sealed record EliminationInput(string Code, string DebitAccount, string CreditAccount);

/// <param name="DebitSide">What the account the entry debits holds as a credit balance (positive), after earlier rules.</param>
/// <param name="CreditSide">What the account the entry credits holds as a debit balance (positive), after earlier rules.</param>
/// <param name="Eliminated">The smaller of the two sides when both are positive, otherwise nothing.</param>
/// <param name="Difference">Credit side minus debit side before eliminating: what the two sides do not agree on. Shown, never forced.</param>
public sealed record EliminationOutcome(string Code, decimal DebitSide, decimal CreditSide, decimal Eliminated, decimal Difference);

/// <summary>
/// Works out intercompany eliminations from the group's translated balances (net per group account, debit positive). Rules run in the order given, each on the balances the earlier ones left,
/// so two rules on one account never eliminate the same money twice. The entries come back as net amounts per account (debit positive); they add up to nothing.
/// </summary>
public static class Eliminator
{
    public static (IReadOnlyList<EliminationOutcome> Outcomes, IReadOnlyDictionary<string, decimal> Entries) Run(IEnumerable<EliminationInput> rules, IReadOnlyDictionary<string, decimal> balances)
    {
        var running = new Dictionary<string, decimal>(balances, StringComparer.Ordinal);
        var entries = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var outcomes = new List<EliminationOutcome>();
        foreach (var rule in rules)
        {
            var debitSide = -running.GetValueOrDefault(rule.DebitAccount);
            var creditSide = running.GetValueOrDefault(rule.CreditAccount);
            var amount = debitSide > 0m && creditSide > 0m ? Math.Min(debitSide, creditSide) : 0m;
            outcomes.Add(new EliminationOutcome(rule.Code, debitSide, creditSide, amount, creditSide - debitSide));
            if (amount == 0m) continue;
            running[rule.DebitAccount] = running.GetValueOrDefault(rule.DebitAccount) + amount;
            running[rule.CreditAccount] = running.GetValueOrDefault(rule.CreditAccount) - amount;
            entries[rule.DebitAccount] = entries.GetValueOrDefault(rule.DebitAccount) + amount;
            entries[rule.CreditAccount] = entries.GetValueOrDefault(rule.CreditAccount) - amount;
        }
        return (outcomes, entries);
    }
}
