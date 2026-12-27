using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Groups;

public sealed record GroupMemberDto(string CompanyCode, string? NameEn, string? NameAr, string? BaseCurrency, decimal SharePercent, bool IsParent);

public sealed record GroupDto(
    int Id, string Code, string NameEn, string NameAr, string Currency, string ParentCompany, bool IsActive, IReadOnlyList<GroupMemberDto> Members, int Version);

public sealed record MemberInput(string? CompanyCode, decimal SharePercent);

/// <param name="Code">Only when making a group; it never changes.</param>
public sealed record GroupInput(string? Code, string? NameEn, string? NameAr, string? Currency, string? ParentCompany, IReadOnlyList<MemberInput> Members, bool IsActive);

internal static class GroupDtos
{
    public static async Task<IReadOnlyDictionary<string, CompanyCopy>> CompaniesAsync(IReadRepository<CompanyCopy> copies, IEnumerable<Group> groups, CancellationToken ct)
    {
        var codes = groups.SelectMany(g => g.Members.Select(m => m.CompanyCode)).Distinct().ToList();
        return codes.Count == 0 ? new Dictionary<string, CompanyCopy>() : (await copies.ListAsync(new CompaniesByCodesSpec(codes), ct)).ToDictionary(c => c.Code);
    }

    public static GroupDto Of(Group g, IReadOnlyDictionary<string, CompanyCopy> companies) =>
        new(g.Id, g.Code, g.NameEn, g.NameAr, g.Currency, g.ParentCompany, g.IsActive,
            [.. g.Members.OrderByDescending(m => m.CompanyCode == g.ParentCompany).ThenBy(m => m.CompanyCode).Select(m =>
            {
                companies.TryGetValue(m.CompanyCode, out var c);
                return new GroupMemberDto(m.CompanyCode, c?.NameEn, c?.NameAr, c?.BaseCurrency, m.SharePercent, m.CompanyCode == g.ParentCompany);
            })], g.Version);

    /// <summary>Every member must be a company MasterData knows and the caller may see (the same check every module's reads make).</summary>
    public static async Task<Result<CompanyCopy>?> CheckMembersAsync(CompanyDirectory companies, IEnumerable<MemberInput> members, CancellationToken ct)
    {
        foreach (var member in members.Select(m => Rules.Code(m.CompanyCode, Rules.CompanyCodeMaxLength)).Distinct())
        {
            var found = await companies.FindAsync(member, ct);
            if (!found.IsSuccess) return found.As<CompanyCopy, CompanyCopy>();
            if (!found.Value.IsActive) return Result<CompanyCopy>.Invalid(new ValidationError($"The company {member} is not active, so it cannot join a group."));
        }
        return null;
    }
}

public sealed record ListGroupsQuery(bool ActiveOnly) : IQuery<Result<IReadOnlyList<GroupDto>>>;

public sealed class ListGroupsHandler(IReadRepository<Group> groups, IReadRepository<CompanyCopy> companies) : IQueryHandler<ListGroupsQuery, Result<IReadOnlyList<GroupDto>>>
{
    public async ValueTask<Result<IReadOnlyList<GroupDto>>> Handle(ListGroupsQuery query, CancellationToken ct)
    {
        var found = await groups.ListAsync(new GroupsSpec(query.ActiveOnly), ct);
        var byCode = await GroupDtos.CompaniesAsync(companies, found, ct);
        return Result<IReadOnlyList<GroupDto>>.Success([.. found.Select(g => GroupDtos.Of(g, byCode))]);
    }
}

public sealed record GetGroupQuery(string Code) : IQuery<Result<GroupDto>>;

public sealed class GetGroupHandler(IReadRepository<Group> groups, IReadRepository<CompanyCopy> companies) : IQueryHandler<GetGroupQuery, Result<GroupDto>>
{
    public async ValueTask<Result<GroupDto>> Handle(GetGroupQuery query, CancellationToken ct)
    {
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(Rules.Code(query.Code), false), ct);
        return group is null ? Result<GroupDto>.NotFound($"There is no group {query.Code}.") : GroupDtos.Of(group, await GroupDtos.CompaniesAsync(companies, [group], ct));
    }
}

public sealed record CreateGroupCommand(GroupInput Input) : ICommand<Result<GroupDto>>;

