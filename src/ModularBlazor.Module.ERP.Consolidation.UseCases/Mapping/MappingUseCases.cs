using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Mapping;

public sealed record MappingDto(int Id, string GroupCode, string CompanyCode, string MemberAccount, string GroupAccountCode, string? GroupAccountNameEn, string? GroupAccountNameAr);

public sealed record MappingInput(string? CompanyCode, string? MemberAccount, string? GroupAccount);

internal static class MappingDtos
{
    public static MappingDto Of(AccountMapping m, GroupAccount? target) =>
        new(m.Id, m.GroupCode, m.CompanyCode, m.MemberAccount, m.GroupAccountCode, target?.NameEn, target?.NameAr);
}

public sealed record ListMappingsQuery(string Group, string? Company) : IQuery<Result<IReadOnlyList<MappingDto>>>;

public sealed class ListMappingsHandler(IReadRepository<Group> groups, IReadRepository<AccountMapping> mappings, IReadRepository<GroupAccount> accounts)
    : IQueryHandler<ListMappingsQuery, Result<IReadOnlyList<MappingDto>>>
{
    public async ValueTask<Result<IReadOnlyList<MappingDto>>> Handle(ListMappingsQuery query, CancellationToken ct)
    {
        var group = Rules.Code(query.Group);
        if (await groups.FirstOrDefaultAsync(new GroupByCodeSpec(group, false), ct) is null) return Result<IReadOnlyList<MappingDto>>.NotFound($"There is no group {query.Group}.");
        var chart = (await accounts.ListAsync(new GroupAccountsSpec(group), ct)).ToDictionary(a => a.Code);
        var found = await mappings.ListAsync(new MappingsSpec(group, query.Company), ct);
        return Result<IReadOnlyList<MappingDto>>.Success([.. found.Select(m => MappingDtos.Of(m, chart.GetValueOrDefault(m.GroupAccountCode)))]);
    }
}

public sealed record SetMappingCommand(string Group, MappingInput Input) : ICommand<Result<MappingDto>>;

/// <summary>
/// Maps one account of a member company to an active account of the group's chart; mapping an account again changes where it reports. A header account of the company's chart (one that
/// takes no postings) cannot be mapped. An account this module has not heard of yet is accepted.
/// </summary>
public sealed class SetMappingHandler(
    IReadRepository<Group> groups, IReadRepository<GroupAccount> accounts, IRepository<AccountMapping> mappings, IReadRepository<MemberAccountCopy> memberAccounts) : ICommandHandler<SetMappingCommand, Result<MappingDto>>
{
    public async ValueTask<Result<MappingDto>> Handle(SetMappingCommand command, CancellationToken ct)
    {
        var groupCode = Rules.Code(command.Group);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(groupCode, false), ct);
        if (group is null) return Result<MappingDto>.NotFound($"There is no group {command.Group}.");
        var input = command.Input;
        var company = Rules.Code(input.CompanyCode, Rules.CompanyCodeMaxLength);
        if (!group.Has(company)) return Result<MappingDto>.Invalid(new ValidationError($"{company} is not a member of the group {groupCode}."));
        var target = await accounts.FirstOrDefaultAsync(new GroupAccountByCodeSpec(groupCode, Rules.Code(input.GroupAccount, Rules.PartyCodeMaxLength)), ct);
        if (target is null) return Result<MappingDto>.NotFound($"There is no account {input.GroupAccount} in the group {groupCode}.");
        if (!target.IsActive) return Result<MappingDto>.Conflict($"The account {target.Code} is switched off, so nothing can be mapped to it.");
        var fresh = AccountMapping.Create(groupCode, company, input.MemberAccount, target.Code);
        if (await memberAccounts.FirstOrDefaultAsync(new MemberAccountByCodeSpec(company, fresh.MemberAccount), ct) is { IsGroup: true })
            return Result<MappingDto>.Invalid(new ValidationError($"{fresh.MemberAccount} is a header account of {company}; map the accounts under it."));
        if (await mappings.FirstOrDefaultAsync(new MappingOfAccountSpec(groupCode, company, fresh.MemberAccount), ct) is { } existing)
        {
            existing.MapTo(target.Code);
            await mappings.UpdateAsync(existing, ct);
            return MappingDtos.Of(existing, target);
        }
        await mappings.AddAsync(fresh, ct);
        return MappingDtos.Of(fresh, target);
    }
}

public sealed record DeleteMappingCommand(string Group, int Id) : ICommand<Result>;

public sealed class DeleteMappingHandler(IRepository<AccountMapping> mappings) : ICommandHandler<DeleteMappingCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteMappingCommand command, CancellationToken ct)
    {
        var mapping = await mappings.FirstOrDefaultAsync(new MappingByIdSpec(Rules.Code(command.Group), command.Id), ct);
        if (mapping is null) return Result.NotFound($"There is no mapping {command.Id} in the group {command.Group}.");
        await mappings.DeleteAsync(mapping, ct);
        return Result.Success();
    }
}
