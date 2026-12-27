using System.Text.Json;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;

public sealed record RunSummaryDto(int Id, string GroupCode, int Year, int Month, string Status, DateTimeOffset? FinalizedAt, string? FinalizedBy, int Version);

/// <param name="Note">The reason, when a final run was reopened.</param>
public sealed record RunEntryDto(string Action, DateTimeOffset At, string By, string? Note);

public sealed record FrozenMappingDto(string CompanyCode, string MemberAccount, string GroupAccount);

public sealed record FrozenRuleDto(string Code, string DebitAccount, string CreditAccount);

/// <summary>Everything a run shows: the translated balances (with the rates used), the eliminations, and the mapping and elimination rules they came from.</summary>
public sealed record RunFigures(TranslationDto Translation, EliminationsDto Eliminations, IReadOnlyList<FrozenMappingDto> Mapping, IReadOnlyList<FrozenRuleDto> Rules);

/// <param name="Frozen">The figures are the stored ones of a final run; otherwise they are worked out now.</param>
/// <param name="Restricted">The figures are left out (a final run) or partial (a draft) because the caller may not read every member company.</param>
public sealed record RunDto(RunSummaryDto Run, IReadOnlyList<RunEntryDto> History, bool Frozen, bool Restricted, RunFigures? Figures);

public sealed record RunPeriod(int Year, int Month);

public sealed record ReopenInput(int Version, string? Reason);

public sealed record FinalizeInput(int Version);

internal static class RunDtos
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static RunSummaryDto Summary(ConsolidationRun r) => new(r.Id, r.GroupCode, r.Year, r.Month, r.Status, r.FinalizedAt, r.FinalizedBy, r.Version);

    public static IReadOnlyList<RunEntryDto> History(ConsolidationRun r) => [.. r.History.OrderBy(h => h.At).ThenBy(h => h.Id).Select(h => new RunEntryDto(h.Action, h.At, h.By, h.Note))];

    public static string? Validate(int year, int month) => year is < 2000 or > 2100 || month is < 1 or > 12 ? "Choose a year from 2000 and a month from 1 to 12." : null;
}

/// <summary>Builds the figures of a period from the current copies: the translation, the eliminations, and the mapping and rules in force.</summary>
internal sealed class RunFiguresBuilder(EliminationReader eliminations, IReadRepository<AccountMapping> mappings, IReadRepository<EliminationRule> rules)
{
    public async Task<RunFigures> BuildAsync(TranslationDto translation, CancellationToken ct) => new(
        translation, await eliminations.ComputeAsync(translation, ct),
        [.. (await mappings.ListAsync(new MappingsSpec(translation.Group, null), ct)).OrderBy(m => m.CompanyCode).ThenBy(m => m.MemberAccount, StringComparer.Ordinal).Select(m => new FrozenMappingDto(m.CompanyCode, m.MemberAccount, m.GroupAccountCode))],
        [.. (await rules.ListAsync(new EliminationRulesSpec(translation.Group, activeOnly: true), ct)).Select(r => new FrozenRuleDto(r.Code, r.DebitAccount, r.CreditAccount))]);
}

public sealed record ListRunsQuery(string Group) : IQuery<Result<IReadOnlyList<RunSummaryDto>>>;

public sealed class ListRunsHandler(IReadRepository<Group> groups, IReadRepository<ConsolidationRun> runs) : IQueryHandler<ListRunsQuery, Result<IReadOnlyList<RunSummaryDto>>>
{
    public async ValueTask<Result<IReadOnlyList<RunSummaryDto>>> Handle(ListRunsQuery query, CancellationToken ct)
    {
        var code = Rules.Code(query.Group);
        if (await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct) is null) return Result<IReadOnlyList<RunSummaryDto>>.NotFound($"There is no group {query.Group}.");
        return Result<IReadOnlyList<RunSummaryDto>>.Success([.. (await runs.ListAsync(new RunsOfGroupSpec(code), ct)).Select(RunDtos.Summary)]);
    }
}

public sealed record GetRunQuery(string Group, int Year, int Month) : IQuery<Result<RunDto>>;

