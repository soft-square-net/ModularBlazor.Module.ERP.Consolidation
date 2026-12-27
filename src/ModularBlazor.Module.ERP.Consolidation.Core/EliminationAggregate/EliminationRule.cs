namespace ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;

/// <summary>
/// An intercompany elimination the owner defines on two accounts of the group chart. <see cref="DebitAccount"/> is the one the entry debits, the side that normally holds a credit balance
/// (intercompany payable, sales, dividend income); <see cref="CreditAccount"/> is the one it credits, normally a debit balance (intercompany receivable, purchases, dividends paid). The
/// amount eliminated is the smaller of the two balances; what is left over is the difference between the two sides, which is shown and never forced.
/// </summary>
public sealed class EliminationRule : AggregateRoot<int>, ITenantOwned
{
    private EliminationRule() { } // EF Core

    public string TenantId { get; set; } = "";
    public string GroupCode { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string DebitAccount { get; private set; } = "";
    public string CreditAccount { get; private set; } = "";
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; }

    public static EliminationRule Create(string groupCode, string code, string? nameEn, string? nameAr, string? debitAccount, string? creditAccount)
    {
        var rule = new EliminationRule { GroupCode = groupCode, Code = Rules.Code(code, Rules.PartyCodeMaxLength) };
        rule.Set(nameEn, nameAr, debitAccount, creditAccount);
        return rule;
    }

    /// <summary>Changes the names and the two accounts, or switches the rule off. The code never changes.</summary>
    public void Edit(string? nameEn, string? nameAr, string? debitAccount, string? creditAccount, bool isActive)
    {
        Set(nameEn, nameAr, debitAccount, creditAccount);
        IsActive = isActive;
        Version++;
    }

    private void Set(string? nameEn, string? nameAr, string? debitAccount, string? creditAccount)
    {
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        DebitAccount = Rules.Code(debitAccount ?? "", Rules.PartyCodeMaxLength);
        CreditAccount = Rules.Code(creditAccount ?? "", Rules.PartyCodeMaxLength);
        if (DebitAccount == CreditAccount) throw new DomainException("An elimination needs two different accounts.");
    }
}

public sealed class EliminationRuleByCodeSpec : SingleResultSpecification<EliminationRule>
{
    public EliminationRuleByCodeSpec(string group, string code) => Query.Where(r => r.GroupCode == group && r.Code == code);
}

public sealed class EliminationRulesSpec : Specification<EliminationRule>
{
    public EliminationRulesSpec(string group, bool activeOnly = false) =>
        Query.Where(r => r.GroupCode == group && (!activeOnly || r.IsActive)).OrderBy(r => r.Code).AsNoTracking();
}

public sealed class EliminationRulesUsingSpec : Specification<EliminationRule>
{
    public EliminationRulesUsingSpec(string group, string account) =>
        Query.Where(r => r.GroupCode == group && (r.DebitAccount == account || r.CreditAccount == account)).AsNoTracking();
}
