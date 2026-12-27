using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class EliminationsPageTests : ConsolidationTestContext
{
    private IRenderedComponent<Eliminations> Render()
    {
        var page = Render<Eliminations>();
        page.WaitForAssertion(() => page.Find("#rp-outcomes"));
        return page;
    }

    [Fact]
    public void TheRulesTheOutcomesAndTheEntriesAreShownWithTheDifferenceMarked() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-rules tr[data-rule='BAL']").TextContent.ShouldContain("Balances");
        var outcome = page.Find("#rp-outcomes tr[data-outcome='BAL']");
        outcome.ClassList.ShouldContain("rp-difference");
        outcome.TextContent.ShouldContain("20.00");
        page.FindAll("#rp-entries tbody tr").Select(r => r.GetAttribute("data-entry")).ShouldBe(["1500", "2500"]);
        page.Find("#rp-entries tr[data-entry='1500'] td:nth-child(4)").TextContent.ShouldContain("100.00");   // credit column
        page.Find("#rp-entries tr[data-entry='2500'] td:nth-child(3)").TextContent.ShouldContain("100.00");   // debit column
    });

    [Fact]
    public void ANewRuleIsSentWithItsTwoAccounts() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-new").Click();
        page.WaitForAssertion(() => page.Find("#rp-rule-form"));
        page.Find("#rp-r-code").Change("trade");
        page.Find("#rp-r-debit").Change("2500");
        page.Find("#rp-r-credit").Change("1500");
        page.Find("#rp-rule-form").Submit();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("POST", "/api/erp-consolidation/groups/NILE/eliminations")));
        Api.Bodies["POST /api/erp-consolidation/groups/NILE/eliminations"].ShouldContain("\"debitAccount\":\"2500\"");
    });

    [Fact]
    public void InArabicTheTextsAreTranslated() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-result-card").TextContent.ShouldContain("استبعادات");
        page.Find("#rp-outcomes thead").TextContent.ShouldContain("الفرق");
    });
}
