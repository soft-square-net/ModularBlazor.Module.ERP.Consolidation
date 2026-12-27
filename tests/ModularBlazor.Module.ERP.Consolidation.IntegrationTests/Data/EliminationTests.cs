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
using ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;
using ModularBlazor.Module.ERP.Consolidation.UseCases;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Chart;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>The elimination rules and the entries they make, on a real PostgreSQL.</summary>
public sealed class EliminationTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task HearJournalAsync(ConsolidationDbContext c, string company, string number, string date, params (string Account, decimal Debit, decimal Credit)[] lines)
    {
        var data = new { companyCode = company, number, date, lines = lines.Select(l => new { account = l.Account, debit = l.Debit, credit = l.Credit }) };
        var envelope = new IntegrationEnvelope(Guid.NewGuid(), ConsolidationEvents.JournalPosted, "el", company + number, DateTimeOffset.UnixEpoch, "test", "erp-finance",
            System.Text.Json.JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));
        await new JournalPostedHandler(new EfRepository<JournalMark>(c), new EfRepository<MemberBalance>(c)).HandleAsync(envelope, Ct);
        await c.SaveChangesAsync(Ct);
    }

    /// <summary>Both companies keep USD books like the group: HQ is owed 120 by the branch (1510 to 1500), the branch owes HQ 100 (2510 to 2500).</summary>
    private async Task<ConsolidationDbContext> WorldAsync(string tenant)
    {
        var c = database.For(tenant);
        c.Add(CompanyCopy.Create("HQ", "HQ Ltd", "HQ", "USD", true, 1));
        c.Add(CompanyCopy.Create("BR", "BR Ltd", "BR", "USD", true, 1));
        c.Add(Group.Create("NILE", "Nile", null, "USD", "HQ", [("HQ", 100m), ("BR", 100m)]));
        c.Add(GroupAccount.Create("NILE", "1500", "IC receivable", "ذمم مدينة", "asset"));
        c.Add(GroupAccount.Create("NILE", "2500", "IC payable", "ذمم دائنة", "liability"));
        c.Add(GroupAccount.Create("NILE", "9000", "Other", "أخرى", "equity"));
        c.Add(AccountMapping.Create("NILE", "HQ", "1510", "1500"));
        c.Add(AccountMapping.Create("NILE", "BR", "2510", "2500"));
        c.Add(AccountMapping.Create("NILE", "HQ", "9010", "9000"));
        c.Add(AccountMapping.Create("NILE", "BR", "9010", "9000"));
        await c.SaveChangesAsync(Ct);
        await HearJournalAsync(c, "HQ", "JV-1", "2027-01-10", ("1510", 120m, 0m), ("9010", 0m, 120m));
        await HearJournalAsync(c, "BR", "JV-1", "2027-01-11", ("9010", 100m, 0m), ("2510", 0m, 100m));
        return c;
    }

    private static CreateEliminationRuleHandler Create(ConsolidationDbContext c) => new(new EfRepository<Group>(c), new EfRepository<GroupAccount>(c), new EfRepository<EliminationRule>(c));

    private static GetEliminationsHandler Result(ConsolidationDbContext c, params string[] scopes) =>
        new(new TranslationReader(new EfRepository<Group>(c), new EfRepository<CompanyCopy>(c), new EfRepository<GroupAccount>(c), new EfRepository<AccountMapping>(c),
            new EfRepository<MemberAccountCopy>(c), new EfRepository<MemberBalance>(c), new EfRepository<RateCopy>(c), new CompanyScopes(new TestAccess(scopes))),
            new EliminationReader(new EfRepository<EliminationRule>(c), new EfRepository<GroupAccount>(c)));

    [Fact]
    public async Task ARuleNeedsTwoSwitchedOnAccountsOfTheGroupChartAndAUniqueCode()
    {
        await using var context = await WorldAsync("el1");
        context.Add(GroupAccount.Create("NILE", "7000", "Old", null, "expense"));
        await context.SaveChangesAsync(Ct);
        await new UpdateAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context))
            .Handle(new UpdateAccountCommand("NILE", "7000", 0, new AccountInput(null, "Old", null, "expense", false)), Ct);
        var create = Create(context);

        (await create.Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("bal", "Balances", null, "2500", "1500", true)), Ct)).IsSuccess.ShouldBeTrue();
        (await create.Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("BAL", "Again", null, "2500", "1500", true)), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await create.Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("X", "X", null, "2500", "6666", true)), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await create.Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("Y", "Y", null, "2500", "7000", true)), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await create.Handle(new CreateEliminationRuleCommand("NOPE", new RuleInput("Z", "Z", null, "2500", "1500", true)), Ct)).Status.ShouldBe(ResultStatus.NotFound);
    }

    [Fact]
    public async Task AnAccountARuleUsesCannotBeSwitchedOffOrDeletedUntilTheRuleIsGone()
    {
        await using var context = await WorldAsync("el2");
        await Create(context).Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("BAL", "Balances", null, "2500", "1500", true)), Ct);
        var update = new UpdateAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context));
        var delete = new DeleteAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context));
        await context.AccountMappings.Where(m => m.GroupAccountCode == "1500").ExecuteDeleteAsync(Ct);

        (await update.Handle(new UpdateAccountCommand("NILE", "1500", 0, new AccountInput(null, "IC receivable", null, "asset", false)), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await delete.Handle(new DeleteAccountCommand("NILE", "1500"), Ct)).Status.ShouldBe(ResultStatus.Conflict);

        (await new DeleteEliminationRuleHandler(new EfRepository<EliminationRule>(context)).Handle(new DeleteEliminationRuleCommand("NILE", "bal"), Ct)).IsSuccess.ShouldBeTrue();
        (await delete.Handle(new DeleteAccountCommand("NILE", "1500"), Ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task TheEliminationEntryTakesTheSmallerSideAndTheDifferenceIsShown()
    {
        await using var context = await WorldAsync("el3");
        await Create(context).Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("BAL", "Balances", "أرصدة", "2500", "1500", true)), Ct);
        await Create(context).Handle(new CreateEliminationRuleCommand("NILE", new RuleInput("OFF", "Switched off", null, "9000", "1500", true)), Ct);
        await new UpdateEliminationRuleHandler(new EfRepository<GroupAccount>(context), new EfRepository<EliminationRule>(context))
            .Handle(new UpdateEliminationRuleCommand("NILE", "OFF", 0, new RuleInput(null, "Switched off", null, "9000", "1500", false)), Ct);
        await using var read = database.For("el3");

        var result = (await Result(read, AccessScope.Tenant).Handle(new GetEliminationsQuery("nile", 2027, 1), Ct)).Value;

        result.Rules.Select(r => (r.Code, r.NameAr, r.DebitSide, r.CreditSide, r.Eliminated, r.Difference)).ShouldBe([("BAL", "أرصدة", 100m, 120m, 100m, 20m)]);
        result.Entries.Select(e => (e.Account, e.NameEn, e.Amount)).ShouldBe([("1500", "IC receivable", -100m), ("2500", "IC payable", 100m)]);
        (result.Complete, result.Restricted, result.Currency).ShouldBe((true, false, "USD"));
    }

    [Fact]
    public async Task AGroupWithoutRulesHasNoEliminationsAndAMissingGroupIsNotFound()
    {
        await using var context = await WorldAsync("el4");

        (await Result(context, AccessScope.Tenant).Handle(new GetEliminationsQuery("NILE", 2027, 1), Ct)).Value.Rules.ShouldBeEmpty();
        (await Result(context, AccessScope.Tenant).Handle(new GetEliminationsQuery("NOPE", 2027, 1), Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await Result(context, AccessScope.Tenant).Handle(new GetEliminationsQuery("NILE", 2027, 14), Ct)).Status.ShouldBe(ResultStatus.Invalid);
    }
}
