namespace ModularBlazor.Module.ERP.Consolidation.UseCases;

public static class ConsolidationPermissions
{
    public const string Read = "erp-consolidation.read";
    public const string GroupsRead = "erp-consolidation.groups.read";
    public const string GroupsWrite = "erp-consolidation.groups.write";
    public const string ChartWrite = "erp-consolidation.chart.write";
    public const string MappingWrite = "erp-consolidation.mapping.write";
    public const string EliminationsWrite = "erp-consolidation.eliminations.write";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "View the consolidation dashboard"),
        new(GroupsRead, "View groups, their member companies and shares, the group chart, the account mapping, the translation and the eliminations"),
        new(GroupsWrite, "Make, change and delete groups, and choose their member companies, parent and ownership shares (every member company must be one the user may see)"),
        new(ChartWrite, "Add, change and delete the accounts of a group's chart"),
        new(MappingWrite, "Map a member company's accounts to the group's accounts, and remove a mapping"),
        new(EliminationsWrite, "Add, change and delete a group's intercompany elimination rules")
    ];
}
