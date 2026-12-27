using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using soft.square.net.WebApi.Contracts.Security;
using Microsoft.EntityFrameworkCore;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Chart;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Dashboard;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Groups;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Mapping;
using Ardalis.Result;
using soft.square.net.WebApi.Data;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>Groups, their chart and the account mapping on a real PostgreSQL built by the module's migrations.</summary>
public sealed class GroupTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);
    }

    private async Task<ConsolidationDbContext> TenantAsync(string tenant, params (string Code, string Currency, bool Active)[] companies)
    {
        var context = database.For(tenant);
        foreach (var (code, currency, active) in companies.Length == 0 ? [("HQ", "EGP", true), ("BR", "USD", true)] : companies)
            context.Add(CompanyCopy.Create(code, code + " Ltd", code + " ش", currency, active, 1));
        await context.SaveChangesAsync(Ct);
        return context;
    }

    private static CompanyDirectory Directory(ConsolidationDbContext c) => new(new EfRepository<CompanyCopy>(c), new CompanyCopyTests.NoCompanies());

    private static GroupInput Input(string code = "NILE", params MemberInput[] members) => new(code, "Nile Group", "مجموعة النيل", "egp", "hq",
        members.Length == 0 ? [new("HQ", 100m), new("BR", 70m)] : members, true);

    private static Task<Result<GroupDto>> CreateAsync(ConsolidationDbContext c, GroupInput input) =>
        new CreateGroupHandler(new EfRepository<Group>(c), new EfRepository<CompanyCopy>(c), Directory(c)).Handle(new CreateGroupCommand(input), Ct).AsTask();

    private static Task<Result<GroupAccountDto>> AddAccountAsync(ConsolidationDbContext c, string group, string code, string type = "asset") =>
        new CreateAccountHandler(new EfRepository<Group>(c), new EfRepository<GroupAccount>(c)).Handle(new CreateAccountCommand(group, new AccountInput(code, "Account " + code, null, type, true)), Ct).AsTask();

    private static Task<Result<MappingDto>> MapAsync(ConsolidationDbContext c, string group, string company, string memberAccount, string target) =>
        new SetMappingHandler(new EfRepository<Group>(c), new EfRepository<GroupAccount>(c), new EfRepository<AccountMapping>(c), new EfRepository<MemberAccountCopy>(c))
            .Handle(new SetMappingCommand(group, new MappingInput(company, memberAccount, target)), Ct).AsTask();

    [Fact]
    public async Task AGroupIsSavedWithItsMembersAndSharesAndListedWithTheCompanyNames()
    {
        await using var context = await TenantAsync("grp1");

        var made = await CreateAsync(context, Input());

        made.IsSuccess.ShouldBeTrue();
        (made.Value.Code, made.Value.Currency, made.Value.ParentCompany, made.Value.Version).ShouldBe(("NILE", "EGP", "HQ", 0));
        await using var read = database.For("grp1");
        var list = await new ListGroupsHandler(new EfRepository<Group>(read), new EfRepository<CompanyCopy>(read)).Handle(new ListGroupsQuery(false), Ct);
        var group = list.Value.ShouldHaveSingleItem();
        group.Members.Select(m => (m.CompanyCode, m.NameEn, m.BaseCurrency, m.SharePercent, m.IsParent)).ShouldBe([("HQ", "HQ Ltd", "EGP", 100m, true), ("BR", "BR Ltd", "USD", 70m, false)]);
        (await new GetGroupHandler(new EfRepository<Group>(read), new EfRepository<CompanyCopy>(read)).Handle(new GetGroupQuery("nile"), Ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task ASecondGroupWithTheSameCodeAnUnknownCompanyAndAnInactiveOneAreRefused()
    {
        await using var context = await TenantAsync("grp2", ("HQ", "EGP", true), ("BR", "USD", true), ("OLD", "EGP", false));
        (await CreateAsync(context, Input())).IsSuccess.ShouldBeTrue();

        (await CreateAsync(context, Input("nile"))).Status.ShouldBe(ResultStatus.Conflict);
        (await CreateAsync(context, Input("G2", new("HQ", 100m), new("NOPE", 50m)))).Status.ShouldBe(ResultStatus.NotFound);
        (await CreateAsync(context, Input("G3", new("HQ", 100m), new("OLD", 50m)))).Status.ShouldBe(ResultStatus.Invalid);
        (await context.Groups.CountAsync(Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task UpdatingReplacesTheMembersAndAStaleVersionIsAConflict()
    {
        await using var context = await TenantAsync("grp3", ("HQ", "EGP", true), ("BR", "USD", true), ("EU", "EUR", true));
        var made = await CreateAsync(context, Input());
        var update = new UpdateGroupHandler(new EfRepository<Group>(context), new EfRepository<AccountMapping>(context), new EfRepository<CompanyCopy>(context), Directory(context));

        var changed = await update.Handle(new UpdateGroupCommand("NILE", made.Value.Version, Input(members: [new("HQ", 100m), new("EU", 40m)]) with { NameEn = "Nile 2" }), Ct);
        var stale = await update.Handle(new UpdateGroupCommand("NILE", made.Value.Version, Input()), Ct);

        changed.IsSuccess.ShouldBeTrue();
        (changed.Value.NameEn, changed.Value.Version).ShouldBe(("Nile 2", 1));
        changed.Value.Members.Select(m => (m.CompanyCode, m.SharePercent)).ShouldBe([("HQ", 100m), ("EU", 40m)]);
        stale.Status.ShouldBe(ResultStatus.Conflict);
        await using var read = database.For("grp3");
        (await read.Groups.Include(g => g.Members).SingleAsync(Ct)).Members.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ACompanyWithMappedAccountsCannotBeTakenOutOfTheGroup()
    {
        await using var context = await TenantAsync("grp4");
        await CreateAsync(context, Input());
        await AddAccountAsync(context, "NILE", "1000");
        (await MapAsync(context, "NILE", "BR", "A-1", "1000")).IsSuccess.ShouldBeTrue();
        var update = new UpdateGroupHandler(new EfRepository<Group>(context), new EfRepository<AccountMapping>(context), new EfRepository<CompanyCopy>(context), Directory(context));

        var result = await update.Handle(new UpdateGroupCommand("NILE", 0, Input(members: [new("HQ", 100m)])), Ct);

        result.Status.ShouldBe(ResultStatus.Conflict);
        result.Errors.Single().ShouldContain("BR");
    }

    [Fact]
    public async Task AGroupWithoutAChartIsDeletedAndOneWithAChartOrMappingsIsNot()
    {
        await using var context = await TenantAsync("grp5");
        await CreateAsync(context, Input());
        await CreateAsync(context, Input("EMPTY"));
        await AddAccountAsync(context, "NILE", "1000");
        var delete = new DeleteGroupHandler(new EfRepository<Group>(context), new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context));

        (await delete.Handle(new DeleteGroupCommand("NILE"), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await delete.Handle(new DeleteGroupCommand("empty"), Ct)).IsSuccess.ShouldBeTrue();
        (await delete.Handle(new DeleteGroupCommand("GONE"), Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await context.Groups.Select(g => g.Code).ToListAsync(Ct)).ShouldBe(["NILE"]);
    }

    [Fact]
    public async Task TheChartRefusesADuplicateCodeAndAnUnknownGroupAndNeedsNoMappingToDelete()
    {
        await using var context = await TenantAsync("grp6");
        await CreateAsync(context, Input());

        (await AddAccountAsync(context, "NILE", "1000")).IsSuccess.ShouldBeTrue();
        (await AddAccountAsync(context, "nile", "1000")).Status.ShouldBe(ResultStatus.Conflict);
        (await AddAccountAsync(context, "NOPE", "1000")).Status.ShouldBe(ResultStatus.NotFound);
        var delete = new DeleteAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context));
        (await delete.Handle(new DeleteAccountCommand("NILE", "1000"), Ct)).IsSuccess.ShouldBeTrue();
        (await context.GroupAccounts.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task AnAccountThatIsMappedToCannotBeSwitchedOffOrDeletedUntilTheMappingMoves()
    {
        await using var context = await TenantAsync("grp7");
        await CreateAsync(context, Input());
        await AddAccountAsync(context, "NILE", "1000");
        await AddAccountAsync(context, "NILE", "1100");
        await MapAsync(context, "NILE", "HQ", "A-1", "1000");
        var update = new UpdateAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context));
        var delete = new DeleteAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context));

        (await update.Handle(new UpdateAccountCommand("NILE", "1000", 0, new AccountInput(null, "Cash", null, "asset", false)), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await delete.Handle(new DeleteAccountCommand("NILE", "1000"), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        await MapAsync(context, "NILE", "HQ", "a-1", "1100");
        var off = await update.Handle(new UpdateAccountCommand("NILE", "1000", 0, new AccountInput(null, "Cash", null, "asset", false)), Ct);
        off.IsSuccess.ShouldBeTrue();
        (off.Value.IsActive, off.Value.Version).ShouldBe((false, 1));
        (await update.Handle(new UpdateAccountCommand("NILE", "1000", 0, new AccountInput(null, "Cash", null, "asset", true)), Ct)).Status.ShouldBe(ResultStatus.Conflict);
    }

    [Fact]
    public async Task MappingAnAccountAgainMovesItAndTheListCountsPerGroupAccount()
    {
        await using var context = await TenantAsync("grp8");
        await CreateAsync(context, Input());
        await AddAccountAsync(context, "NILE", "1000");
        await AddAccountAsync(context, "NILE", "1100");

        (await MapAsync(context, "nile", "hq", " a-1 ", "1000")).IsSuccess.ShouldBeTrue();
        (await MapAsync(context, "NILE", "BR", "A-1", "1000")).IsSuccess.ShouldBeTrue();
        var moved = await MapAsync(context, "NILE", "HQ", "A-1", "1100");

        moved.Value.GroupAccountCode.ShouldBe("1100");
        (await context.AccountMappings.CountAsync(Ct)).ShouldBe(2);
        await using var read = database.For("grp8");
        var chart = await new ListChartHandler(new EfRepository<Group>(read), new EfRepository<GroupAccount>(read), new EfRepository<AccountMapping>(read)).Handle(new ListChartQuery("NILE"), Ct);
        chart.Value.Select(a => (a.Code, a.MappedAccounts)).ShouldBe([("1000", 1), ("1100", 1)]);
        var list = new ListMappingsHandler(new EfRepository<Group>(read), new EfRepository<AccountMapping>(read), new EfRepository<GroupAccount>(read));
        (await list.Handle(new ListMappingsQuery("NILE", null), Ct)).Value.Select(m => (m.CompanyCode, m.MemberAccount, m.GroupAccountCode)).ShouldBe([("BR", "A-1", "1000"), ("HQ", "A-1", "1100")]);
        (await list.Handle(new ListMappingsQuery("NILE", "hq"), Ct)).Value.ShouldHaveSingleItem().GroupAccountNameEn.ShouldBe("Account 1100");
    }

    [Fact]
    public async Task AMappingNeedsAMemberCompanyAnExistingActiveGroupAccountAndCanBeDeleted()
    {
        await using var context = await TenantAsync("grp9", ("HQ", "EGP", true), ("BR", "USD", true), ("EU", "EUR", true));
        await CreateAsync(context, Input());
        await AddAccountAsync(context, "NILE", "1000");
        await new UpdateAccountHandler(new EfRepository<GroupAccount>(context), new EfRepository<AccountMapping>(context), new EfRepository<EliminationRule>(context))
            .Handle(new UpdateAccountCommand("NILE", "1000", 0, new AccountInput(null, "Cash", null, "asset", false)), Ct);
        await AddAccountAsync(context, "NILE", "1100");

        (await MapAsync(context, "NILE", "EU", "A-1", "1100")).Status.ShouldBe(ResultStatus.Invalid);
        (await MapAsync(context, "NILE", "HQ", "A-1", "9999")).Status.ShouldBe(ResultStatus.NotFound);
        (await MapAsync(context, "NILE", "HQ", "A-1", "1000")).Status.ShouldBe(ResultStatus.Conflict);
        (await MapAsync(context, "NOPE", "HQ", "A-1", "1100")).Status.ShouldBe(ResultStatus.NotFound);
        var ok = await MapAsync(context, "NILE", "HQ", "A-1", "1100");
        var delete = new DeleteMappingHandler(new EfRepository<AccountMapping>(context));
        (await delete.Handle(new DeleteMappingCommand("NILE", ok.Value.Id), Ct)).IsSuccess.ShouldBeTrue();
        (await delete.Handle(new DeleteMappingCommand("NILE", ok.Value.Id), Ct)).Status.ShouldBe(ResultStatus.NotFound);
    }

    [Fact]
    public async Task TenantsDoNotSeeEachOthersGroupsAndTheDashboardCountsOwnRows()
    {
        await using (var a = await TenantAsync("grp10a"))
        {
            await CreateAsync(a, Input());
            await AddAccountAsync(a, "NILE", "1000");
            await MapAsync(a, "NILE", "HQ", "A-1", "1000");
        }

        await using var b = await TenantAsync("grp10b");
        (await b.Groups.CountAsync(Ct)).ShouldBe(0);
        await using var read = database.For("grp10a");
        var dashboard = await new GetDashboardHandler(new EfRepository<Group>(read), new EfRepository<GroupAccount>(read), new EfRepository<AccountMapping>(read),
            new EfRepository<MemberAccountCopy>(read), new EfRepository<MemberBalance>(read), new CompanyScopes(new TestAccess(AccessScope.Tenant)), new Clock()).Handle(new GetDashboardQuery(), Ct);
        dashboard.Value.Tiles.Select(t => (t.Code, t.Value)).ShouldBe([("groups", "1"), ("members", "2"), ("accounts", "1"), ("mappings", "1"), ("unmapped", "0")]);
    }
}