/// <summary>Makes a group. Its member companies must exist and be ones the caller may see; the parent is one of them and is owned 100 percent.</summary>
public sealed class CreateGroupHandler(IRepository<Group> groups, IReadRepository<CompanyCopy> copies, CompanyDirectory companies) : ICommandHandler<CreateGroupCommand, Result<GroupDto>>
{
    public async ValueTask<Result<GroupDto>> Handle(CreateGroupCommand command, CancellationToken ct)
    {
        var input = command.Input;
        var code = Rules.Code(input.Code);
        if (await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct) is not null) return Result<GroupDto>.Conflict($"There is already a group {code}.");
        if (await GroupDtos.CheckMembersAsync(companies, input.Members, ct) is { } refused) return refused.As<CompanyCopy, GroupDto>();
        var group = Group.Create(code, input.NameEn, input.NameAr, input.Currency, input.ParentCompany, input.Members.Select(m => (m.CompanyCode ?? "", m.SharePercent)));
        await groups.AddAsync(group, ct);
        return GroupDtos.Of(group, await GroupDtos.CompaniesAsync(copies, [group], ct));
    }
}

public sealed record UpdateGroupCommand(string Code, int Version, GroupInput Input) : ICommand<Result<GroupDto>>;

/// <summary>Changes a group's names, currency, parent, members and shares, or switches it off. A member that already has mapped accounts cannot be taken out.</summary>
public sealed class UpdateGroupHandler(
    IRepository<Group> groups, IReadRepository<AccountMapping> mappings, IReadRepository<CompanyCopy> copies, CompanyDirectory companies) : ICommandHandler<UpdateGroupCommand, Result<GroupDto>>
{
    public async ValueTask<Result<GroupDto>> Handle(UpdateGroupCommand command, CancellationToken ct)
    {
        var code = Rules.Code(command.Code);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code), ct);
        if (group is null) return Result<GroupDto>.NotFound($"There is no group {command.Code}.");
        if (group.Version != command.Version) return Result<GroupDto>.Conflict(Stale.Message($"The group {code}"));
        var input = command.Input;
        var keep = input.Members.Select(m => Rules.Code(m.CompanyCode, Rules.CompanyCodeMaxLength)).ToHashSet();
        foreach (var member in group.Members.Where(m => !keep.Contains(m.CompanyCode)))
            if ((await mappings.ListAsync(new MappingsSpec(code, member.CompanyCode), ct)).Count > 0)
                return Result<GroupDto>.Conflict($"{member.CompanyCode} has accounts mapped in {code}; remove those mappings before taking the company out.");
        var added = input.Members.Where(m => !group.Has(Rules.Code(m.CompanyCode, Rules.CompanyCodeMaxLength)));
        if (await GroupDtos.CheckMembersAsync(companies, added, ct) is { } refused) return refused.As<CompanyCopy, GroupDto>();
        group.Edit(input.NameEn, input.NameAr, input.Currency, input.ParentCompany, input.Members.Select(m => (m.CompanyCode ?? "", m.SharePercent)), input.IsActive);
        await groups.UpdateAsync(group, ct);
        return GroupDtos.Of(group, await GroupDtos.CompaniesAsync(copies, [group], ct));
    }
}

public sealed record DeleteGroupCommand(string Code) : ICommand<Result>;

/// <summary>Deletes a group that has no chart and no mapping yet; later a group with runs is switched off, never deleted.</summary>
public sealed class DeleteGroupHandler(IRepository<Group> groups, IReadRepository<GroupAccount> accounts, IReadRepository<AccountMapping> mappings) : ICommandHandler<DeleteGroupCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteGroupCommand command, CancellationToken ct)
    {
        var code = Rules.Code(command.Code);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code), ct);
        if (group is null) return Result.NotFound($"There is no group {command.Code}.");
        if ((await accounts.ListAsync(new AnyGroupAccountSpec(code), ct)).Count > 0 || (await mappings.ListAsync(new AnyMappingSpec(code), ct)).Count > 0)
            return Result.Conflict($"The group {code} has a chart or mappings; switch the group off instead of deleting it.");
        await groups.DeleteAsync(group, ct);
        return Result.Success();
    }
}
