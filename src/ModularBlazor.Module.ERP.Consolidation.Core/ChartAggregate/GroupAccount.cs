namespace ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;

public static class GroupAccountTypes
{
    public const string Asset = "asset";
    public const string Liability = "liability";
    public const string Equity = "equity";
    public const string Revenue = "revenue";
    public const string Expense = "expense";

    public static IReadOnlyList<string> All { get; } = [Asset, Liability, Equity, Revenue, Expense];

    public static string Check(string? type)
    {
        var text = type?.Trim().ToLowerInvariant() ?? "";
        return All.Contains(text) ? text : throw new DomainException($"An account type is one of: {string.Join(", ", All)}.");
    }
}

/// <summary>An account of a group's own small chart. Member companies' accounts are mapped to these; the group reports are made in them.</summary>
public sealed class GroupAccount : AggregateRoot<int>, ITenantOwned
{
    private GroupAccount() { } // EF Core

    public string TenantId { get; set; } = "";
    public string GroupCode { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string Type { get; private set; } = "";
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; }

    public static GroupAccount Create(string groupCode, string code, string? nameEn, string? nameAr, string? type)
    {
        var account = new GroupAccount { GroupCode = groupCode, Code = Rules.Code(code, Rules.PartyCodeMaxLength) };
        account.Set(nameEn, nameAr, type);
        return account;
    }

    /// <summary>Changes the names, the type and whether the account may be mapped to. The code never changes.</summary>
    public void Edit(string? nameEn, string? nameAr, string? type, bool isActive)
    {
        Set(nameEn, nameAr, type);
        IsActive = isActive;
        Version++;
    }

    private void Set(string? nameEn, string? nameAr, string? type)
    {
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        Type = GroupAccountTypes.Check(type);
    }
}

public sealed class GroupAccountByCodeSpec : SingleResultSpecification<GroupAccount>
{
    public GroupAccountByCodeSpec(string group, string code) => Query.Where(a => a.GroupCode == group && a.Code == code);
}

public sealed class GroupAccountsSpec : Specification<GroupAccount>
{
    public GroupAccountsSpec(string group) => Query.Where(a => a.GroupCode == group).OrderBy(a => a.Code).AsNoTracking();
}

/// <summary>Any account of the group (to refuse deleting a group that has a chart).</summary>
public sealed class AnyGroupAccountSpec : Specification<GroupAccount>
{
    public AnyGroupAccountSpec(string group) => Query.Where(a => a.GroupCode == group).Take(1).AsNoTracking();
}
