namespace ModularBlazor.Module.ERP.Consolidation.UseCases;

/// <summary>The events this module reads, and the one it publishes (<see cref="RunChanged"/>).</summary>
public static class ConsolidationEvents
{
    /// <summary>MasterData's companies, to keep this module's copies.</summary>
    public const string CompanyChanged = "erp-masterdata.company-changed.v1";

    /// <summary>Finance's accounts (code, names, type, header or not), for the members' charts.</summary>
    public const string AccountChanged = "erp-finance.account-changed.v1";

    /// <summary>Finance's posted journal entries, added up per account and month.</summary>
    public const string JournalPosted = "erp-finance.journal-posted.v1";

    /// <summary>MasterData's daily exchange rates, for the translation into the group currency.</summary>
    public const string ExchangeRateChanged = "erp-masterdata.exchange-rate-changed.v1";

    /// <summary>Published when a run is made final or reopened (and by the replay), with the group's result, for Reporting's Group tile.</summary>
    public const string RunChanged = "erp-consolidation.run-changed.v1";

    /// <summary>The patterns this module handles (the manifest's <c>Subscriptions</c>).</summary>
    public static IReadOnlyList<string> Subscriptions { get; } = [CompanyChanged, AccountChanged, JournalPosted, ExchangeRateChanged];
}
