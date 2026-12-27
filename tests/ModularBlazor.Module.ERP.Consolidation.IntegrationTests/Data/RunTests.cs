using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;
using ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;
using ModularBlazor.Module.ERP.Consolidation.UseCases;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>Runs: start, make final (frozen figures), reopen with a reason, delete, on a real PostgreSQL.</summary>
public sealed class RunTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 2, 1, 9, 0, 0, TimeSpan.Zero);
    }

    private static async Task HearJournalAsync(ConsolidationDbContext c, string company, string number, string date, params (string Account, decimal Debit, decimal Credit)[] lines)
    {
        var data = new { companyCode = company, number, date, lines = lines.Select(l => new { account = l.Account, debit = l.Debit, credit = l.Credit }) };
        var envelope = new IntegrationEnvelope(Guid.NewGuid(), ConsolidationEvents.JournalPosted, "run", company + number, DateTimeOffset.UnixEpoch, "test", "erp-finance",
            System.Text.Json.JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));
        await new JournalPostedHandler(new EfRepository<JournalMark>(c), new EfRepository<MemberBalance>(c)).HandleAsync(envelope, Ct);
        await c.SaveChangesAsync(Ct);
    }

    /// <summary>Both companies keep USD books like the group; HQ is owed 120 (1510 to 1500), the branch owes 100 (2510 to 2500); one rule eliminates the two.</summary>
    private async Task<ConsolidationDbContext> WorldAsync(string tenant)
    {
        var c = database.For(tenant);
        c.Add(CompanyCopy.Create("HQ", "HQ Ltd", "HQ", "USD", true, 1));
        c.Add(CompanyCopy.Create("BR", "BR Ltd", "BR", "USD", true, 1));
        c.Add(Group.Create("NILE", "Nile", null, "USD", "HQ", [("HQ", 100m), ("BR", 100m)]));
        c.Add(GroupAccount.Create("NILE", "1500", "IC receivable", null, "asset"));
        c.Add(GroupAccount.Create("NILE", "2500", "IC payable", null, "liability"));
        c.Add(GroupAccount.Create("NILE", "9000", "Other", null, "equity"));
        c.Add(AccountMapping.Create("NILE", "HQ", "1510", "1500"));
        c.Add(AccountMapping.Create("NILE", "BR", "2510", "2500"));
        c.Add(AccountMapping.Create("NILE", "HQ", "9010", "9000"));
        c.Add(AccountMapping.Create("NILE", "BR", "9010", "9000"));
        c.Add(EliminationRule.Create("NILE", "BAL", "Balances", null, "2500", "1500"));
        await c.SaveChangesAsync(Ct);
        await HearJournalAsync(c, "HQ", "JV-1", "2027-01-10", ("1510", 120m, 0m), ("9010", 0m, 120m));
        await HearJournalAsync(c, "BR", "JV-1", "2027-01-11", ("9010", 100m, 0m), ("2510", 0m, 100m));
        return c;
    }

    private static TranslationReader Reader(ConsolidationDbContext c, params string[] scopes) =>
        new(new EfRepository<Group>(c), new EfRepository<CompanyCopy>(c), new EfRepository<GroupAccount>(c), new EfRepository<AccountMapping>(c),
            new EfRepository<MemberAccountCopy>(c), new EfRepository<MemberBalance>(c), new EfRepository<RateCopy>(c), new CompanyScopes(new TestAccess(scopes)));

    private static EliminationReader Elims(ConsolidationDbContext c) => new(new EfRepository<EliminationRule>(c), new EfRepository<GroupAccount>(c));

    private static CreateRunHandler Create(ConsolidationDbContext c, string user = "ann") => new(new EfRepository<Group>(c), new EfRepository<ConsolidationRun>(c), new TestAccess(AccessScope.Tenant) { User = user }, new Clock());

    private static FinalizeRunHandler Finalize(ConsolidationDbContext c, string user = "bob", params string[] scopes) =>
        new(new EfRepository<ConsolidationRun>(c), Reader(c, scopes.Length == 0 ? [AccessScope.Tenant] : scopes), Elims(c), new EfRepository<AccountMapping>(c), new EfRepository<EliminationRule>(c),
            new TestAccess(AccessScope.Tenant) { User = user }, new Clock());

    private static ReopenRunHandler Reopen(ConsolidationDbContext c, string user = "cy") => new(new EfRepository<ConsolidationRun>(c), new TestAccess(AccessScope.Tenant) { User = user }, new Clock());

    private static GetRunHandler Get(ConsolidationDbContext c, params string[] scopes) =>
        new(new EfRepository<Group>(c), new EfRepository<ConsolidationRun>(c), Reader(c, scopes), Elims(c), new EfRepository<AccountMapping>(c), new EfRepository<EliminationRule>(c),
            new CompanyScopes(new TestAccess(scopes)));

    [Fact]
    public async Task ARunIsStartedOncePerMonthForAnActiveGroupWithARealPeriod()
    {
        await using var context = await WorldAsync("run1");
        var create = Create(context);

        var first = await create.Handle(new CreateRunCommand("nile", new RunPeriod(2027, 1)), Ct);

        first.IsSuccess.ShouldBeTrue();
        (first.Value.Status, first.Value.Year, first.Value.Month).ShouldBe(("draft", 2027, 1));
        (await create.Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 1)), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await create.Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 13)), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await create.Handle(new CreateRunCommand("NOPE", new RunPeriod(2027, 1)), Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await new ListRunsHandler(new EfRepository<Group>(context), new EfRepository<ConsolidationRun>(context)).Handle(new ListRunsQuery("NILE"), Ct)).Value.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ADraftShowsLiveFiguresAndFinalFreezesThemAgainstLaterChanges()
    {
        await using var context = await WorldAsync("run2");
        await Create(context).Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 1)), Ct);
        await using var read1 = database.For("run2");
        var live = (await Get(read1, AccessScope.Tenant).Handle(new GetRunQuery("NILE", 2027, 1), Ct)).Value;
        live.Frozen.ShouldBeFalse();
        live.Figures!.Eliminations.Rules.Single().Eliminated.ShouldBe(100m);

        var run = (await Finalize(context).Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct)).Value;
        run.Status.ShouldBe("final");
        run.FinalizedBy.ShouldBe("bob");

        // After it is final: more postings, a changed mapping and a switched-off rule; the frozen figures stay.
        await HearJournalAsync(context, "HQ", "JV-9", "2027-01-20", ("1510", 500m, 0m), ("9010", 0m, 500m));
        context.AccountMappings.RemoveRange(context.AccountMappings.Where(m => m.GroupCode == "NILE"));
        await context.SaveChangesAsync(Ct);
        await using var read2 = database.For("run2");
        var frozen = (await Get(read2, AccessScope.Tenant).Handle(new GetRunQuery("NILE", 2027, 1), Ct)).Value;

        frozen.Frozen.ShouldBeTrue();
        frozen.Figures!.Translation.Lines.Single(l => l.Code == "1500").Total.ShouldBe(120m);
        frozen.Figures.Eliminations.Rules.Single().Eliminated.ShouldBe(100m);
        frozen.Figures.Mapping.Count.ShouldBe(4);
        frozen.Figures.Rules.Select(r => r.Code).ShouldBe(["BAL"]);
        frozen.History.Select(h => h.Action).ShouldBe(["created", "finalized"]);
    }

    [Fact]
    public async Task ARunWithUnmappedAccountsOrMissingRatesCannotBeMadeFinalButAStaleVersionAndASecondFinalAreRefused()
    {
        await using var context = await WorldAsync("run3");
        await Create(context).Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 1)), Ct);
        await HearJournalAsync(context, "BR", "JV-2", "2027-01-12", ("7777", 5m, 0m), ("9010", 0m, 5m));
        var finalize = Finalize(context);

        var unmapped = await finalize.Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct);
        unmapped.Status.ShouldBe(ResultStatus.Invalid);
        unmapped.ValidationErrors.Single().ErrorMessage.ShouldContain("1 account(s) with postings are not mapped");

        context.Add(AccountMapping.Create("NILE", "BR", "7777", "9000"));
        (await context.Companies.SingleAsync(c => c.Code == "BR", Ct)).Apply("BR Ltd", "BR", "EUR", true, 2);   // the branch now keeps EUR books and no rate is known
        await context.SaveChangesAsync(Ct);
        await using var again = database.For("run3");
        var missing = await Finalize(again).Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct);
        missing.Status.ShouldBe(ResultStatus.Invalid);
        missing.ValidationErrors.Single().ErrorMessage.ShouldContain("EUR/USD");

        (await Finalize(again).Handle(new FinalizeRunCommand("NILE", 2027, 1, 5), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await Finalize(again).Handle(new FinalizeRunCommand("NILE", 2027, 2, 0), Ct)).Status.ShouldBe(ResultStatus.NotFound);
    }

    [Fact]
    public async Task OnlyAUserWhoMayReadEveryMemberCanMakeItFinalAndOthersDoNotSeeTheFrozenFigures()
    {
        await using var context = await WorldAsync("run4");
        await Create(context).Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 1)), Ct);

        (await Finalize(context, "bob", "company:HQ").Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await Finalize(context).Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct)).IsSuccess.ShouldBeTrue();
        await using var read = database.For("run4");

        var partial = (await Get(read, "company:HQ").Handle(new GetRunQuery("NILE", 2027, 1), Ct)).Value;
        var whole = (await Get(read, AccessScope.Tenant).Handle(new GetRunQuery("NILE", 2027, 1), Ct)).Value;

        (partial.Restricted, partial.Figures).ShouldBe((true, null));
        (whole.Restricted, whole.Figures is not null).ShouldBe((false, true));
    }

    [Fact]
    public async Task ReopeningNeedsAReasonLeavesATrailAndTheRunCanBeMadeFinalAgainWhileAFinalRunIsNeverDeleted()
    {
        await using var context = await WorldAsync("run5");
        await Create(context).Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 1)), Ct);
        await Create(context).Handle(new CreateRunCommand("NILE", new RunPeriod(2027, 2)), Ct);
        await Finalize(context).Handle(new FinalizeRunCommand("NILE", 2027, 1, 0), Ct);
        var reopen = Reopen(context);
        var delete = new DeleteRunHandler(new EfRepository<ConsolidationRun>(context));

        (await reopen.Handle(new ReopenRunCommand("NILE", 2027, 2, 0, "why"), Ct)).Status.ShouldBe(ResultStatus.Conflict);        // not final
        (await reopen.Handle(new ReopenRunCommand("NILE", 2027, 1, 0, "why"), Ct)).Status.ShouldBe(ResultStatus.Conflict);        // stale version (final is version 1)
        (await delete.Handle(new DeleteRunCommand("NILE", 2027, 1), Ct)).Status.ShouldBe(ResultStatus.Conflict);                 // was final
        Should.Throw<Exception>(async () => await reopen.Handle(new ReopenRunCommand("NILE", 2027, 1, 1, " "), Ct));
        context.ChangeTracker.Clear();
        (await reopen.Handle(new ReopenRunCommand("NILE", 2027, 1, 1, "late entry"), Ct)).Value.Status.ShouldBe("reopened");
        (await delete.Handle(new DeleteRunCommand("NILE", 2027, 2), Ct)).IsSuccess.ShouldBeTrue();                               // never final

        await using var read = database.For("run5");
        var run = (await Get(read, AccessScope.Tenant).Handle(new GetRunQuery("NILE", 2027, 1), Ct)).Value;
        run.Frozen.ShouldBeFalse();
        run.History.Select(h => (h.Action, h.By, h.Note)).ShouldBe([("created", "ann", null), ("finalized", "bob", null), ("reopened", "cy", "late entry")]);
        (await Finalize(read).Handle(new FinalizeRunCommand("NILE", 2027, 1, 2), Ct)).Value.Status.ShouldBe("final");
    }
}
