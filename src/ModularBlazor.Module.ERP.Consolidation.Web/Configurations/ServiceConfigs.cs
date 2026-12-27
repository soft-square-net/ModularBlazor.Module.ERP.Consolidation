using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Consolidation.Infrastructure;
using ModularBlazor.Module.ERP.Consolidation.UseCases;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Balances;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Reports;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.Web.Configurations;

public static class ServiceConfigs
{
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<ConsolidationOptions>(settings.GetSection("Consolidation"));
        services.AddInfrastructureServices();
        services.AddScoped<CompanyDirectory>();
        services.AddScoped<CompanyScopes>();
        services.AddScoped<TranslationReader>();
        services.AddScoped<EliminationReader>();
        services.AddScoped<ReportSourceReader>();
        services.TryAddSingleton(TimeProvider.System);

        // Integration event handlers, by pattern; the same patterns are the manifest's Subscriptions.
        services.AddIntegrationHandler<CompanyChangedHandler>(ConsolidationEvents.CompanyChanged);
        services.AddIntegrationHandler<AccountChangedHandler>(ConsolidationEvents.AccountChanged);
        services.AddIntegrationHandler<JournalPostedHandler>(ConsolidationEvents.JournalPosted);

        services.AddIntegrationHandler<ExchangeRateChangedHandler>(ConsolidationEvents.ExchangeRateChanged);

        services.AddMediatorSourceGen();
        return services;
    }
}
