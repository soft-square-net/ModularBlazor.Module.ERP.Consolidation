using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.Core.Translation;

/// <summary>
/// Looks up the closing and the average rate of a currency pair from the daily rates entered in MasterData. A pair with a rate entered only the other way round is used inverted (1 / rate);
/// a rate entered both ways on one day uses the direct one. Nothing is triangulated through a third currency. A currency to itself is 1.
/// </summary>
public sealed class RateBook
{
    private readonly Dictionary<(string From, string To), List<(DateOnly Date, decimal Rate)>> _series = [];

    public RateBook(IEnumerable<RateCopy> rates)
    {
        var live = rates.Where(r => !r.Removed && r.Rate > 0m).ToList();
        foreach (var group in live.GroupBy(r => (r.From, r.To))) _series[group.Key] = [.. group.Select(r => (r.Date, r.Rate))];
        foreach (var group in live.GroupBy(r => (From: r.To, To: r.From)))
        {
            var direct = _series.GetValueOrDefault(group.Key);
            var inverted = group.Where(r => direct is null || direct.All(d => d.Date != r.Date)).Select(r => (r.Date, Rate: 1m / r.Rate)).ToList();
            if (direct is null) _series[group.Key] = inverted; else direct.AddRange(inverted);
        }
        foreach (var list in _series.Values) list.Sort((a, b) => a.Date.CompareTo(b.Date));
    }

    /// <summary>The rate in force on a date: the latest one entered on or before it, or null when there is none.</summary>
    public decimal? Closing(string from, string to, DateOnly asOf)
    {
        if (from == to) return 1m;
        if (!_series.TryGetValue((from, to), out var list)) return null;
        for (var i = list.Count - 1; i >= 0; i--) if (list[i].Date <= asOf) return list[i].Rate;
        return null;
    }

    /// <summary>The mean of the rates entered in the month; when none was entered in it, the rate in force when the month began; null when there is none.</summary>
    public decimal? Average(string from, string to, int year, int month)
    {
        if (from == to) return 1m;
        if (!_series.TryGetValue((from, to), out var list)) return null;
        var first = new DateOnly(year, month, 1);
        var inMonth = list.Where(r => r.Date >= first && r.Date <= EndOf(year, month)).Select(r => r.Rate).ToList();
        return inMonth.Count > 0 ? inMonth.Average() : Closing(from, to, first.AddDays(-1));
    }

    public static DateOnly EndOf(int year, int month) => new(year, month, DateTime.DaysInMonth(year, month));
}
