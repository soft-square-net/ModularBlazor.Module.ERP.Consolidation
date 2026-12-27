namespace ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;

/// <summary>One company in a group and the share of it the group owns. Owned by the <see cref="Group"/>.</summary>
public sealed class GroupMember
{
    private GroupMember() { } // EF Core

    public GroupMember(string companyCode, decimal sharePercent) => (CompanyCode, SharePercent) = (companyCode, sharePercent);

    public int Id { get; private set; }
    public string CompanyCode { get; private set; } = "";

    /// <summary>The part of the company the group owns, in percent. The parent is always 100; below 100 the rest is the minority's.</summary>
    public decimal SharePercent { get; private set; }
}

/// <summary>
/// A group of companies that are reported as one: a code and names, the group's currency, the parent company and the member companies (the parent among them) with their ownership
/// share. Members come from MasterData's companies. A group's chart and account mapping hang on its code.
/// </summary>
public sealed class Group : AggregateRoot<int>, ITenantOwned
{
    public const int MaxMembers = 50;

    private readonly List<GroupMember> _members = [];

    private Group() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";

    /// <summary>The currency the group reports in.</summary>
    public string Currency { get; private set; } = "";

    public string ParentCompany { get; private set; } = "";
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; }
    public IReadOnlyList<GroupMember> Members => _members;

    public static Group Create(string code, string? nameEn, string? nameAr, string? currency, string? parentCompany, IEnumerable<(string Company, decimal Share)> members)
    {
        var group = new Group { Code = Rules.Code(code) };
        group.Set(nameEn, nameAr, currency, parentCompany, members);
        return group;
    }

    /// <summary>Changes the names, currency, parent and members. The code never changes.</summary>
    public void Edit(string? nameEn, string? nameAr, string? currency, string? parentCompany, IEnumerable<(string Company, decimal Share)> members, bool isActive)
    {
        Set(nameEn, nameAr, currency, parentCompany, members);
        IsActive = isActive;
        Version++;
    }

    private void Set(string? nameEn, string? nameAr, string? currency, string? parentCompany, IEnumerable<(string Company, decimal Share)> members)
    {
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        Currency = Rules.Currency(currency);
        var parent = Rules.Code(parentCompany, Rules.CompanyCodeMaxLength);
        var list = members.Select(m => (Company: Rules.Code(m.Company, Rules.CompanyCodeMaxLength), Share: Rules.Share(m.Share))).ToList();
        if (list.Count > MaxMembers) throw new DomainException($"A group has at most {MaxMembers} companies.");
        if (list.GroupBy(m => m.Company).Any(g => g.Count() > 1)) throw new DomainException("A company can be a member of a group only once.");
        var parentRow = list.FirstOrDefault(m => m.Company == parent);
        if (parentRow == default) throw new DomainException("The parent company must be one of the group's members.");
        if (parentRow.Share != 100m) throw new DomainException("The parent company is owned 100 percent by the group.");
        ParentCompany = parent;
        _members.Clear();
        _members.AddRange(list.Select(m => new GroupMember(m.Company, m.Share)));
    }

    /// <summary>The group's companies other than the parent that it owns in part.</summary>
    public bool HasMinorities => _members.Any(m => m.SharePercent < 100m);

    public bool Has(string company) => _members.Any(m => m.CompanyCode == company);
}

public sealed class GroupByCodeSpec : SingleResultSpecification<Group>
{
    public GroupByCodeSpec(string code, bool track = true)
    {
        Query.Where(g => g.Code == code).Include(g => g.Members);
        if (!track) Query.AsNoTracking();
    }
}

public sealed class GroupsSpec : Specification<Group>
{
    public GroupsSpec(bool activeOnly) 
    {
        if (activeOnly) Query.Where(g => g.IsActive);
        Query.Include(g => g.Members).OrderBy(g => g.Code).AsNoTracking();
    }
}
