namespace ModularBlazor.Module.ERP.Consolidation.UseCases;

public static class ConsolidationPermissions
{
    public const string Read = "erp-consolidation.read";
    public const string GroupsRead = "erp-consolidation.groups.read";
    public const string GroupsWrite = "erp-consolidation.groups.write";
    public const string ChartWrite = "erp-consolidation.chart.write";
    public const string MappingWrite = "erp-consolidation.mapping.write";
    public const string EliminationsWrite = "erp-consolidation.eliminations.write";
    public const string RunsRead = "erp-consolidation.runs.read";
    public const string RunsWrite = "erp-consolidation.runs.write";
    public const string RunsFinalize = "erp-consolidation.runs.finalize";
    public const string RunsReopen = "erp-consolidation.runs.reopen";
    public const string ReportsRead = "erp-consolidation.reports.read";
    public const string ReportsExport = "erp-consolidation.reports.export";
    public const string Replay = "erp-consolidation.replay";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "View the consolidation dashboard"),
        new(GroupsRead, "View groups, their member companies and shares, the group chart, the account mapping, the translation and the eliminations"),
        new(GroupsWrite, "Make, change and delete groups, and choose their member companies, parent and ownership shares (every member company must be one the user may see)"),
        new(ChartWrite, "Add, change and delete the accounts of a group's chart"),
        new(MappingWrite, "Map a member company's accounts to the group's accounts, and remove a mapping"),
        new(EliminationsWrite, "Add, change and delete a group's intercompany elimination rules"),
        new(RunsRead, "View consolidation runs and, for a final run, its frozen figures (only when the user may read every member company)"),
        new(RunsWrite, "Start a consolidation run for a period and delete one that was never made final"),
        new(RunsFinalize, "Make a consolidation run final, which freezes its figures, rates and mapping"),
        new(RunsReopen, "Reopen a final consolidation run, with a reason that stays in its history"),
        new(ReportsRead, "View the group reports: trial balance, balance sheet and income statement (only the member companies the user may read)"),
        new(ReportsExport, "Export the group reports to Excel"),
        new(Replay, "Send the consolidation run events again, for a module that joined later (Reporting)")
    ];
}
