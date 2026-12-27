using Carter;
using ModularBlazor.Module.ERP.Consolidation.Web.Endpoints;

namespace ModularBlazor.Module.ERP.Consolidation.Web;

public sealed class ConsolidationRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Problem details on the module's own groups (module code, unloads with it). One tag keeps one typed client (ConsolidationClient).
        DashboardEndpoints.Map(app.MapGroup("/dashboard").WithTags("Consolidation").AddEndpointFilter<ConsolidationProblemsFilter>());
        ReplayEndpoints.Map(app.MapGroup("/replay").WithTags("Consolidation").AddEndpointFilter<ConsolidationProblemsFilter>());
        GroupEndpoints.Map(app.MapGroup("/groups").WithTags("Consolidation").AddEndpointFilter<ConsolidationProblemsFilter>());
    }
}
