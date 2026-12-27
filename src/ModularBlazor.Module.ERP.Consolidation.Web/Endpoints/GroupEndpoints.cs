using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Chart;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Groups;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Mapping;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Reports;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.Web.Endpoints;

/// <summary>Groups of companies, each group's own chart of accounts, and the mapping of member companies' accounts to it.</summary>
public static class GroupEndpoints
{
    public sealed record NewGroup(GroupInput Input);
    public sealed record GroupEdit(int Version, GroupInput Input);
    public sealed record NewAccount(AccountInput Input);
    public sealed record AccountEdit(int Version, AccountInput Input);
    public sealed record NewRule(RuleInput Input);
    public sealed record RuleEdit(int Version, RuleInput Input);
    public sealed record NewMapping(MappingInput Input);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_ListGroups");
        group.MapGet("/{code}", GetAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_GetGroup");
        group.MapPost("/", CreateAsync).RequirePermission(ConsolidationPermissions.GroupsWrite).WithName("Consolidation_CreateGroup");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(ConsolidationPermissions.GroupsWrite).WithName("Consolidation_UpdateGroup");
        group.MapDelete("/{code}", DeleteAsync).RequirePermission(ConsolidationPermissions.GroupsWrite).WithName("Consolidation_DeleteGroup");

        group.MapGet("/{code}/chart", ListChartAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_ListChart");
        group.MapPost("/{code}/chart", CreateAccountAsync).RequirePermission(ConsolidationPermissions.ChartWrite).WithName("Consolidation_CreateAccount");
        group.MapPut("/{code}/chart/{account}", UpdateAccountAsync).RequirePermission(ConsolidationPermissions.ChartWrite).WithName("Consolidation_UpdateAccount");
        group.MapDelete("/{code}/chart/{account}", DeleteAccountAsync).RequirePermission(ConsolidationPermissions.ChartWrite).WithName("Consolidation_DeleteAccount");

        group.MapGet("/{code}/mapping", ListMappingsAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_ListMappings");
        group.MapGet("/{code}/accounts", ListMemberAccountsAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_ListMemberAccounts");
        group.MapGet("/{code}/translation", GetTranslationAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_GetTranslation");
        group.MapGet("/{code}/eliminations", ListRulesAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_ListEliminationRules");
        group.MapGet("/{code}/eliminations/result", GetEliminationsAsync).RequirePermission(ConsolidationPermissions.GroupsRead).WithName("Consolidation_GetEliminations");
        group.MapPost("/{code}/eliminations", CreateRuleAsync).RequirePermission(ConsolidationPermissions.EliminationsWrite).WithName("Consolidation_CreateEliminationRule");
        group.MapPut("/{code}/eliminations/{rule}", UpdateRuleAsync).RequirePermission(ConsolidationPermissions.EliminationsWrite).WithName("Consolidation_UpdateEliminationRule");
        group.MapDelete("/{code}/eliminations/{rule}", DeleteRuleAsync).RequirePermission(ConsolidationPermissions.EliminationsWrite).WithName("Consolidation_DeleteEliminationRule");
        group.MapGet("/{code}/runs", ListRunsAsync).RequirePermission(ConsolidationPermissions.RunsRead).WithName("Consolidation_ListRuns");
        group.MapGet("/{code}/runs/{year:int}/{month:int}", GetRunAsync).RequirePermission(ConsolidationPermissions.RunsRead).WithName("Consolidation_GetRun");
        group.MapPost("/{code}/runs", CreateRunAsync).RequirePermission(ConsolidationPermissions.RunsWrite).WithName("Consolidation_CreateRun");
        group.MapDelete("/{code}/runs/{year:int}/{month:int}", DeleteRunAsync).RequirePermission(ConsolidationPermissions.RunsWrite).WithName("Consolidation_DeleteRun");
        group.MapPost("/{code}/runs/{year:int}/{month:int}/finalize", FinalizeRunAsync).RequirePermission(ConsolidationPermissions.RunsFinalize).WithName("Consolidation_FinalizeRun");
        group.MapPost("/{code}/runs/{year:int}/{month:int}/reopen", ReopenRunAsync).RequirePermission(ConsolidationPermissions.RunsReopen).WithName("Consolidation_ReopenRun");
        group.MapGet("/{code}/reports/{kind}", GetReportAsync).RequirePermission(ConsolidationPermissions.ReportsRead).WithName("Consolidation_GetReport");
        group.MapGet("/{code}/reports/{kind}/export", ExportReportAsync).RequirePermission(ConsolidationPermissions.ReportsExport).WithName("Consolidation_ExportReport");
        group.MapPost("/{code}/mapping", SetMappingAsync).RequirePermission(ConsolidationPermissions.MappingWrite).WithName("Consolidation_SetMapping");
        group.MapDelete("/{code}/mapping/{id:int}", DeleteMappingAsync).RequirePermission(ConsolidationPermissions.MappingWrite).WithName("Consolidation_DeleteMapping");
    }

    /// <param name="activeOnly">Only groups that are switched on.</param>
    private static async Task<Results<Ok<IReadOnlyList<GroupDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct, bool activeOnly = false) =>
        (await sender.Send(new ListGroupsQuery(activeOnly), ct)).ToOkResult();

    private static async Task<Results<Ok<GroupDto>, ProblemHttpResult>> GetAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetGroupQuery(code), ct)).ToOkResult();

    private static async Task<Results<Created<GroupDto>, ProblemHttpResult>> CreateAsync(NewGroup b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateGroupCommand(b.Input), ct)).ToCreatedResult(x => $"groups/{x.Code}");

    private static async Task<Results<Ok<GroupDto>, ProblemHttpResult>> UpdateAsync(string code, GroupEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateGroupCommand(code, b.Version, b.Input), ct)).ToOkResult();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteGroupCommand(code), ct)).ToNoContentResult();

    private static async Task<Results<Ok<IReadOnlyList<GroupAccountDto>>, ProblemHttpResult>> ListChartAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListChartQuery(code), ct)).ToOkResult();

    private static async Task<Results<Created<GroupAccountDto>, ProblemHttpResult>> CreateAccountAsync(string code, NewAccount b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateAccountCommand(code, b.Input), ct)).ToCreatedResult(x => $"groups/{x.GroupCode}/chart/{x.Code}");

    private static async Task<Results<Ok<GroupAccountDto>, ProblemHttpResult>> UpdateAccountAsync(string code, string account, AccountEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateAccountCommand(code, account, b.Version, b.Input), ct)).ToOkResult();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAccountAsync(string code, string account, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteAccountCommand(code, account), ct)).ToNoContentResult();

    /// <param name="company">Only this member company's rows.</param>
    private static async Task<Results<Ok<IReadOnlyList<MappingDto>>, ProblemHttpResult>> ListMappingsAsync(string code, ISender sender, CancellationToken ct, string? company = null) =>
        (await sender.Send(new ListMappingsQuery(code, company), ct)).ToOkResult();

    /// <param name="company">Only this member company's accounts.</param>
    /// <param name="unmappedOnly">Only accounts with postings that are not mapped yet (header accounts left out).</param>
    private static async Task<Results<Ok<IReadOnlyList<MemberAccountDto>>, ProblemHttpResult>> ListMemberAccountsAsync(string code, ISender sender, CancellationToken ct, string? company = null, bool unmappedOnly = false) =>
        (await sender.Send(new ListMemberAccountsQuery(code, company, unmappedOnly), ct)).ToOkResult();

    /// <param name="year">The year of the period.</param>
    /// <param name="month">The month of the period, 1 to 12; the figures run to its last day.</param>
    private static async Task<Results<Ok<TranslationDto>, ProblemHttpResult>> GetTranslationAsync(string code, int year, int month, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetTranslationQuery(code, year, month), ct)).ToOkResult();

    private static async Task<Results<Ok<IReadOnlyList<EliminationRuleDto>>, ProblemHttpResult>> ListRulesAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListEliminationRulesQuery(code), ct)).ToOkResult();

    /// <param name="year">The year of the period.</param>
    /// <param name="month">The month of the period, 1 to 12.</param>
    private static async Task<Results<Ok<EliminationsDto>, ProblemHttpResult>> GetEliminationsAsync(string code, int year, int month, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetEliminationsQuery(code, year, month), ct)).ToOkResult();

    private static async Task<Results<Created<EliminationRuleDto>, ProblemHttpResult>> CreateRuleAsync(string code, NewRule b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateEliminationRuleCommand(code, b.Input), ct)).ToCreatedResult(x => $"groups/{x.GroupCode}/eliminations/{x.Code}");

    private static async Task<Results<Ok<EliminationRuleDto>, ProblemHttpResult>> UpdateRuleAsync(string code, string rule, RuleEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateEliminationRuleCommand(code, rule, b.Version, b.Input), ct)).ToOkResult();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteRuleAsync(string code, string rule, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteEliminationRuleCommand(code, rule), ct)).ToNoContentResult();

    private static async Task<Results<Ok<IReadOnlyList<RunSummaryDto>>, ProblemHttpResult>> ListRunsAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListRunsQuery(code), ct)).ToOkResult();

    private static async Task<Results<Ok<RunDto>, ProblemHttpResult>> GetRunAsync(string code, int year, int month, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetRunQuery(code, year, month), ct)).ToOkResult();

    private static async Task<Results<Created<RunSummaryDto>, ProblemHttpResult>> CreateRunAsync(string code, RunPeriod b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateRunCommand(code, b), ct)).ToCreatedResult(x => $"groups/{x.GroupCode}/runs/{x.Year}/{x.Month}");

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteRunAsync(string code, int year, int month, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteRunCommand(code, year, month), ct)).ToNoContentResult();

    private static async Task<Results<Ok<RunSummaryDto>, ProblemHttpResult>> FinalizeRunAsync(string code, int year, int month, FinalizeInput b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new FinalizeRunCommand(code, year, month, b.Version), ct)).ToOkResult();

    private static async Task<Results<Ok<RunSummaryDto>, ProblemHttpResult>> ReopenRunAsync(string code, int year, int month, ReopenInput b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new ReopenRunCommand(code, year, month, b.Version, b.Reason), ct)).ToOkResult();

    /// <param name="kind">trial-balance, balance-sheet or income-statement.</param>
    /// <param name="year">The year of the period.</param>
    /// <param name="month">The month of the period, 1 to 12.</param>
    private static async Task<Results<Ok<GroupReportDto>, ProblemHttpResult>> GetReportAsync(string code, string kind, int year, int month, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetGroupReportQuery(code, year, month, kind), ct)).ToOkResult();

    /// <param name="arabic">Arabic texts and a right-to-left sheet.</param>
    private static async Task<Results<Ok<ExportDto>, ProblemHttpResult>> ExportReportAsync(string code, string kind, int year, int month, ISender sender, CancellationToken ct, bool arabic = false) =>
        (await sender.Send(new ExportGroupReportQuery(code, year, month, kind, arabic), ct)).ToOkResult();

    private static async Task<Results<Ok<MappingDto>, ProblemHttpResult>> SetMappingAsync(string code, NewMapping b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new SetMappingCommand(code, b.Input), ct)).ToOkResult();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteMappingAsync(string code, int id, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteMappingCommand(code, id), ct)).ToNoContentResult();
}
