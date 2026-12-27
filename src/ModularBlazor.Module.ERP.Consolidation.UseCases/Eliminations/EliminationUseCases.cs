using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.Translation;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Chart;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;

public sealed record EliminationRuleDto(int Id, string GroupCode, string Code, string NameEn, string NameAr, string DebitAccount, string CreditAccount, bool IsActive, int Version);

/// <param name="Code">Only when adding a rule; it never changes.</param>
public sealed record RuleInput(string? Code, string? NameEn, string? NameAr, string? DebitAccount, string? CreditAccount, bool IsActive);

internal static class RuleDtos
{
    public static EliminationRuleDto Of(EliminationRule r) => new(r.Id, r.GroupCode, r.Code, r.NameEn, r.NameAr, r.DebitAccount, r.CreditAccount, r.IsActive, r.Version);

    /// <summary>Both accounts must be accounts of the group's chart that are switched on.</summary>
    public static async Task<Result?> CheckAccountsAsync(IReadRepository<GroupAccount> chart, string group, string? debit, string? credit, CancellationToken ct)
    {
        foreach (var code in new[] { debit, credit })
        {
            var account = await chart.FirstOrDefaultAsync(new GroupAccountByCodeSpec(group, Rules.Code(code ?? "", Rules.PartyCodeMaxLength)), ct);
            if (account is null) return Result.Invalid(new ValidationError($"The group {group} has no account {code}."));
            if (!account.IsActive) return Result.Invalid(new ValidationError($"The account {account.Code} is switched off."));
        }
        return null;
    }
}

public sealed record ListEliminationRulesQuery(string Group) : IQuery<Result<IReadOnlyList<EliminationRuleDto>>>;

public sealed class ListEliminationRulesHandler(IReadRepository<Group> groups, IReadRepository<EliminationRule> rules) : IQueryHandler<ListEliminationRulesQuery, Result<IReadOnlyList<EliminationRuleDto>>>
{
    public async ValueTask<Result<IReadOnlyList<EliminationRuleDto>>> Handle(ListEliminationRulesQuery query, CancellationToken ct)
    {
        var group = Rules.Code(query.Group);
        if (!await ChartDtos.GroupExistsAsync(groups, group, ct)) return Result<IReadOnlyList<EliminationRuleDto>>.NotFound($"There is no group {query.Group}.");
        return Result<IReadOnlyList<EliminationRuleDto>>.Success([.. (await rules.ListAsync(new EliminationRulesSpec(group), ct)).Select(RuleDtos.Of)]);
    }
}

public sealed record CreateEliminationRuleCommand(string Group, RuleInput Input) : ICommand<Result<EliminationRuleDto>>;

public sealed class CreateEliminationRuleHandler(IReadRepository<Group> groups, IReadRepository<GroupAccount> chart, IRepository<EliminationRule> rules)
    : ICommandHandler<CreateEliminationRuleCommand, Result<EliminationRuleDto>>
{
    public async ValueTask<Result<EliminationRuleDto>> Handle(CreateEliminationRuleCommand command, CancellationToken ct)
    {
        var group = Rules.Code(command.Group);
        if (!await ChartDtos.GroupExistsAsync(groups, group, ct)) return Result<EliminationRuleDto>.NotFound($"There is no group {command.Group}.");
        var input = command.Input;
        var rule = EliminationRule.Create(group, input.Code ?? "", input.NameEn, input.NameAr, input.DebitAccount, input.CreditAccount);
        if (await RuleDtos.CheckAccountsAsync(chart, group, rule.DebitAccount, rule.CreditAccount, ct) is { } refused) return refused.As<EliminationRuleDto>();
        if (await rules.FirstOrDefaultAsync(new EliminationRuleByCodeSpec(group, rule.Code), ct) is not null) return Result<EliminationRuleDto>.Conflict($"The group {group} already has an elimination {rule.Code}.");
        await rules.AddAsync(rule, ct);
        return RuleDtos.Of(rule);
    }
}

public sealed record UpdateEliminationRuleCommand(string Group, string Code, int Version, RuleInput Input) : ICommand<Result<EliminationRuleDto>>;

public sealed class UpdateEliminationRuleHandler(IReadRepository<GroupAccount> chart, IRepository<EliminationRule> rules) : ICommandHandler<UpdateEliminationRuleCommand, Result<EliminationRuleDto>>
{
    public async ValueTask<Result<EliminationRuleDto>> Handle(UpdateEliminationRuleCommand command, CancellationToken ct)
    {
        var group = Rules.Code(command.Group);
        var rule = await rules.FirstOrDefaultAsync(new EliminationRuleByCodeSpec(group, Rules.Code(command.Code, Rules.PartyCodeMaxLength)), ct);
        if (rule is null) return Result<EliminationRuleDto>.NotFound($"There is no elimination {command.Code} in the group {command.Group}.");
        if (rule.Version != command.Version) return Result<EliminationRuleDto>.Conflict(Stale.Message($"The elimination {rule.Code}"));
        var input = command.Input;
        rule.Edit(input.NameEn, input.NameAr, input.DebitAccount, input.CreditAccount, input.IsActive);
        if (input.IsActive && await RuleDtos.CheckAccountsAsync(chart, group, rule.DebitAccount, rule.CreditAccount, ct) is { } refused) return refused.As<EliminationRuleDto>();
        await rules.UpdateAsync(rule, ct);
        return RuleDtos.Of(rule);
    }
}

