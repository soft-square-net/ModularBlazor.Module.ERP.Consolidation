using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;

/// <param name="Debit">Everything posted to the account, all time, in the company's currency.</param>
/// <param name="GroupAccount">The group account it is mapped to, or null.</param>
public sealed record MemberAccountDto(
    string CompanyCode, string Code, string? NameEn, string? NameAr, string? Type, bool IsGroup, bool IsActive, decimal Debit, decimal Credit, string? GroupAccount)
{
    /// <summary>Money was posted to it.</summary>
    public bool HasActivity => Debit != 0m || Credit != 0m;
}

/// <summary>
/// The accounts of a group's member companies, from this module's copies, with what was posted to each and where it is mapped. An account Finance has not announced (no copy) but has postings
/// still appears, without a name. A removed account appears only while it has postings.
/// </summary>
internal sealed class MemberAccountReader(IReadRepository<MemberAccountCopy> accounts, IReadRepository<MemberBalance> balances, IReadRepository<AccountMapping> mappings)
{
    public async Task<IReadOnlyList<MemberAccountDto>> ListAsync(Group group, IReadOnlyList<string> companies, bool unmappedOnly, CancellationToken ct)
    {
        if (companies.Count == 0) return [];
        var copies = (await accounts.ListAsync(new MemberAccountsOfCompaniesSpec(companies), ct)).ToDictionary(a => (a.CompanyCode, a.Code));
        var totals = (await balances.ListAsync(new MemberBalancesOfCompaniesSpec(companies), ct)).GroupBy(b => (b.CompanyCode, b.Account))
            .ToDictionary(g => g.Key, g => (Debit: g.Sum(b => b.Debit), Credit: g.Sum(b => b.Credit)));
        var mapped = (await mappings.ListAsync(new MappingsSpec(group.Code, null), ct)).ToDictionary(m => (m.CompanyCode, m.MemberAccount), m => m.GroupAccountCode);

        var rows = copies.Keys.Concat(totals.Keys).Distinct().Select(key =>
        {
            copies.TryGetValue(key, out var copy);
            var (debit, credit) = totals.GetValueOrDefault(key);
            return new MemberAccountDto(key.CompanyCode, key.Item2, copy?.NameEn, copy?.NameAr, copy?.Type, copy?.IsGroup ?? false, copy?.IsActive ?? true, debit, credit, mapped.GetValueOrDefault(key));
        }).Where(r => copies.GetValueOrDefault((r.CompanyCode, r.Code)) is not { Removed: true } || r.HasActivity);
        if (unmappedOnly) rows = rows.Where(r => r.GroupAccount is null && r.HasActivity && !r.IsGroup);
        return [.. rows.OrderBy(r => r.CompanyCode).ThenBy(r => r.Code, StringComparer.Ordinal)];
    }
}

public sealed record ListMemberAccountsQuery(string Group, string? Company, bool UnmappedOnly) : IQuery<Result<IReadOnlyList<MemberAccountDto>>>;

/// <summary>A group's member accounts, only for the member companies the caller holds <c>groups.read</c> for (the others are left out, not refused).</summary>
public sealed class ListMemberAccountsHandler(
    IReadRepository<Group> groups, IReadRepository<MemberAccountCopy> accounts, IReadRepository<MemberBalance> balances, IReadRepository<AccountMapping> mappings, CompanyScopes scopes)
    : IQueryHandler<ListMemberAccountsQuery, Result<IReadOnlyList<MemberAccountDto>>>
{
    public async ValueTask<Result<IReadOnlyList<MemberAccountDto>>> Handle(ListMemberAccountsQuery query, CancellationToken ct)
    {
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(Rules.Code(query.Group), false), ct);
        if (group is null) return Result<IReadOnlyList<MemberAccountDto>>.NotFound($"There is no group {query.Group}.");
        var wanted = group.Members.Select(m => m.CompanyCode).Where(c => string.IsNullOrWhiteSpace(query.Company) || c == query.Company.Trim().ToUpperInvariant());
        var allowed = await scopes.AllowedAsync(ConsolidationPermissions.GroupsRead, wanted, ct);
        return Result<IReadOnlyList<MemberAccountDto>>.Success(await new MemberAccountReader(accounts, balances, mappings).ListAsync(group, allowed, query.UnmappedOnly, ct));
    }
}
