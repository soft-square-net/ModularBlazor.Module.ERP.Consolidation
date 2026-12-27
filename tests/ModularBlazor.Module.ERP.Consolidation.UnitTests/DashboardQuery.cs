using Ardalis.Specification;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Dashboard;
using soft.square.net.WebApi.Contracts.Security;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class DashboardQuery
{
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);
    }

    private static GetDashboardHandler Handler(IEnumerable<Group> groups, int accounts, int mappings)
    {
        var g = Substitute.For<IReadRepository<Group>>();
        g.ListAsync(Arg.Any<ISpecification<Group>>(), Arg.Any<CancellationToken>()).Returns([.. groups]);
        var a = Substitute.For<IReadRepository<GroupAccount>>();
        a.CountAsync(Arg.Any<CancellationToken>()).Returns(accounts);
        var m = Substitute.For<IReadRepository<AccountMapping>>();
        m.CountAsync(Arg.Any<CancellationToken>()).Returns(mappings);
        var memberAccounts = Substitute.For<IReadRepository<MemberAccountCopy>>();
        memberAccounts.ListAsync(Arg.Any<ISpecification<MemberAccountCopy>>(), Arg.Any<CancellationToken>()).Returns([]);
        var balances = Substitute.For<IReadRepository<MemberBalance>>();
        balances.ListAsync(Arg.Any<ISpecification<MemberBalance>>(), Arg.Any<CancellationToken>()).Returns([]);
        m.ListAsync(Arg.Any<ISpecification<AccountMapping>>(), Arg.Any<CancellationToken>()).Returns([]);
        var access = Substitute.For<IAccessScopes>();
        access.HasPermissionAsync(Arg.Any<string>(), Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(true);
        return new GetDashboardHandler(g, a, m, memberAccounts, balances, new CompanyScopes(access), new Clock());
    }

    [Fact]
    public async Task NothingMadeGivesFiveTilesAtZero()
    {
        var result = await Handler([], 0, 0).Handle(new GetDashboardQuery(), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Tiles.Select(t => (t.Code, t.Value)).ShouldBe([("groups", "0"), ("members", "0"), ("accounts", "0"), ("mappings", "0"), ("unmapped", "0")]);
        result.Value.GeneratedAt.ShouldBe(new DateTimeOffset(2027, 3, 15, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task OnlyActiveGroupsAndTheirMembersAreCounted()
    {
        var on = Group.Create("G1", "Group", null, "EGP", "HQ", [("HQ", 100m), ("BR", 60m)]);
        var off = Group.Create("G2", "Old", null, "EGP", "HQ", [("HQ", 100m), ("BR", 100m), ("X", 100m)]);
        off.Edit("Old", null, "EGP", "HQ", [("HQ", 100m), ("BR", 100m), ("X", 100m)], false);

        var result = await Handler([on, off], 12, 40).Handle(new GetDashboardQuery(), CancellationToken.None);

        result.Value.Tiles.Select(t => (t.Code, t.Value)).ShouldBe([("groups", "1"), ("members", "2"), ("accounts", "12"), ("mappings", "40"), ("unmapped", "0")]);
        result.Value.Tiles.ShouldAllBe(t => t.DrillTo!.StartsWith("erp-consolidation/"));
    }
}
