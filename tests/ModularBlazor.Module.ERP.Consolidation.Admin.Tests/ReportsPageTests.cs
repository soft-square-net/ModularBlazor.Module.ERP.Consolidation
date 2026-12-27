using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class ReportsPageTests : ConsolidationTestContext
{
    private IRenderedComponent<Reports> Render()
    {
        var page = Render<Reports>();
        page.WaitForAssertion(() => page.Find("#rp-report"));
        return page;
    }

    [Fact]
    public void TheReportHasAColumnPerMemberTheEliminationsAndTheGroupAndMarksTheTotal() => InCulture("en", () =>
    {
        var page = Render();

        page.FindAll("#rp-report thead th").Select(h => h.TextContent.Trim()).ShouldBe(["Code", "Account", "HQ (EGP)", "Eliminations", "Group (USD)"]);
        page.Find("tr[data-row='1000']").TextContent.ShouldContain("50.00");
        page.Find("tr.rp-total").TextContent.ShouldContain("Total (debit minus credit)");
        page.Find("#rp-basis").TextContent.ShouldContain("frozen");
        Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/groups/NILE/reports/trial-balance"));
    });

    [Fact]
    public void ExportOffersTheWorkbookAsADownloadLink() => InCulture("en", () =>
    {
        var page = Render();

        page.Find(".rp-export-button").Click();

        page.WaitForAssertion(() => page.Find("a.rp-download").GetAttribute("download").ShouldBe("group-trial-balance-NILE-202701.xlsx"));
        page.Find("a.rp-download").GetAttribute("href")!.ShouldContain("base64,UEsDBA==");
        Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/groups/NILE/reports/trial-balance/export"));
    });

    [Fact]
    public void InArabicTheColumnsAndTheBasisAreTranslated() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-report thead").TextContent.ShouldContain("الاستبعادات");
        page.Find("#rp-basis").TextContent.ShouldContain("مجمّدة");
        page.Find("tr.rp-total").TextContent.ShouldContain("المجموع");
    });
}
