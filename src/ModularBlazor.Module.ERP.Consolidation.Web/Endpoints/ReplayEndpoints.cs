using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;

namespace ModularBlazor.Module.ERP.Consolidation.Web.Endpoints;

/// <summary>Sends the run events again for a module that joined later (Reporting).</summary>
public static class ReplayEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapPost("/", ReplayAsync).RequirePermission(ConsolidationPermissions.Replay).WithName("Consolidation_Replay");
    }

    private static async Task<Results<Ok<ReplayDto>, ProblemHttpResult>> ReplayAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ReplayRunsCommand(), ct)).ToOkResult();
}