/// <summary>
/// A run with its history. A final run shows its stored figures, but only to a caller who may read every member company (otherwise they are left out and <c>Restricted</c> says so); a draft or
/// reopened run shows figures worked out now, limited to the members the caller may read like the translation.
/// </summary>
public sealed class GetRunHandler(IReadRepository<Group> groups, IReadRepository<ConsolidationRun> runs, TranslationReader translation, EliminationReader eliminations,
    IReadRepository<AccountMapping> mappings, IReadRepository<EliminationRule> rules, CompanyScopes scopes) : IQueryHandler<GetRunQuery, Result<RunDto>>
{
    public async ValueTask<Result<RunDto>> Handle(GetRunQuery query, CancellationToken ct)
    {
        var code = Rules.Code(query.Group);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct);
        if (group is null) return Result<RunDto>.NotFound($"There is no group {query.Group}.");
        var run = await runs.FirstOrDefaultAsync(new RunByPeriodSpec(code, query.Year, query.Month), ct);
        if (run is null) return Result<RunDto>.NotFound($"There is no run for {query.Group} in {query.Year}-{query.Month:00}.");

        if (run.IsFinal)
        {
            var members = group.Members.Select(m => m.CompanyCode).ToList();
            var all = (await scopes.AllowedAsync(ConsolidationPermissions.GroupsRead, members, ct)).Count == members.Count;
            var figures = all ? JsonSerializer.Deserialize<RunFigures>(run.Snapshot!, RunDtos.Json) : null;
            return new RunDto(RunDtos.Summary(run), RunDtos.History(run), true, !all, figures);
        }

        var translated = await translation.ReadAsync(new GetTranslationQuery(code, run.Year, run.Month), ct);
        if (!translated.IsSuccess) return translated.As<TranslationDto, RunDto>();
        var live = await new RunFiguresBuilder(eliminations, mappings, rules).BuildAsync(translated.Value, ct);
        return new RunDto(RunDtos.Summary(run), RunDtos.History(run), false, translated.Value.Restricted, live);
    }
}

public sealed record CreateRunCommand(string Group, RunPeriod Period) : ICommand<Result<RunSummaryDto>>;

public sealed class CreateRunHandler(IReadRepository<Group> groups, IRepository<ConsolidationRun> runs, IAccessScopes access, TimeProvider clock) : ICommandHandler<CreateRunCommand, Result<RunSummaryDto>>
{
    public async ValueTask<Result<RunSummaryDto>> Handle(CreateRunCommand command, CancellationToken ct)
    {
        var code = Rules.Code(command.Group);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct);
        if (group is null) return Result<RunSummaryDto>.NotFound($"There is no group {command.Group}.");
        if (!group.IsActive) return Result<RunSummaryDto>.Invalid(new ValidationError($"The group {code} is switched off."));
        var (year, month) = (command.Period.Year, command.Period.Month);
        if (RunDtos.Validate(year, month) is { } bad) return Result<RunSummaryDto>.Invalid(new ValidationError(bad));
        if (await runs.FirstOrDefaultAsync(new RunByPeriodSpec(code, year, month), ct) is not null) return Result<RunSummaryDto>.Conflict($"The group {code} already has a run for {year}-{month:00}.");
        var run = ConsolidationRun.Create(code, year, month, access.UserId ?? "unknown", clock.GetUtcNow());
        await runs.AddAsync(run, ct);
        return RunDtos.Summary(run);
    }
}

public sealed record FinalizeRunCommand(string Group, int Year, int Month, int Version) : ICommand<Result<RunSummaryDto>>;

