using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class MappingPageTests : ConsolidationTestContext
{
    public MappingPageTests()
    {
        Api.Answers["POST /api/erp-consolidation/groups/NILE/mapping"] = """{ "id": 6, "groupCode": "NILE", "companyCode": "BR", "memberAccount": "B-9", "groupAccountCode": "1000" }""";
    }

    private IRenderedComponent<Mapping> Render()
    {
        var page = Render<Mapping>();
        page.WaitForAssertion(() => page.Find("#rp-mappings"));
        return page;
    }

    [Fact]
    public void TheTableShowsTheCompanyAccountAndWhereItReports() => InCulture("en", () =>
    {
        var page = Render();

        var row = page.Find("#rp-mappings tr[data-mapping='5']");
        row.TextContent.ShouldContain("HQ");
        row.TextContent.ShouldContain("A-1");
        row.TextContent.ShouldContain("1000 - Cash");
        page.FindAll("#rp-f-company option").Select(o => o.GetAttribute("value")).ShouldBe(["", "HQ", "BR"]);
    });

    [Fact]
    public void TheFormOffersOnlyActiveGroupAccountsAndSendsTheMapping() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find("#rp-mapping-form"));
        page.FindAll("#rp-m-target option").Select(o => o.GetAttribute("value")).ShouldBe(["", "1000"]);
        page.Find("#rp-m-company").Change("BR");
        page.Find("#rp-m-account").Change("B-9");
        page.Find("#rp-m-target").Change("1000");
        page.Find("#rp-mapping-form").Submit();

        page.WaitForAssertion(() => Api.Bodies.ShouldContainKey("POST /api/erp-consolidation/groups/NILE/mapping"));
        var body = Api.Bodies["POST /api/erp-consolidation/groups/NILE/mapping"];
        body.ShouldContain("\"companyCode\":\"BR\"");
        body.ShouldContain("\"memberAccount\":\"B-9\"");
        body.ShouldContain("\"groupAccount\":\"1000\"");
    });

    [Fact]
    public void FilteringByCompanyAsksForThatCompanyOnly() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-f-company").Change("BR");
        page.Find("#rp-filter").Submit();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/groups/NILE/mapping")));
    });

    [Fact]
    public void DeleteCallsTheApiForThatRow() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-mappings tr[data-mapping='5'] .rp-m-delete").Click();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("DELETE", "/api/erp-consolidation/groups/NILE/mapping/5")));
    });

    [Fact]
    public void TheAccountsCardListsAccountsWithPostingsAndOffersMapOnlyOnPostingAccounts() => InCulture("en", () =>
    {
        var page = Render();

        page.WaitForAssertion(() => page.Find("#rp-accounts"));
        page.FindAll("#rp-accounts tbody tr").Select(r => r.GetAttribute("data-account")).ShouldBe(["BR/1010", "HQ/1000"]);
        page.Find("#rp-accounts tr[data-account='BR/1010']").TextContent.ShouldContain("1,200.50");
        page.FindAll("#rp-accounts tr[data-account='HQ/1000'] button").Count.ShouldBe(0);
        Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/groups/NILE/accounts"));
    });

    [Fact]
    public void MapOnAnAccountOpensTheFormFilledWithItsCompanyAndCode() => InCulture("en", () =>
    {
        var page = Render();

        page.WaitForAssertion(() => page.Find("#rp-accounts"));
        page.Find("#rp-accounts tr[data-account='BR/1010'] .rp-a-map").Click();

        page.WaitForAssertion(() => page.Find("#rp-mapping-form"));
        page.Find("#rp-m-company").GetAttribute("value").ShouldBe("BR");
        page.Find("#rp-m-account").GetAttribute("value").ShouldBe("1010");
    });
}
