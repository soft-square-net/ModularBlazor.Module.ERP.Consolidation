using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class GroupsPageTests : ConsolidationTestContext
{
    public GroupsPageTests()
    {
        Api.Answers["/api/erp-masterdata/companies"] = """
            [ { "code": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP" }, { "code": "BR", "nameEn": "Branch", "nameAr": "الفرع", "baseCurrency": "USD" } ]
            """;
        Api.Answers["POST /api/erp-consolidation/groups"] = """
            { "id": 2, "code": "EU", "nameEn": "Europe", "nameAr": "Europe", "currency": "EUR", "parentCompany": "HQ", "isActive": true, "version": 0, "members": [ { "companyCode": "HQ", "sharePercent": 100, "isParent": true } ] }
            """;
        Api.Created.Add("/api/erp-consolidation/groups");
        Api.Answers["/api/erp-consolidation/groups/EU"] = Api.Answers["POST /api/erp-consolidation/groups"];
    }

    private IRenderedComponent<Groups> Render()
    {
        var page = Render<Groups>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/groups")));
        return page;
    }

    [Fact]
    public void TheNewGroupFormSendsTheGroupAndItsMembersWithTheirShares() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find("#rp-group-form"));
        page.Find("#rp-g-code").Change("EU");
        page.Find("#rp-g-name-en").Change("Europe");
        page.Find("#rp-g-currency").Change("EUR");
        page.Find(".rp-m-company").Change("HQ");
        page.Find("#rp-m-add").Click();
        page.FindAll(".rp-m-company")[1].Change("BR");
        page.FindAll(".rp-m-share")[1].Change("65");
        page.Find("#rp-g-parent").Change("HQ");
        page.Find("#rp-group-form").Submit();

        page.WaitForAssertion(() => Api.Bodies.ShouldContainKey("POST /api/erp-consolidation/groups"));
        var body = Api.Bodies["POST /api/erp-consolidation/groups"];
        body.ShouldContain("\"code\":\"EU\"");
        body.ShouldContain("\"currency\":\"EUR\"");
        body.ShouldContain("\"parentCompany\":\"HQ\"");
        body.ShouldContain("{\"companyCode\":\"BR\",\"sharePercent\":65}");
    });

    [Fact]
    public void TheMemberRowsCanBeAddedAndRemovedAndTheParentListFollowsThem() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find("#rp-group-form"));
        page.FindAll(".rp-m-company").Count.ShouldBe(1);
        page.Find("#rp-m-add").Click();
        page.FindAll(".rp-m-company").Count.ShouldBe(2);
        page.FindAll(".rp-m-remove")[1].Click();
        page.FindAll(".rp-m-company").Count.ShouldBe(1);
        page.FindAll("#rp-g-parent option").Select(o => o.GetAttribute("value")).ShouldBe([""]);
    });

    [Fact]
    public void TheCompanyPickerOfAMemberListsTheCompaniesOfMasterData() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find(".rp-m-company"));

        page.FindAll(".rp-m-company option").Select(o => o.GetAttribute("value")).ShouldBe(["", "HQ", "BR"]);
    });
}