/// <summary>
/// Makes a run final: freezes the translated balances, the eliminations, the rates, the mapping and the elimination rules as they are now. It needs a caller who may read every member company
/// (a final run is the whole group), all rates found and every account with postings mapped. Differences between the two sides of an elimination do not stop it; they are in the figures.
/// </summary>
public sealed class FinalizeRunHandler(IRepository<ConsolidationRun> runs, TranslationReader translation, EliminationReader eliminations, IReadRepository<AccountMapping> mappings,
    IReadRepository<EliminationRule> rules, IAccessScopes access, TimeProvider clock) : ICommandHandler<FinalizeRunCommand, Result<RunSummaryDto>>
{
    public async ValueTask<Result<RunSummaryDto>> Handle(FinalizeRunCommand command, CancellationToken ct)
    {
        var code = Rules.Code(command.Group);
        var run = await runs.FirstOrDefaultAsync(new RunByPeriodSpec(code, command.Year, command.Month), ct);
        if (run is null) return Result<RunSummaryDto>.NotFound($"There is no run for {command.Group} in {command.Year}-{command.Month:00}.");
        if (run.Version != command.Version) return Result<RunSummaryDto>.Conflict(Stale.Message("The run"));
        if (run.IsFinal) return Result<RunSummaryDto>.Conflict("The run is already final.");

        var translated = await translation.ReadAsync(new GetTranslationQuery(code, run.Year, run.Month), ct);
        if (!translated.IsSuccess) return translated.As<TranslationDto, RunSummaryDto>();
        var t = translated.Value;
        if (t.Restricted) return Result<RunSummaryDto>.Invalid(new ValidationError("A run can be made final only by a user who may read every member company."));
        if (t.Members.Count == 0) return Result<RunSummaryDto>.Invalid(new ValidationError("The group has no member company with a known currency yet."));
        if (!t.Complete)
        {
            var reasons = new List<string>();
            if (t.UnmappedCount > 0) reasons.Add($"{t.UnmappedCount} account(s) with postings are not mapped");
            reasons.AddRange(t.Missing.Select(m => m.Kind == "currency" ? $"the company {m.From} is not known yet" : $"the {m.Kind} rate {m.From}/{m.To} for {m.Period} is missing"));
            return Result<RunSummaryDto>.Invalid(new ValidationError("The run cannot be made final: " + string.Join("; ", reasons) + "."));
        }

        var figures = await new RunFiguresBuilder(eliminations, mappings, rules).BuildAsync(t, ct);
        run.Finalize(JsonSerializer.Serialize(figures, RunDtos.Json), access.UserId ?? "unknown", clock.GetUtcNow());
        await runs.UpdateAsync(run, ct);
        return RunDtos.Summary(run);
    }
}

public sealed record ReopenRunCommand(string Group, int Year, int Month, int Version, string? Reason) : ICommand<Result<RunSummaryDto>>;

public sealed class ReopenRunHandler(IRepository<ConsolidationRun> runs, IAccessScopes access, TimeProvider clock) : ICommandHandler<ReopenRunCommand, Result<RunSummaryDto>>
{
    public async ValueTask<Result<RunSummaryDto>> Handle(ReopenRunCommand command, CancellationToken ct)
    {
        var run = await runs.FirstOrDefaultAsync(new RunByPeriodSpec(Rules.Code(command.Group), command.Year, command.Month), ct);
        if (run is null) return Result<RunSummaryDto>.NotFound($"There is no run for {command.Group} in {command.Year}-{command.Month:00}.");
        if (run.Version != command.Version) return Result<RunSummaryDto>.Conflict(Stale.Message("The run"));
        if (!run.IsFinal) return Result<RunSummaryDto>.Conflict("Only a final run can be reopened.");
        run.Reopen(command.Reason, access.UserId ?? "unknown", clock.GetUtcNow());
        await runs.UpdateAsync(run, ct);
        return RunDtos.Summary(run);
    }
}

public sealed record DeleteRunCommand(string Group, int Year, int Month) : ICommand<Result>;

/// <summary>Deletes a run that was never made final. One that was final once stays, with its history.</summary>
public sealed class DeleteRunHandler(IRepository<ConsolidationRun> runs) : ICommandHandler<DeleteRunCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteRunCommand command, CancellationToken ct)
    {
        var run = await runs.FirstOrDefaultAsync(new RunByPeriodSpec(Rules.Code(command.Group), command.Year, command.Month), ct);
        if (run is null) return Result.NotFound($"There is no run for {command.Group} in {command.Year}-{command.Month:00}.");
        if (run.WasFinal) return Result.Conflict("A run that was final once is kept with its history; it cannot be deleted.");
        await runs.DeleteAsync(run, ct);
        return Result.Success();
    }
}
