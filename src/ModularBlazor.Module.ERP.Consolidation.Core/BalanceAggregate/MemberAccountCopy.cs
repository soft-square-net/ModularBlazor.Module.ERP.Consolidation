namespace ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;

/// <summary>
/// A member company's ledger account, from <c>erp-finance.account-changed.v1</c>: code, names, type (Finance's words: Asset, Liability, Equity, Revenue, Expense), whether it is a header
/// that takes no postings, and whether it is still in the chart. A newer version replaces it; an older or repeated one changes nothing. Finance owns the account; this is a copy.
/// </summary>
public sealed class MemberAccountCopy : AggregateRoot<int>, ITenantOwned
{
    private MemberAccountCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string Type { get; private set; } = "";
    public bool IsGroup { get; private set; }
    public bool IsActive { get; private set; }
    public bool Removed { get; private set; }
    public int SourceVersion { get; private set; }

    public static MemberAccountCopy Create(string companyCode, string code, string nameEn, string nameAr, string type, bool isGroup, bool isActive, bool removed, int version)
    {
        var copy = new MemberAccountCopy { CompanyCode = Rules.PartyCode(companyCode), Code = Rules.PartyCode(code), SourceVersion = int.MinValue };
        copy.Apply(nameEn, nameAr, type, isGroup, isActive, removed, version);
        return copy;
    }

    /// <returns>False when the version is not newer than the copy's.</returns>
    public bool Apply(string nameEn, string nameAr, string type, bool isGroup, bool isActive, bool removed, int version)
    {
        if (version <= SourceVersion) return false;
        (NameEn, NameAr) = (Rules.Text(nameEn, Rules.NameMaxLength, "name") ?? "", Rules.Text(nameAr, Rules.NameMaxLength, "name") ?? "");
        (Type, IsGroup, IsActive, Removed, SourceVersion) = ((type ?? "").Trim(), isGroup, isActive, removed, version);
        return true;
    }
}

/// <summary>
/// What Finance posted to one account of a member company in one month: the running debit and credit totals from <c>erp-finance.journal-posted.v1</c> in the company's own currency (the
/// lines are not kept). The month is that of the entry's date, so translation at a period's average rate (G2) can use it.
/// </summary>
public sealed class MemberBalance : AggregateRoot<int>, ITenantOwned
{
    private MemberBalance() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Account { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    public static MemberBalance Create(string companyCode, string account, int year, int month, decimal debit, decimal credit) =>
        new() { CompanyCode = Rules.PartyCode(companyCode), Account = Rules.PartyCode(account), Year = year, Month = month, Debit = debit, Credit = credit };

    public void Add(decimal debit, decimal credit) => (Debit, Credit) = (Debit + debit, Credit + credit);
}

/// <summary>A journal entry already added to <see cref="MemberBalance"/>, so the same entry arriving twice (Finance's replay) counts once.</summary>
public sealed class JournalMark : AggregateRoot<int>, ITenantOwned
{
    private JournalMark() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Number { get; private set; } = "";

    public static JournalMark Create(string companyCode, string number) => new() { CompanyCode = Rules.PartyCode(companyCode), Number = (number ?? "").Trim() };
}

public sealed class MemberAccountByCodeSpec : SingleResultSpecification<MemberAccountCopy>
{
    public MemberAccountByCodeSpec(string company, string code) => Query.Where(a => a.CompanyCode == company && a.Code == code);
}

public sealed class MemberAccountsOfCompaniesSpec : Specification<MemberAccountCopy>
{
    public MemberAccountsOfCompaniesSpec(IEnumerable<string> companies)
    {
        var list = companies.ToList();
        Query.Where(a => list.Contains(a.CompanyCode)).AsNoTracking();
    }
}

public sealed class MemberBalanceByKeySpec : SingleResultSpecification<MemberBalance>
{
    public MemberBalanceByKeySpec(string company, string account, int year, int month) =>
        Query.Where(b => b.CompanyCode == company && b.Account == account && b.Year == year && b.Month == month);
}

public sealed class MemberBalancesOfCompaniesSpec : Specification<MemberBalance>
{
    public MemberBalancesOfCompaniesSpec(IEnumerable<string> companies)
    {
        var list = companies.ToList();
        Query.Where(b => list.Contains(b.CompanyCode)).AsNoTracking();
    }
}

public sealed class JournalMarkSpec : SingleResultSpecification<JournalMark>
{
    public JournalMarkSpec(string company, string number) => Query.Where(m => m.CompanyCode == company && m.Number == number);
}
