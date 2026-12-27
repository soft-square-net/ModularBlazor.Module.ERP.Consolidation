using soft.square.net.ModularBlazor.Abstractions;
using soft.square.net.ModularBlazor.Abstractions.Shell;

// Default settings of this client module: read by the WebApi's client-modules core module when the file is uploaded.
// Open to every signed-in user: what each one may do is decided by the API (erp-consolidation.* permissions in the user's
// tenant), and the page shows its answer.
[assembly: ClientModule(Name = "Consolidation", Layout = "default", RoutePrefixes = new[] { "erp-consolidation" },
    Dependencies = new[] { "ModularBlazor.Module.ERP.Consolidation.Client" }, Styles = new[] { "erp-consolidation.css" })]

// Its group in the main menu. The title is English; i18n/ar.json translates it.
[assembly: MenuGroup("consolidation", "Consolidation", Icon = "chart-bar", Order = 60)]
[assembly: MenuLink("erp-consolidation-dashboard", "Dashboard", "erp-consolidation/dashboard", Parent = "consolidation", Order = 0)]
[assembly: MenuLink("erp-consolidation-groups", "Groups", "erp-consolidation/groups", Parent = "consolidation", Order = 1)]
[assembly: MenuLink("erp-consolidation-chart", "Chart of accounts", "erp-consolidation/chart", Parent = "consolidation", Order = 2)]
[assembly: MenuLink("erp-consolidation-mapping", "Account mapping", "erp-consolidation/mapping", Parent = "consolidation", Order = 3)]
[assembly: MenuLink("erp-consolidation-translation", "Translation", "erp-consolidation/translation", Parent = "consolidation", Order = 4)]
[assembly: MenuLink("erp-consolidation-eliminations", "Eliminations", "erp-consolidation/eliminations", Parent = "consolidation", Order = 5)]
[assembly: MenuLink("erp-consolidation-runs", "Runs", "erp-consolidation/runs", Parent = "consolidation", Order = 6)]
[assembly: MenuLink("erp-consolidation-reports", "Group reports", "erp-consolidation/reports", Parent = "consolidation", Order = 7)]
