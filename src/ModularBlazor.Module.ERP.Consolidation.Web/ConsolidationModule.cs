using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using ModularBlazor.Module.ERP.Consolidation.Web.Configurations;

namespace ModularBlazor.Module.ERP.Consolidation.Web;

public sealed class ConsolidationModule : IRuntimeModule
{
    public ModuleManifest Manifest { get; } = new("erp-consolidation", "Consolidation", "0.4.0", "erp-consolidation")
    {
        Description = "ERP group consolidation: groups of companies with their ownership shares, the group chart of accounts and the mapping of member companies' accounts to it. G1: also the members' accounts and monthly postings, read from Finance's events. G2: translation into the group currency from MasterData's rates. G3: intercompany elimination rules and the eliminations they make.",
        DefaultSettings = new Dictionary<string, string?> { ["Consolidation:ApiBaseUrl"] = "" },
        Permissions = ConsolidationPermissions.All,
        Subscriptions = ConsolidationEvents.Subscriptions
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
