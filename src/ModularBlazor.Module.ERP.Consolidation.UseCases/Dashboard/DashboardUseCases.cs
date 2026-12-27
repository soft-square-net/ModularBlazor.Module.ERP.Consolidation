using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Dashboard;

/// <summary>One figure on the dashboard.</summary>
public sealed record DashboardTileDto(string Code, string TitleEn, string TitleAr, string Value, string? DrillTo);

/// <summary>The dashboard of the module: it is about groups, which span companies, so it belongs to no one company. Counts only; the group figures arrive with the runs (G4).</summary>
public sealed record DashboardDto(DateTimeOffset GeneratedAt, IReadOnlyList<DashboardTileDto> Tiles);

public sealed record GetDashboardQuery : IQuery<Result<DashboardDto>>;

public sealed class GetDashboardHandler(IReadRepository<Group> groups, IReadRepository<GroupAccount> accounts, IReadRepository<AccountMapping> mappings, TimeProvider clock)
    : IQueryHandler<GetDashboardQuery, Result<DashboardDto>>
{
    public async ValueTask<Result<DashboardDto>> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        var found = await groups.ListAsync(new GroupsSpec(false), ct);
        var active = found.Where(g => g.IsActive).ToList();
        var chart = await accounts.CountAsync(ct);
        var mapped = await mappings.CountAsync(ct);
        string N(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new DashboardDto(clock.GetUtcNow(),
        [
            new("groups", "Active groups", "المجموعات النشطة", N(active.Count), "erp-consolidation/groups"),
            new("members", "Member companies", "الشركات الأعضاء", N(active.Sum(g => g.Members.Count)), "erp-consolidation/groups"),
            new("accounts", "Group accounts", "حسابات المجموعة", N(chart), "erp-consolidation/chart"),
            new("mappings", "Mapped company accounts", "حسابات الشركات المربوطة", N(mapped), "erp-consolidation/mapping")
        ]);
    }
}
