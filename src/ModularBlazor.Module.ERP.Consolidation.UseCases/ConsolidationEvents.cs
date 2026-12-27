namespace ModularBlazor.Module.ERP.Consolidation.UseCases;

/// <summary>The events this module reads. It publishes none. G1 adds Finance's journal and account events.</summary>
public static class ConsolidationEvents
{
    /// <summary>MasterData's companies, to keep this module's copies.</summary>
    public const string CompanyChanged = "erp-masterdata.company-changed.v1";

    /// <summary>The patterns this module handles (the manifest's <c>Subscriptions</c>).</summary>
    public static IReadOnlyList<string> Subscriptions { get; } = [CompanyChanged];
}