public sealed record DeleteEliminationRuleCommand(string Group, string Code) : ICommand<Result>;

public sealed class DeleteEliminationRuleHandler(IRepository<EliminationRule> rules) : ICommandHandler<DeleteEliminationRuleCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteEliminationRuleCommand command, CancellationToken ct)
    {
        var rule = await rules.FirstOrDefaultAsync(new EliminationRuleByCodeSpec(Rules.Code(command.Group), Rules.Code(command.Code, Rules.PartyCodeMaxLength)), ct);
        if (rule is null) return Result.NotFound($"There is no elimination {command.Code} in the group {command.Group}.");
        await rules.DeleteAsync(rule, ct);
        return Result.Success();
    }
}

/// <param name="DebitSide">The credit balance of the account the entry debits, in the group currency, after earlier rules.</param>
/// <param name="CreditSide">The debit balance of the account the entry credits.</param>
/// <param name="Difference">Credit side minus debit side: what the two sides do not agree on.</param>
public sealed record EliminationOutcomeDto(string Code, string NameEn, string NameAr, string DebitAccount, string CreditAccount, decimal DebitSide, decimal CreditSide, decimal Eliminated, decimal Difference);

/// <param name="Amount">Net, debit positive; the entries add up to nothing.</param>
public sealed record EliminationEntryDto(string Account, string NameEn, string NameAr, decimal Amount, string Type);

/// <param name="Complete">The translation under it is complete (all rates found, all accounts mapped).</param>
/// <param name="Restricted">Some members are left out because the caller may not read them.</param>
public sealed record EliminationsDto(
    string Group, string Currency, int Year, int Month, bool Complete, bool Restricted, IReadOnlyList<EliminationOutcomeDto> Rules, IReadOnlyList<EliminationEntryDto> Entries);

/// <summary>Runs a group's active elimination rules, in code order, on already translated balances. Nothing is stored.</summary>
public sealed class EliminationReader(IReadRepository<EliminationRule> rules, IReadRepository<GroupAccount> chart)
{
    public async Task<EliminationsDto> ComputeAsync(TranslationDto t, CancellationToken ct)
    {
        var active = await rules.ListAsync(new EliminationRulesSpec(t.Group, activeOnly: true), ct);
        var names = (await chart.ListAsync(new GroupAccountsSpec(t.Group), ct)).ToDictionary(a => a.Code);
        var balances = t.Lines.ToDictionary(l => l.Code, l => l.Total, StringComparer.Ordinal);
        var (outcomes, entries) = Eliminator.Run(active.Select(r => new EliminationInput(r.Code, r.DebitAccount, r.CreditAccount)), balances);

        var byCode = active.ToDictionary(r => r.Code);
        return new EliminationsDto(t.Group, t.Currency, t.Year, t.Month, t.Complete, t.Restricted,
            [.. outcomes.Select(o => new EliminationOutcomeDto(o.Code, byCode[o.Code].NameEn, byCode[o.Code].NameAr, byCode[o.Code].DebitAccount, byCode[o.Code].CreditAccount, o.DebitSide, o.CreditSide, o.Eliminated, o.Difference))],
            [.. entries.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => new EliminationEntryDto(e.Key, names.GetValueOrDefault(e.Key)?.NameEn ?? e.Key, names.GetValueOrDefault(e.Key)?.NameAr ?? e.Key, e.Value, names.GetValueOrDefault(e.Key)?.Type ?? ""))]);
    }
}

public sealed record GetEliminationsQuery(string Group, int Year, int Month) : IQuery<Result<EliminationsDto>>;

/// <summary>The intercompany eliminations of a group for a month, worked out live from the translation (nothing is stored). The difference of a rule is the part of one side no other side matches.</summary>
public sealed class GetEliminationsHandler(TranslationReader translation, EliminationReader eliminations) : IQueryHandler<GetEliminationsQuery, Result<EliminationsDto>>
{
    public async ValueTask<Result<EliminationsDto>> Handle(GetEliminationsQuery query, CancellationToken ct)
    {
        var translated = await translation.ReadAsync(new GetTranslationQuery(query.Group, query.Year, query.Month), ct);
        if (!translated.IsSuccess) return translated.As<TranslationDto, EliminationsDto>();
        return await eliminations.ComputeAsync(translated.Value, ct);
    }
}
