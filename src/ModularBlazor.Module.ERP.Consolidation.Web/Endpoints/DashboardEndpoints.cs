using ModularBlazor.Module.ERP.Consolidation.UseCases.Dashboard;

namespace ModularBlazor.Module.ERP.Consolidation.Web.Endpoints;

/// <summary>The dashboard of the module (counts of groups, members, accounts and mappings).</summary>
public static class DashboardEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", GetAsync).RequirePermission(ConsolidationPermissions.Read).WithName("Consolidation_GetDashboard");
    }

    private static async Task<Results<Ok<DashboardDto>, ProblemHttpResult>> GetAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetDashboardQuery(), ct)).ToOkResult();
}
