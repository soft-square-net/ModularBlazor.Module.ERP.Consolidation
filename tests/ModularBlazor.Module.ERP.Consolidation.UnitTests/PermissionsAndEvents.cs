using ModularBlazor.Module.ERP.Consolidation.UseCases;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class PermissionsAndEvents
{
    [Fact]
    public void ThePermissionsAreUnderThePrefix()
    {
        ConsolidationPermissions.All.Select(p => p.Name).ShouldBe(
            ["erp-consolidation.read", "erp-consolidation.groups.read", "erp-consolidation.groups.write", "erp-consolidation.chart.write", "erp-consolidation.mapping.write", "erp-consolidation.eliminations.write",
             "erp-consolidation.runs.read", "erp-consolidation.runs.write", "erp-consolidation.runs.finalize", "erp-consolidation.runs.reopen",
             "erp-consolidation.reports.read", "erp-consolidation.reports.export", "erp-consolidation.replay"]);
        ConsolidationPermissions.All.ShouldAllBe(p => p.Name.StartsWith("erp-consolidation."));
    }

    [Fact]
    public void TheCompanyAccountJournalAndRateEventsAreRead() =>
        ConsolidationEvents.Subscriptions.ShouldBe(["erp-masterdata.company-changed.v1", "erp-finance.account-changed.v1", "erp-finance.journal-posted.v1", "erp-masterdata.exchange-rate-changed.v1"]);
}
