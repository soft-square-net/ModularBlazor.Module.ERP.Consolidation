using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class TranslationPageTests : ConsolidationTestContext
{
    private IRenderedComponent<Translation> Render()
    {
        var page = Render<Translation>();
        page.WaitForAssertion(() => page.Find("#rp-translation"));
        return page;
    }

    [Fact]
    public void TheTableHasAColumnPerMemberARowPerAccountAndTheTwoBalancingLines() => InCulture("en", () =>
    {
        var page = Render();

        page.FindAll("#rp-translation thead th").Select(h => h.TextContent.Trim()).ShouldBe(["Code", "Name", "BR (USD)", "HQ (EGP)", "Group total (USD)"]);
        page.FindAll("#rp-translation tbody tr").Select(r => r.GetAttribute("data-line")).ShouldBe(["1000", "prior", "reserve"]);
        page.Find("tr[data-line='1000']").TextContent.ShouldContain("250.00");
        page.Find("tr[data-line='reserve']").TextContent.ShouldContain("-5.00");
        Api.Calls.ShouldContain(("GET", $"/api/erp-consolidation/groups/NILE/translation"));
    });

    [Fact]
    public void ItWarnsAboutUnmappedAccountsMissingRatesAndMembersLeftOut() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-unmapped").TextContent.ShouldContain("2 accounts");
        page.Find("#rp-missing li").GetAttribute("data-pair").ShouldBe("EGP/USD average 2027-01");
        page.Find("#rp-missing li").TextContent.ShouldContain("average rate");
        page.Find("#rp-restricted").ShouldNotBeNull();
    });

    [Fact]
    public void InArabicTheTextsAreTranslated() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("tr[data-line='reserve']").TextContent.ShouldContain("احتياطي الترجمة");
        page.Find("#rp-unmapped").TextContent.ShouldContain("حسابات");
    });
}
