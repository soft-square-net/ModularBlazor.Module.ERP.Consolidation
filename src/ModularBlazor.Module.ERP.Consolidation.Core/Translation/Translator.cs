using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.Core.Translation;

/// <summary>One member's postings of one month on one account, already mapped to a group account.</summary>
public sealed record MappedPosting(string GroupAccount, string GroupType, int Year, int Month, decimal Debit, decimal Credit);

/// <summary>A rate the translation needed and could not find (<see cref="Kind"/> is closing or average).</summary>
public sealed record RateGap(string From, string To, string Kind, string Period);

/// <summary>A rate the translation used (<see cref="Kind"/> is closing or average; <see cref="Period"/> is the month).</summary>
public sealed record RateUsed(string From, string To, string Kind, string Period, decimal Rate);

/// <summary>What one member's postings come to in the group currency, per group account (net, debit positive), plus the two balancing lines.</summary>
public sealed record MemberTranslation(IReadOnlyDictionary<string, decimal> Accounts, decimal PriorYears, decimal Reserve, IReadOnlyList<RateGap> Gaps, IReadOnlyList<RateUsed> Rates);

/// <summary>
/// Translates a member company's postings into the group currency up to the end of a period (<c>year</c>, <c>month</c>), on the group account each is mapped to:
/// assets and liabilities, everything to the period's end, at the closing rate of the period's last day; equity, every month's movement at that month's average rate (the rate at which it
/// arose, to the month); revenue and expenses, the months of the year up to the period, each at its own average rate. The results of earlier years are one line (<c>PriorYears</c>), at
/// their months' average rates. The <c>Reserve</c> is what is left to make the member's lines add up to nothing again, the usual translation difference. Each line is rounded to two decimals
/// first and the reserve taken from the rounded lines, so the member always balances exactly. A rate that is missing is reported as a gap and that amount counts as zero.
/// </summary>
public static class Translator
{
    public static MemberTranslation Translate(string memberCurrency, string groupCurrency, IEnumerable<MappedPosting> postings, RateBook rates, int year, int month)
    {
        var end = RateBook.EndOf(year, month);
        var gaps = new List<RateGap>();
        var seen = new HashSet<string>();
        var used = new Dictionary<string, RateUsed>();
        decimal? Rate(string kind, int y, int m)
        {
            var value = kind == "closing" ? rates.Closing(memberCurrency, groupCurrency, end) : rates.Average(memberCurrency, groupCurrency, y, m);
            var period = kind == "closing" ? $"{year:0000}-{month:00}" : $"{y:0000}-{m:00}";
            if (value is null && seen.Add(kind + period)) gaps.Add(new RateGap(memberCurrency, groupCurrency, kind, period));
            if (value is { } found && memberCurrency != groupCurrency) used[kind + period] = new RateUsed(memberCurrency, groupCurrency, kind, period, found);
            return value;
        }

        var accounts = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var prior = 0m;
        foreach (var p in postings.Where(p => p.Year < year || (p.Year == year && p.Month <= month)))
        {
            var net = p.Debit - p.Credit;
            if (net == 0m) continue;
            var type = p.GroupType.ToLowerInvariant();
            var pnl = type is GroupAccountTypes.Revenue or GroupAccountTypes.Expense;
            if (pnl && p.Year < year)
            {
                if (Rate("average", p.Year, p.Month) is { } r) prior += net * r;
                continue;
            }
            var rate = type is GroupAccountTypes.Asset or GroupAccountTypes.Liability ? Rate("closing", year, month) : Rate("average", p.Year, p.Month);
            if (rate is { } value) accounts[p.GroupAccount] = accounts.GetValueOrDefault(p.GroupAccount) + net * value;
        }

        var rounded = accounts.ToDictionary(kv => kv.Key, kv => Math.Round(kv.Value, 2, MidpointRounding.AwayFromZero));
        var priorRounded = Math.Round(prior, 2, MidpointRounding.AwayFromZero);
        return new MemberTranslation(rounded, priorRounded, -(rounded.Values.Sum() + priorRounded), gaps, [.. used.Values.OrderBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.Period, StringComparer.Ordinal)]);
    }
}
