using System.Reflection;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data;

/// <summary>
/// The module's tenant data: schema "erp_consolidation" in each tenant's database (table prefix on engines without schemas). The platform's
/// <see cref="TenantDbContext"/> adds the tenant filter on every <c>ITenantOwned</c> entity, stamps the tenant on save and dispatches domain events.
/// The mappings are the <c>IEntityTypeConfiguration</c> classes in <c>Data/Config</c>; the migrations, one set per engine, are in <c>Data/Migrations/&lt;Provider&gt;</c>.
/// The module publishes no events; the integration tables are here for the inbox the host delivers subscribed events to.
/// </summary>
public sealed class ConsolidationDbContext(DbContextOptions<ConsolidationDbContext> options, ITenantContext tenant) : TenantDbContext(options, tenant)
{
    protected override string Schema => "erp_consolidation";

    protected override bool UsesIntegrationEvents => true;

    public DbSet<CompanyCopy> Companies => Set<CompanyCopy>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupAccount> GroupAccounts => Set<GroupAccount>();
    public DbSet<AccountMapping> AccountMappings => Set<AccountMapping>();
    public DbSet<MemberAccountCopy> MemberAccounts => Set<MemberAccountCopy>();
    public DbSet<MemberBalance> MemberBalances => Set<MemberBalance>();
    public DbSet<JournalMark> JournalMarks => Set<JournalMark>();
    public DbSet<RateCopy> Rates => Set<RateCopy>();
    public DbSet<EliminationRule> EliminationRules => Set<EliminationRule>();
    public DbSet<ConsolidationRun> Runs => Set<ConsolidationRun>();

    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
}
