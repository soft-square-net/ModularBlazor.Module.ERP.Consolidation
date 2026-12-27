using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Chart;

public sealed record GroupAccountDto(int Id, string GroupCode, string Code, string NameEn, string NameAr, string Type, bool IsActive, int MappedAccounts, int Version);

/// <param name="Code">Only when adding an account; it never changes.</param>
public sealed record AccountInput(string? Code, string? NameEn, string? NameAr, string? Type, bool IsActive);

internal static class ChartDtos
{
    public static GroupAccountDto Of(GroupAccount a, int mapped) => new(a.Id, a.GroupCode, a.Code, a.NameEn, a.NameAr, a.Type, a.IsActive, mapped, a.Version);

    public static async Task<bool> GroupExistsAsync(IReadRepository<Group> groups, string code, CancellationToken ct) =>
        await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct) is not null;
}

public sealed record ListChartQuery(string Group) : IQuery<Result<IReadOnlyList<GroupAccountDto>>>;

/// <summary>The group's accounts by code, each with how many member accounts are mapped to it.</summary>
public sealed class ListChartHandler(IReadRepository<Group> groups, IReadRepository<GroupAccount> accounts, IReadRepository<AccountMapping> mappings)
    : IQueryHandler<ListChartQuery, Result<IReadOnlyList<GroupAccountDto>>>
{
    public async ValueTask<Result<IReadOnlyList<GroupAccountDto>>> Handle(ListChartQuery query, CancellationToken ct)
    {
        var group = Rules.Code(query.Group);
        if (!await ChartDtos.GroupExistsAsync(groups, group, ct)) return Result<IReadOnlyList<GroupAccountDto>>.NotFound($"There is no group {query.Group}.");
        var counts = (await mappings.ListAsync(new MappingsSpec(group, null), ct)).GroupBy(m => m.GroupAccountCode).ToDictionary(g => g.Key, g => g.Count());
        var found = await accounts.ListAsync(new GroupAccountsSpec(group), ct);
        return Result<IReadOnlyList<GroupAccountDto>>.Success([.. found.Select(a => ChartDtos.Of(a, counts.GetValueOrDefault(a.Code)))]);
    }
}

public sealed record CreateAccountCommand(string Group, AccountInput Input) : ICommand<Result<GroupAccountDto>>;

public sealed class CreateAccountHandler(IReadRepository<Group> groups, IRepository<GroupAccount> accounts) : ICommandHandler<CreateAccountCommand, Result<GroupAccountDto>>
{
    public async ValueTask<Result<GroupAccountDto>> Handle(CreateAccountCommand command, CancellationToken ct)
    {
        var group = Rules.Code(command.Group);
        if (!await ChartDtos.GroupExistsAsync(groups, group, ct)) return Result<GroupAccountDto>.NotFound($"There is no group {command.Group}.");
        var input = command.Input;
        var account = GroupAccount.Create(group, input.Code ?? "", input.NameEn, input.NameAr, input.Type);
        if (await accounts.FirstOrDefaultAsync(new GroupAccountByCodeSpec(group, account.Code), ct) is not null)
            return Result<GroupAccountDto>.Conflict($"The group {group} already has an account {account.Code}.");
        await accounts.AddAsync(account, ct);
        return ChartDtos.Of(account, 0);
    }
}

public sealed record UpdateAccountCommand(string Group, string Code, int Version, AccountInput Input) : ICommand<Result<GroupAccountDto>>;

/// <summary>Changes an account's names and type or switches it off. An account that member accounts are mapped to, or an elimination uses, cannot be switched off.</summary>
public sealed class UpdateAccountHandler(IRepository<GroupAccount> accounts, IReadRepository<AccountMapping> mappings, IReadRepository<EliminationRule> eliminations) : ICommandHandler<UpdateAccountCommand, Result<GroupAccountDto>>
{
    public async ValueTask<Result<GroupAccountDto>> Handle(UpdateAccountCommand command, CancellationToken ct)
    {
        var group = Rules.Code(command.Group);
        var code = Rules.Code(command.Code, Rules.PartyCodeMaxLength);
        var account = await accounts.FirstOrDefaultAsync(new GroupAccountByCodeSpec(group, code), ct);
        if (account is null) return Result<GroupAccountDto>.NotFound($"There is no account {command.Code} in the group {command.Group}.");
        if (account.Version != command.Version) return Result<GroupAccountDto>.Conflict(Stale.Message($"The account {code}"));
        var mapped = (await mappings.ListAsync(new MappingsToAccountSpec(group, code), ct)).Count;
        if (!command.Input.IsActive && mapped > 0)
            return Result<GroupAccountDto>.Conflict($"{mapped} member account(s) are mapped to {code}; map them elsewhere before switching it off.");
        if (!command.Input.IsActive && (await eliminations.ListAsync(new EliminationRulesUsingSpec(group, code), ct)).Count > 0)
            return Result<GroupAccountDto>.Conflict($"An elimination uses {code}; change or delete it before switching the account off.");
        account.Edit(command.Input.NameEn, command.Input.NameAr, command.Input.Type, command.Input.IsActive);
        await accounts.UpdateAsync(account, ct);
        return ChartDtos.Of(account, mapped);
    }
}

public sealed record DeleteAccountCommand(string Group, string Code) : ICommand<Result>;

public sealed class DeleteAccountHandler(IRepository<GroupAccount> accounts, IReadRepository<AccountMapping> mappings, IReadRepository<EliminationRule> eliminations) : ICommandHandler<DeleteAccountCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteAccountCommand command, CancellationToken ct)
    {
        var group = Rules.Code(command.Group);
        var code = Rules.Code(command.Code, Rules.PartyCodeMaxLength);
        var account = await accounts.FirstOrDefaultAsync(new GroupAccountByCodeSpec(group, code), ct);
        if (account is null) return Result.NotFound($"There is no account {command.Code} in the group {command.Group}.");
        if ((await mappings.ListAsync(new MappingsToAccountSpec(group, code), ct)).Count > 0) return Result.Conflict($"Member accounts are mapped to {code}; remove or change those mappings first.");
        if ((await eliminations.ListAsync(new EliminationRulesUsingSpec(group, code), ct)).Count > 0) return Result.Conflict($"An elimination uses {code}; change or delete it first.");
        await accounts.DeleteAsync(account, ct);
        return Result.Success();
    }
}
