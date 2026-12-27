using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class ChartPageTests : ConsolidationTestContext
{
    public ChartPageTests()
    {
        Api.Answers["POST /api/erp-consolidation/groups/NILE/chart"] = """{ "id": 3, "groupCode": "NILE", "code": "2000", "nameEn": "Loans", "nameAr": "Loans", "type": "liability", "isActive": true, "mappedAccounts": 0, "version": 0 }""";
        Api.Created.Add("/api/erp-consolidation/groups/NILE/chart");
        Api.Answers["PUT /api/erp-consolidation/groups/NILE/chart/4000"] = Api.Answers["POST /api/erp-consolidation/groups/NILE/chart"];
    }

    private IRenderedComponent<Chart> Render()
    {
        var page = Render<Chart>();
        page.WaitForAssertion(() => page.Find("#rp-chart"));
        return page;
    }

    [Fact]
    public void TheTableShowsEachAccountWithItsTypeMappedCountAndStatus() => InCulture("en", () =>
    {
        var page = Render();

        page.FindAll("#rp-chart tbody tr").Select(r => r.GetAttribute("data-account")).ShouldBe(["1000", "4000"]);
        page.Find("#rp-chart tr[data-account='1000']").TextContent.ShouldContain("Asset");
        page.Find("#rp-chart tr[data-account='1000']").TextContent.ShouldContain("2");
        page.Find("#rp-chart tr[data-account='4000']").TextContent.ShouldContain("Switched off");
        page.FindAll("#rp-group option").Select(o => o.GetAttribute("value")).ShouldBe(["NILE"]);
    });

    [Fact]
    public void TheNewAccountFormSendsTheCodeNamesAndType() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find("#rp-account-form"));
        page.Find("#rp-a-code").Change("2000");
        page.Find("#rp-a-name-en").Change("Loans");
        page.Find("#rp-a-type").Change("liability");
        page.Find("#rp-account-form").Submit();

        page.WaitForAssertion(() => Api.Bodies.ShouldContainKey("POST /api/erp-consolidation/groups/NILE/chart"));
        var body = Api.Bodies["POST /api/erp-consolidation/groups/NILE/chart"];
        body.ShouldContain("\"code\":\"2000\"");
        body.ShouldContain("\"nameEn\":\"Loans\"");
        body.ShouldContain("\"type\":\"liability\"");
    });

    [Fact]
    public void EditingSendsTheVersionAndKeepsTheCodeFixed() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-chart tr[data-account='4000'] .rp-a-edit").Click();
        page.WaitForAssertion(() => page.Find("#rp-account-form"));
        page.Find("#rp-a-code").HasAttribute("disabled").ShouldBeTrue();
        page.Find("#rp-a-active").Change(true);
        page.Find("#rp-account-form").Submit();

        page.WaitForAssertion(() => Api.Bodies.ShouldContainKey("PUT /api/erp-consolidation/groups/NILE/chart/4000"));
        var body = Api.Bodies["PUT /api/erp-consolidation/groups/NILE/chart/4000"];
        body.ShouldContain("\"version\":3");
        body.ShouldContain("\"isActive\":true");
    });

    [Fact]
    public void DeleteCallsTheApiForThatAccount() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-chart tr[data-account='4000'] .rp-a-delete").Click();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("DELETE", "/api/erp-consolidation/groups/NILE/chart/4000")));
    });
}
