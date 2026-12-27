namespace ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;

/// <summary>
/// One day's exchange rate from <c>erp-masterdata.exchange-rate-changed.v1</c>: <see cref="Rate"/> units of <see cref="To"/> for one unit of <see cref="From"/>. A newer version replaces it;
/// an older or repeated one changes nothing. A removed rate stays as a row marked <see cref="Removed"/> so a late older event cannot bring it back. MasterData owns the rate; this is a copy.
/// </summary>
public sealed class RateCopy : AggregateRoot<int>, ITenantOwned
{
    private RateCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string From { get; private set; } = "";
    public string To { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public decimal Rate { get; private set; }
    public bool Removed { get; private set; }
    public int SourceVersion { get; private set; }

    public static RateCopy Create(string from, string to, DateOnly date, decimal rate, bool removed, int version)
    {
        var copy = new RateCopy { From = Rules.Currency(from), To = Rules.Currency(to), Date = date, SourceVersion = int.MinValue };
        copy.Apply(rate, removed, version);
        return copy;
    }

    /// <returns>False when the version is not newer than the copy's.</returns>
    public bool Apply(decimal rate, bool removed, int version)
    {
        if (version <= SourceVersion) return false;
        (Rate, Removed, SourceVersion) = (rate, removed, version);
        return true;
    }
}

public sealed class RateByKeySpec : SingleResultSpecification<RateCopy>
{
    public RateByKeySpec(string from, string to, DateOnly date) => Query.Where(r => r.From == from && r.To == to && r.Date == date);
}

/// <summary>The rates of the pairs between the given currencies (in either direction) up to a date, those still in force.</summary>
public sealed class RatesOfCurrenciesSpec : Specification<RateCopy>
{
    public RatesOfCurrenciesSpec(IEnumerable<string> currencies, DateOnly until)
    {
        var list = currencies.ToList();
        Query.Where(r => !r.Removed && r.Date <= until && list.Contains(r.From) && list.Contains(r.To)).AsNoTracking();
    }
}
