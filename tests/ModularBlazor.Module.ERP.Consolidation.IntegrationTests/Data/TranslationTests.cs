using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;
using ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;
using ModularBlazor.Module.ERP.Consolidation.UseCases;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>The copies of MasterData's rates and a group's translation into its currency, on a real PostgreSQL.</summary>
public sealed class TranslationTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static IntegrationEnvelope Envelope(string type, string subject, object data) =>
        new(Guid.NewGuid(), type, "tr", subject, DateTimeOffset.UnixEpoch, "test", "erp-x", System.Text.Json.JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));

    private static async Task HearRateAsync(ConsolidationDbContext c, string from, string to, string date, decimal rate, int version = 1, bool removed = false)
    {
        var data = new { from, to, date, rate, removed, version };
        await new ExchangeRateChangedHandler(new EfRepository<RateCopy>(c)).HandleAsync(Envelope(ConsolidationEvents.ExchangeRateChanged, from + to + date, data), Ct);
        await c.SaveChangesAsync(Ct);
    }

    private static async Task HearJournalAsync(ConsolidationDbContext c, string company, string number, string date, params (string Account, decimal Debit, decimal Credit)[] lines)
    {
        var data = new { companyCode = company, number, date, lines = lines.Select(l => new { account = l.Account, debit = l.Debit, credit = l.Credit }) };
        await new JournalPostedHandler(new EfRepository<JournalMark>(c), new EfRepository<MemberBalance>(c)).HandleAsync(Envelope(ConsolidationEvents.JournalPosted, company + number, data), Ct);
        await c.SaveChangesAsync(Ct);
    }

    /// <summary>Group NILE in USD: HQ keeps its books in EGP, BR in USD. Cash 1000, capital 3000, revenue 4000; HQ's 1010, 3010 and BR's 1010, 4010 are mapped to them.</summary>
    private async Task<ConsolidationDbContext> WorldAsync(string tenant)
    {
        var c = database.For(tenant);
        c.Add(CompanyCopy.Create("HQ", "HQ Ltd", "HQ", "EGP", true, 1));
        c.Add(CompanyCopy.Create("BR", "BR Ltd", "BR", "USD", true, 1));
        c.Add(Group.Create("NILE", "Nile", null, "USD", "HQ", [("HQ", 100m), ("BR", 70m)]));
        c.Add(GroupAccount.Create("NILE", "1000", "Cash", "نقد", "asset"));
        c.Add(GroupAccount.Create("NILE", "3000", "Capital", "رأس المال", "equity"));
        c.Add(GroupAccount.Create("NILE", "4000", "Revenue", "إيراد", "revenue"));
        c.Add(AccountMapping.Create("NILE", "HQ", "1010", "1000"));
        c.Add(AccountMapping.Create("NILE", "HQ", "3010", "3000"));
        c.Add(AccountMapping.Create("NILE", "BR", "1010", "1000"));
        c.Add(AccountMapping.Create("NILE", "BR", "4010", "4000"));
        await c.SaveChangesAsync(Ct);
        await HearJournalAsync(c, "HQ", "JV-1", "2027-01-10", ("1010", 1000m, 0m), ("3010", 0m, 1000m));
        await HearJournalAsync(c, "BR", "JV-1", "2027-01-20", ("1010", 200m, 0m), ("4010", 0m, 200m));
        return c;
    }

    private static GetTranslationHandler Handler(ConsolidationDbContext c, params string[] scopes) =>
        new(new TranslationReader(new EfRepository<Group>(c), new EfRepository<CompanyCopy>(c), new EfRepository<GroupAccount>(c), new EfRepository<AccountMapping>(c),
            new EfRepository<MemberAccountCopy>(c), new EfRepository<MemberBalance>(c), new EfRepository<RateCopy>(c), new CompanyScopes(new TestAccess(scopes))));

    [Fact]
    public async Task ARateCopyFollowsNewerVersionsIgnoresOlderOnesAndKeepsARemovedRateAsMarked()
    {
        await using var context = database.For("tr1");

        await HearRateAsync(context, "egp", "usd", "2027-01-10", 0.04m, 2);
        await HearRateAsync(context, "EGP", "USD", "2027-01-10", 0.09m, 1);
        await HearRateAsync(context, "EGP", "USD", "2027-01-11", 0.05m, 1);
        await HearRateAsync(context, "EGP", "USD", "2027-01-11", 0.05m, 2, removed: true);
        await HearRateAsync(context, "EGP", "EGP", "2027-01-12", 1m);                       // a currency to itself is no rate

        await using var read = database.For("tr1");
        (await read.Rates.OrderBy(r => r.Date).Select(r => $"{r.Date:yyyy-MM-dd} {r.Rate} {r.Removed}").ToListAsync(Ct)).ShouldBe(["2027-01-10 0.04000000 False", "2027-01-11 0.05000000 True"]);
    }

    [Fact]
    public async Task TheMembersAreTranslatedAndTheReserveBalancesEachOfThem()
    {
        await using var context = await WorldAsync("tr2");
        await HearRateAsync(context, "EGP", "USD", "2027-01-10", 0.04m);
        await HearRateAsync(context, "EGP", "USD", "2027-01-31", 0.05m);
        await using var read = database.For("tr2");

        var result = (await Handler(read, AccessScope.Tenant).Handle(new GetTranslationQuery("nile", 2027, 1), Ct)).Value;

        result.Currency.ShouldBe("USD");
        result.Members.Select(m => $"{m.CompanyCode} {m.Currency}").ShouldBe(["BR USD", "HQ EGP"]);
        result.Lines.Select(l => (l.Code, l.Total)).ShouldBe([("1000", 250m), ("3000", -45m), ("4000", -200m)]);
        result.Lines.Single(l => l.Code == "1000").Members.Select(m => m.Amount).ShouldBe([200m, 50m]);           // BR, HQ: 1000 EGP at the 0.05 closing rate
        result.Lines.Single(l => l.Code == "3000").Members.Single(m => m.CompanyCode == "HQ").Amount.ShouldBe(-45m); // at the January average, 0.045
        result.Reserve.Members.Select(m => m.Amount).ShouldBe([0m, -5m]);
        result.Reserve.Total.ShouldBe(-5m);
        result.PriorYears.Total.ShouldBe(0m);
        (result.Complete, result.UnmappedCount, result.Restricted, result.Missing.Count).ShouldBe((true, 0, false, 0));
        (result.Lines.Sum(l => l.Total) + result.Reserve.Total + result.PriorYears.Total).ShouldBe(0m);
    }

    [Fact]
    public async Task AMissingRateIsNamedAndTheFiguresAreNotComplete()
    {
        await using var context = await WorldAsync("tr3");
        await using var read = database.For("tr3");

        var result = (await Handler(read, AccessScope.Tenant).Handle(new GetTranslationQuery("NILE", 2027, 1), Ct)).Value;

        result.Complete.ShouldBeFalse();
        result.Missing.Select(m => $"{m.From}/{m.To} {m.Kind} {m.Period}").ShouldBe(["EGP/USD closing 2027-01", "EGP/USD average 2027-01"]);
        result.Lines.Single(l => l.Code == "1000").Total.ShouldBe(200m);        // only BR, which needs no rate
    }

    [Fact]
    public async Task UnmappedAccountsAreCountedAndOnlyTheCompaniesTheUserMayReadAreTranslated()
    {
        await using var context = await WorldAsync("tr4");
        await HearJournalAsync(context, "BR", "JV-2", "2027-01-21", ("9999", 5m, 0m), ("4010", 0m, 5m));
        await using var read = database.For("tr4");

        var all = (await Handler(read, AccessScope.Tenant).Handle(new GetTranslationQuery("NILE", 2027, 1), Ct)).Value;
        var onlyBranch = (await Handler(read, "company:BR").Handle(new GetTranslationQuery("NILE", 2027, 1), Ct)).Value;

        (all.UnmappedCount, all.Complete, all.Restricted).ShouldBe((1, false, false));
        onlyBranch.Members.Select(m => m.CompanyCode).ShouldBe(["BR"]);
        (onlyBranch.Restricted, onlyBranch.Missing.Count).ShouldBe((true, 0));
        onlyBranch.Lines.Single(l => l.Code == "4000").Total.ShouldBe(-205m);
    }

    [Fact]
    public async Task ANoneExistingGroupAndABadPeriodAreRefused()
    {
        await using var context = await WorldAsync("tr5");
        var handler = Handler(context, AccessScope.Tenant);

        (await handler.Handle(new GetTranslationQuery("NOPE", 2027, 1), Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await handler.Handle(new GetTranslationQuery("NILE", 2027, 13), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await handler.Handle(new GetTranslationQuery("NILE", 1999, 1), Ct)).Status.ShouldBe(ResultStatus.Invalid);
    }
}
