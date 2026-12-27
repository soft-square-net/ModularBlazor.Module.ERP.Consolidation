namespace ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

/// <summary>
/// Which account of the group's chart a member company's account reports into. One row per group, company and member account; mapping the same account again changes its target. The
/// member account's code is kept as Finance sends it (trimmed, upper case).
/// </summary>
public sealed class AccountMapping : AggregateRoot<int>, ITenantOwned
{
    private AccountMapping() { } // EF Core

    public string TenantId { get; set; } = "";
    public string GroupCode { get; private set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string MemberAccount { get; private set; } = "";
    public string GroupAccountCode { get; private set; } = "";

    public static AccountMapping Create(string groupCode, string companyCode, string? memberAccount, string groupAccountCode)
    {
        var account = Rules.PartyCode(memberAccount);
        if (account.Length == 0 || account.Length > Rules.PartyCodeMaxLength) throw new DomainException($"A company's account code is 1 to {Rules.PartyCodeMaxLength} characters.");
        return new() { GroupCode = groupCode, CompanyCode = companyCode, MemberAccount = account, GroupAccountCode = groupAccountCode };
    }

    public void MapTo(string groupAccountCode) => GroupAccountCode = groupAccountCode;
}

public sealed class MappingOfAccountSpec : SingleResultSpecification<AccountMapping>
{
    public MappingOfAccountSpec(string group, string company, string memberAccount) =>
        Query.Where(m => m.GroupCode == group && m.CompanyCode == company && m.MemberAccount == memberAccount);
}

public sealed class MappingByIdSpec : SingleResultSpecification<AccountMapping>
{
    public MappingByIdSpec(string group, int id) => Query.Where(m => m.GroupCode == group && m.Id == id);
}

public sealed class MappingsSpec : Specification<AccountMapping>
{
    public MappingsSpec(string group, string? company)
    {
        Query.Where(m => m.GroupCode == group);
        if (!string.IsNullOrWhiteSpace(company)) { var c = company.Trim().ToUpperInvariant(); Query.Where(m => m.CompanyCode == c); }
        Query.OrderBy(m => m.CompanyCode).ThenBy(m => m.MemberAccount).AsNoTracking();
    }
}

/// <summary>The rows that point at one group account (to refuse deleting or switching off an account in use).</summary>
public sealed class MappingsToAccountSpec : Specification<AccountMapping>
{
    public MappingsToAccountSpec(string group, string groupAccount) =>
        Query.Where(m => m.GroupCode == group && m.GroupAccountCode == groupAccount).AsNoTracking();
}

public sealed class AnyMappingSpec : Specification<AccountMapping>
{
    public AnyMappingSpec(string group) => Query.Where(m => m.GroupCode == group).Take(1).AsNoTracking();
}
