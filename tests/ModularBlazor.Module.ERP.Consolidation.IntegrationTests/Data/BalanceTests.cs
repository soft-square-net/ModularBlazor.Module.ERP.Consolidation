using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;
using ModularBlazor.Module.ERP.Consolidation.UseCases;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Dashboard;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Mapping;
using Ardalis.Result;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>The copies of Finance's accounts and postings, and the lists built on them, on a real PostgreSQL.</summary>
public sealed class BalanceTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);
    }

    private static IntegrationEnvelope Envelope(string type, string subject, object data) =>
        new(Guid.NewGuid(), type, "bal", subject, DateTimeOffset.UnixEpoch, "test", "erp-finance", System.Text.Json.JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));

    private static async Task HearAccountAsync(ConsolidationDbContext c, string company, string code, string type, int version, bool isGroup = false, bool removed = false, string? name = null)
    {
        var data = new { companyCode = company, code, nameEn = name ?? "Account " + code, nameAr = "حساب " + code, type, isGroup, isActive = true, removed, version };
        await new AccountChangedHandler(new EfRepository<MemberAccountCopy>(c)).HandleAsync(Envelope(ConsolidationEvents.AccountChanged, company + code, data), Ct);
        await c.SaveChangesAsync(Ct);
    }

    private static async Task HearJournalAsync(ConsolidationDbContext c, string company, string number, string date, params (string Account, decimal Debit, decimal Credit)[] lines)
    {
        var data = new { companyCode = company, number, date, currency = "EGP", lines = lines.Select(l => new { account = l.Account, debit = l.Debit, credit = l.Credit }) };
        await new JournalPostedHandler(new EfRepository<JournalMark>(c), new EfRepository<MemberBalance>(c)).HandleAsync(Envelope(ConsolidationEvents.JournalPosted, company + number, data), Ct);
        await c.SaveChangesAsync(Ct);
    }

    private async Task<ConsolidationDbContext> GroupWorldAsync(string tenant)
    {
        var c = database.For(tenant);
        c.Add(CompanyCopy.Create("HQ", "HQ Ltd", "HQ", "EGP", true, 1));
        c.Add(CompanyCopy.Create("BR", "BR Ltd", "BR", "USD", true, 1));
        c.Add(Group.Create("NILE", "Nile", null, "EGP", "HQ", [("HQ", 100m), ("BR", 70m)]));
        c.Add(GroupAccount.Create("NILE", "1000", "Cash", null, "asset"));
        await c.SaveChangesAsync(Ct);
        return c;
    }

    private static ListMemberAccountsHandler Handler(ConsolidationDbContext c, params string[] scopes) =>
        new(new EfRepository<Group>(c), new EfRepository<MemberAccountCopy>(c), new EfRepository<MemberBalance>(c), new EfRepository<AccountMapping>(c), new CompanyScopes(new TestAccess(scopes)));

    [Fact]
    public async Task AnAccountCopyTakesANewerVersionAndIgnoresAnOlderOne()
    {
        await using var context = database.For("bal1");

        await HearAccountAsync(context, "hq", "1010", "Asset", 2, name: "Bank");
        await HearAccountAsync(context, "HQ", "1010", "Liability", 1, name: "Older");
        await HearAccountAsync(context, "HQ", "1010", "Asset", 3, removed: true, name: "Bank 2");

        await using var read = database.For("bal1");
        var copy = await read.MemberAccounts.SingleAsync(Ct);
        (copy.CompanyCode, copy.Code, copy.NameEn, copy.Type, copy.Removed, copy.SourceVersion).ShouldBe(("HQ", "1010", "Bank 2", "Asset", true, 3));
    }

    [Fact]
    public async Task AJournalEntryAddsToTheMonthOfItsDateOncePerCompanyAndNumber()
    {
        await using var context = database.For("bal2");

        await HearJournalAsync(context, "HQ", "JV-1", "2027-01-31", ("1010", 100m, 0m), ("1010", 50m, 0m), ("4000", 0m, 150m));
        await HearJournalAsync(context, "HQ", "JV-1", "2027-01-31", ("1010", 100m, 0m), ("4000", 0m, 100m));     // the same entry again: counted once
        await HearJournalAsync(context, "HQ", "JV-2", "2027-02-01", ("1010", 20m, 0m), ("4000", 0m, 20m));
        await HearJournalAsync(context, "BR", "JV-1", "2027-01-15", ("1010", 5m, 0m), ("4000", 0m, 5m));         // another company's entry with the same number

        await using var read = database.For("bal2");
        (await read.JournalMarks.CountAsync(Ct)).ShouldBe(3);
        (await read.MemberBalances.OrderBy(b => b.CompanyCode).ThenBy(b => b.Account).ThenBy(b => b.Month).Select(b => $"{b.CompanyCode} {b.Account} {b.Year}-{b.Month} {b.Debit}/{b.Credit}").ToListAsync(Ct))
            .ShouldBe(["BR 1010 2027-1 5.00/0.00", "BR 4000 2027-1 0.00/5.00", "HQ 1010 2027-1 150.00/0.00", "HQ 1010 2027-2 20.00/0.00", "HQ 4000 2027-1 0.00/150.00", "HQ 4000 2027-2 0.00/20.00"]);
    }

    [Fact]
    public async Task TheUnmappedListHasAccountsWithPostingsThatAreNotMappedAndLeavesOutHeadersAndQuietOnes()
    {
        await using var context = await GroupWorldAsync("bal3");
        await HearAccountAsync(context, "HQ", "1000", "Asset", 1, isGroup: true);
        await HearAccountAsync(context, "HQ", "1010", "Asset", 1);
        await HearAccountAsync(context, "HQ", "1020", "Asset", 1);                    // no postings
        await HearAccountAsync(context, "HQ", "4000", "Revenue", 1);
        await HearAccountAsync(context, "BR", "1010", "Asset", 1);
        await HearJournalAsync(context, "HQ", "JV-1", "2027-01-31", ("1010", 100m, 0m), ("4000", 0m, 100m));
        await HearJournalAsync(context, "BR", "JV-1", "2027-01-31", ("1010", 7m, 0m), ("9999", 0m, 7m));   // 9999: no account copy yet
        context.Add(AccountMapping.Create("NILE", "HQ", "4000", "1000"));
        await context.SaveChangesAsync(Ct);
        await using var read = database.For("bal3");

        var unmapped = await Handler(read, AccessScope.Tenant).Handle(new ListMemberAccountsQuery("nile", null, true), Ct);
        var all = await Handler(read, AccessScope.Tenant).Handle(new ListMemberAccountsQuery("NILE", "hq", false), Ct);

        unmapped.Value.Select(a => (a.CompanyCode, a.Code)).ShouldBe([("BR", "1010"), ("BR", "9999"), ("HQ", "1010")]);
        unmapped.Value.Single(a => a.Code == "9999").NameEn.ShouldBeNull();
        all.Value.Select(a => (a.Code, a.GroupAccount, a.IsGroup)).ShouldBe([("1000", null, true), ("1010", null, false), ("1020", null, false), ("4000", "1000", false)]);
        all.Value.Single(a => a.Code == "1010").Debit.ShouldBe(100m);
    }

    [Fact]
    public async Task ARemovedAccountShowsOnlyWhileItHasPostingsAndOnlyCompaniesTheUserMayReadAreListed()
    {
        await using var context = await GroupWorldAsync("bal4");
        await HearAccountAsync(context, "HQ", "1010", "Asset", 1, removed: true);
        await HearAccountAsync(context, "HQ", "1020", "Asset", 1, removed: true);
        await HearAccountAsync(context, "BR", "1010", "Asset", 1);
        await HearJournalAsync(context, "HQ", "JV-1", "2027-01-31", ("1010", 1m, 0m));
        await HearJournalAsync(context, "BR", "JV-1", "2027-01-31", ("1010", 1m, 0m));
        await using var read = database.For("bal4");

        var everything = await Handler(read, AccessScope.Tenant).Handle(new ListMemberAccountsQuery("NILE", null, false), Ct);
        var onlyBranch = await Handler(read, "company:BR").Handle(new ListMemberAccountsQuery("NILE", null, false), Ct);
        var none = await Handler(read, "company:XX").Handle(new ListMemberAccountsQuery("NILE", null, false), Ct);

        everything.Value.Select(a => (a.CompanyCode, a.Code)).ShouldBe([("BR", "1010"), ("HQ", "1010")]);
        onlyBranch.Value.Select(a => a.CompanyCode).ShouldBe(["BR"]);
        none.Value.ShouldBeEmpty();
        (await Handler(read, AccessScope.Tenant).Handle(new ListMemberAccountsQuery("NOPE", null, false), Ct)).Status.ShouldBe(ResultStatus.NotFound);
    }

    [Fact]
    public async Task AHeaderAccountCannotBeMappedButAnUnknownOneCan()
    {
        await using var context = await GroupWorldAsync("bal5");
        await HearAccountAsync(context, "HQ", "1000", "Asset", 1, isGroup: true);
        var set = new SetMappingHandler(new EfRepository<Group>(context), new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<MemberAccountCopy>(context));

        (await set.Handle(new SetMappingCommand("NILE", new MappingInput("HQ", "1000", "1000")), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await set.Handle(new SetMappingCommand("NILE", new MappingInput("HQ", "7777", "1000")), Ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task TheDashboardCountsUnmappedAccountsForTheCompaniesTheUserMayRead()
    {
        await using var context = await GroupWorldAsync("bal6");
        await HearJournalAsync(context, "HQ", "JV-1", "2027-01-31", ("1010", 1m, 0m), ("4000", 0m, 1m));
        await HearJournalAsync(context, "BR", "JV-1", "2027-01-31", ("1010", 1m, 0m));
        await using var read = database.For("bal6");
        GetDashboardHandler Dashboard(params string[] scopes) => new(new EfRepository<Group>(read), new EfRepository<GroupAccount>(read), new EfRepository<AccountMapping>(read),
            new EfRepository<MemberAccountCopy>(read), new EfRepository<MemberBalance>(read), new CompanyScopes(new TestAccess(scopes)), new Clock());

        (await Dashboard(AccessScope.Tenant).Handle(new GetDashboardQuery(), Ct)).Value.Tiles.Single(t => t.Code == "unmapped").Value.ShouldBe("3");
        (await Dashboard("company:HQ").Handle(new GetDashboardQuery(), Ct)).Value.Tiles.Single(t => t.Code == "unmapped").Value.ShouldBe("2");
    }
}
