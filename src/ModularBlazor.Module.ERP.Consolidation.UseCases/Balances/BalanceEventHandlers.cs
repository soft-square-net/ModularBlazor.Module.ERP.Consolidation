using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;

// This module's copies of what it reads from Finance, only the members it uses. The platform saves with the inbox row, so a handler changes tracked rows and never saves (a new row goes
// through the repository, inside the same transaction).

/// <summary>This module's copy of <c>erp-finance.account-changed.v1</c>.</summary>
public sealed record AccountChanged(string CompanyCode, string Code, string NameEn, string NameAr, string Type, bool IsGroup, bool IsActive, bool Removed, int Version);

public sealed class AccountChangedHandler(IRepository<MemberAccountCopy> copies) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<AccountChanged>();
        var company = Rules.PartyCode(e.CompanyCode);
        var code = Rules.PartyCode(e.Code);
        if (company.Length == 0 || code.Length == 0) return;
        if (await copies.FirstOrDefaultAsync(new MemberAccountByCodeSpec(company, code), ct) is { } copy) copy.Apply(e.NameEn, e.NameAr, e.Type, e.IsGroup, e.IsActive, e.Removed, e.Version);
        else await copies.AddAsync(MemberAccountCopy.Create(company, code, e.NameEn, e.NameAr, e.Type, e.IsGroup, e.IsActive, e.Removed, e.Version), ct);
    }
}

public sealed record JournalLine(string Account, decimal Debit, decimal Credit);

/// <summary>This module's copy of <c>erp-finance.journal-posted.v1</c> (a reversal is an entry of its own with its own number).</summary>
public sealed record JournalPosted(string CompanyCode, string Number, DateOnly Date, IReadOnlyList<JournalLine>? Lines = null);

/// <summary>Adds an entry's debit and credit to the totals of each account it touches in the month of its date, once per (company, entry number). The lines are not kept.</summary>
public sealed class JournalPostedHandler(IRepository<JournalMark> marks, IRepository<MemberBalance> balances) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<JournalPosted>();
        var company = Rules.PartyCode(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (company.Length == 0 || number.Length == 0 || e.Date.Year < 2000) return;
        if (await marks.AnyAsync(new JournalMarkSpec(company, number), ct)) return;

        // One total per account first: two lines of one account in one entry must not each look for a row that is not saved yet.
        var perAccount = (e.Lines ?? []).Where(l => !string.IsNullOrWhiteSpace(l.Account))
            .GroupBy(l => Rules.PartyCode(l.Account)).Select(g => (Account: g.Key, Debit: g.Sum(l => l.Debit), Credit: g.Sum(l => l.Credit))).ToList();
        foreach (var (account, debit, credit) in perAccount)
        {
            if (await balances.FirstOrDefaultAsync(new MemberBalanceByKeySpec(company, account, e.Date.Year, e.Date.Month), ct) is { } held) held.Add(debit, credit);
            else await balances.AddAsync(MemberBalance.Create(company, account, e.Date.Year, e.Date.Month, debit, credit), ct);
        }
        await marks.AddAsync(JournalMark.Create(company, number), ct);
    }
}
