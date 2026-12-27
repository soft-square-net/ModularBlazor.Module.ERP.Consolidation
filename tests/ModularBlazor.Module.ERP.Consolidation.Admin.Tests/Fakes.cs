using System.Net;
using System.Text;
using Microsoft.Extensions.Localization;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using soft.square.net.ModularBlazor.Abstractions.Shell;
using soft.square.net.Share.All.Localization;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

/// <summary>What every component test registers: the module's texts through the platform's own localizer, a fake API.</summary>
public abstract class ConsolidationTestContext : BunitContext
{
    protected FakeApi Api { get; } = new();

    protected ConsolidationTestContext()
    {
        // The host's localizer: each assembly's embedded i18n/{culture}.json, keys are the English texts.
        Services.AddSingleton<IStringLocalizerFactory>(new EmbeddedJsonStringLocalizerFactory());
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(Api) { BaseAddress = new Uri("http://localhost/") });
        Services.AddSingleton(factory);
        Services.AddScoped<MudTailRuntime>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<PageHeader>();
    }

    /// <summary>Runs <paramref name="test"/> with the UI in <paramref name="culture"/>, as a user who chose that language.</summary>
    protected static void InCulture(string culture, Action test)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            test();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}

/// <summary>The module's API, answered from memory; every call is recorded.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    public List<(string Method, string Path)> Calls { get; } = [];

    /// <summary>The paths a POST creates something at: answered 201, as the API does.</summary>
    public HashSet<string> Created { get; } = [];

    /// <summary>The body of each call that had one, by "METHOD path".</summary>
    public Dictionary<string, string> Bodies { get; } = [];

    public Dictionary<string, string> Answers { get; } = new()
    {
        ["/api/erp-masterdata/companies"] = """
            [ { "code": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP" } ]
            """,
        ["/api/erp-consolidation/dashboard"] = """
            { "generatedAt": "2027-03-15T09:00:00+00:00", "tiles": [
              { "code": "groups", "titleEn": "Active groups", "titleAr": "المجموعات النشطة", "value": "1", "drillTo": "erp-consolidation/groups" },
              { "code": "members", "titleEn": "Member companies", "titleAr": "الشركات الأعضاء", "value": "2", "drillTo": "erp-consolidation/groups" } ] }
            """,
        ["/api/erp-consolidation/groups"] = """
            [ { "id": 1, "code": "NILE", "nameEn": "Nile Group", "nameAr": "مجموعة النيل", "currency": "EGP", "parentCompany": "HQ", "isActive": true, "version": 0,
                "members": [ { "companyCode": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP", "sharePercent": 100, "isParent": true },
                             { "companyCode": "BR", "nameEn": "Branch", "nameAr": "الفرع", "baseCurrency": "USD", "sharePercent": 70, "isParent": false } ] } ]
            """,
        ["/api/erp-consolidation/groups/NILE/chart"] = """
            [ { "id": 1, "groupCode": "NILE", "code": "1000", "nameEn": "Cash", "nameAr": "النقدية", "type": "asset", "isActive": true, "mappedAccounts": 2, "version": 0 },
              { "id": 2, "groupCode": "NILE", "code": "4000", "nameEn": "Sales", "nameAr": "المبيعات", "type": "revenue", "isActive": false, "mappedAccounts": 0, "version": 3 } ]
            """,
        ["/api/erp-consolidation/groups/NILE/accounts"] = """
            [ { "companyCode": "BR", "code": "1010", "nameEn": "Bank", "nameAr": "البنك", "type": "Asset", "isGroup": false, "isActive": true, "debit": 1200.5, "credit": 200, "groupAccount": null },
              { "companyCode": "HQ", "code": "1000", "nameEn": "Assets", "nameAr": "الأصول", "type": "Asset", "isGroup": true, "isActive": true, "debit": 0, "credit": 0, "groupAccount": null } ]
            """,
        ["/api/erp-consolidation/groups/NILE/translation"] = """
            { "group": "NILE", "currency": "USD", "year": 2027, "month": 1, "complete": false, "unmappedCount": 2, "restricted": true,
              "members": [ { "companyCode": "BR", "currency": "USD" }, { "companyCode": "HQ", "currency": "EGP" } ],
              "lines": [ { "code": "1000", "nameEn": "Cash", "nameAr": "نقد", "type": "asset", "members": [ { "companyCode": "BR", "amount": 200 }, { "companyCode": "HQ", "amount": 50 } ], "total": 250 } ],
              "priorYears": { "code": "", "nameEn": "Results of earlier years", "nameAr": "نتائج السنوات السابقة", "type": "equity", "members": [ { "companyCode": "BR", "amount": 0 }, { "companyCode": "HQ", "amount": 0 } ], "total": 0 },
              "reserve": { "code": "", "nameEn": "Translation reserve", "nameAr": "احتياطي الترجمة", "type": "equity", "members": [ { "companyCode": "BR", "amount": 0 }, { "companyCode": "HQ", "amount": -5 } ], "total": -5 },
              "missing": [ { "from": "EGP", "to": "USD", "kind": "average", "period": "2027-01" } ] }
            """,
        ["/api/erp-consolidation/groups/NILE/eliminations"] = """
            [ { "id": 1, "groupCode": "NILE", "code": "BAL", "nameEn": "Balances", "nameAr": "أرصدة", "debitAccount": "2500", "creditAccount": "1500", "isActive": true, "version": 0 } ]
            """,
        ["/api/erp-consolidation/groups/NILE/eliminations/result"] = """
            { "group": "NILE", "currency": "USD", "year": 2027, "month": 1, "complete": true, "restricted": false,
              "rules": [ { "code": "BAL", "nameEn": "Balances", "nameAr": "أرصدة", "debitAccount": "2500", "creditAccount": "1500", "debitSide": 100, "creditSide": 120, "eliminated": 100, "difference": 20 } ],
              "entries": [ { "account": "1500", "nameEn": "IC receivable", "nameAr": "ذمم مدينة", "amount": -100 }, { "account": "2500", "nameEn": "IC payable", "nameAr": "ذمم دائنة", "amount": 100 } ] }
            """,
        ["POST /api/erp-consolidation/groups/NILE/eliminations"] = """{ "id": 2, "groupCode": "NILE", "code": "TRADE", "nameEn": "Trade", "nameAr": "", "debitAccount": "4900", "creditAccount": "5900", "isActive": true, "version": 0 }""",
        ["/api/erp-consolidation/groups/NILE/runs"] = """
            [ { "id": 1, "groupCode": "NILE", "year": 2027, "month": 1, "status": "draft", "finalizedAt": null, "finalizedBy": null, "version": 0 },
              { "id": 2, "groupCode": "NILE", "year": 2026, "month": 12, "status": "final", "finalizedAt": "2027-01-05T09:00:00Z", "finalizedBy": "bob", "version": 1 } ]
            """,
        ["/api/erp-consolidation/groups/NILE/runs/2027/1"] = """
            { "run": { "id": 1, "groupCode": "NILE", "year": 2027, "month": 1, "status": "draft", "finalizedAt": null, "finalizedBy": null, "version": 0 },
              "history": [ { "action": "created", "at": "2027-02-01T09:00:00Z", "by": "ann", "note": null } ], "frozen": false, "restricted": false,
              "figures": { "translation": { "group": "NILE", "currency": "USD", "year": 2027, "month": 1, "complete": true, "unmappedCount": 0, "restricted": false,
                "members": [ { "companyCode": "HQ", "currency": "EGP" } ],
                "lines": [ { "code": "1000", "nameEn": "Cash", "nameAr": "نقد", "type": "asset", "members": [ { "companyCode": "HQ", "amount": 50 } ], "total": 50 } ],
                "priorYears": { "code": "", "nameEn": "Results of earlier years", "nameAr": "نتائج السنوات السابقة", "type": "equity", "members": [ { "companyCode": "HQ", "amount": 0 } ], "total": 0 },
                "reserve": { "code": "", "nameEn": "Translation reserve", "nameAr": "احتياطي الترجمة", "type": "equity", "members": [ { "companyCode": "HQ", "amount": -50 } ], "total": -50 },
                "missing": [], "rates": [ { "from": "EGP", "to": "USD", "kind": "closing", "period": "2027-01", "rate": 0.05 } ] },
              "eliminations": { "group": "NILE", "currency": "USD", "year": 2027, "month": 1, "complete": true, "restricted": false,
                "rules": [ { "code": "BAL", "nameEn": "Balances", "nameAr": "أرصدة", "debitAccount": "2500", "creditAccount": "1500", "debitSide": 100, "creditSide": 120, "eliminated": 100, "difference": 20 } ],
                "entries": [ { "account": "1500", "nameEn": "IC receivable", "nameAr": "ذمم مدينة", "amount": -100 } ] },
              "mapping": [], "rules": [] } }
            """,
        ["/api/erp-consolidation/groups/NILE/runs/2026/12"] = """
            { "run": { "id": 2, "groupCode": "NILE", "year": 2026, "month": 12, "status": "final", "finalizedAt": "2027-01-05T09:00:00Z", "finalizedBy": "bob", "version": 1 },
              "history": [ { "action": "created", "at": "2027-01-01T09:00:00Z", "by": "ann", "note": null }, { "action": "finalized", "at": "2027-01-05T09:00:00Z", "by": "bob", "note": null } ],
              "frozen": true, "restricted": true, "figures": null }
            """,
        ["POST /api/erp-consolidation/groups/NILE/runs"] = """{ "id": 3, "groupCode": "NILE", "year": 2027, "month": 2, "status": "draft", "finalizedAt": null, "finalizedBy": null, "version": 0 }""",
        ["POST /api/erp-consolidation/groups/NILE/runs/2027/1/finalize"] = """{ "id": 1, "groupCode": "NILE", "year": 2027, "month": 1, "status": "final", "finalizedAt": "2027-02-01T09:00:00Z", "finalizedBy": "ann", "version": 1 }""",
        ["POST /api/erp-consolidation/groups/NILE/runs/2026/12/reopen"] = """{ "id": 2, "groupCode": "NILE", "year": 2026, "month": 12, "status": "reopened", "finalizedAt": null, "finalizedBy": null, "version": 2 }""",
        ["/api/erp-consolidation/groups/NILE/reports/trial-balance"] = """
            { "kind": "trial-balance", "group": "NILE", "currency": "USD", "year": 2027, "month": 1, "basis": "final", "complete": true, "restricted": false,
              "columns": [ { "key": "HQ", "kind": "member", "currency": "EGP" }, { "key": "ELIM", "kind": "eliminations", "currency": "USD" }, { "key": "GROUP", "kind": "group", "currency": "USD" } ],
              "sections": [ { "titleEn": "Accounts", "titleAr": "الحسابات", "rows": [
                { "code": "1000", "nameEn": "Cash", "nameAr": "نقد", "amounts": [ 50, 0, 50 ], "isTotal": false },
                { "code": "3000", "nameEn": "Capital", "nameAr": "رأس المال", "amounts": [ -50, 0, -50 ], "isTotal": false },
                { "code": "", "nameEn": "Total (debit minus credit)", "nameAr": "المجموع (مدين ناقص دائن)", "amounts": [ 0, 0, 0 ], "isTotal": true } ] } ] }
            """,
        ["/api/erp-consolidation/groups/NILE/reports/trial-balance/export"] = """{ "fileName": "group-trial-balance-NILE-202701.xlsx", "content": "UEsDBA==" }""",
        ["/api/erp-consolidation/groups/NILE/mapping"] = """
            [ { "id": 5, "groupCode": "NILE", "companyCode": "HQ", "memberAccount": "A-1", "groupAccountCode": "1000", "groupAccountNameEn": "Cash", "groupAccountNameAr": "النقدية" } ]
            """,
    };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath.TrimEnd('/');
        Calls.Add((request.Method.Method, path));
        if (request.Content is { } content) Bodies[$"{request.Method.Method} {path}"] = await content.ReadAsStringAsync(cancellationToken);
        var json = Answers.TryGetValue($"{request.Method.Method} {path}", out var specific) ? specific : Answers.GetValueOrDefault(path);
        return json is not null
            ? new HttpResponseMessage(request.Method == HttpMethod.Post && Created.Contains(path) ? HttpStatusCode.Created : HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }
}
