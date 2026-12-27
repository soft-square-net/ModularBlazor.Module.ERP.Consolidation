using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class RunsPageTests : ConsolidationTestContext
{
    private IRenderedComponent<Runs> Render()
    {
        var page = Render<Runs>();
        page.WaitForAssertion(() => page.Find("#rp-runs"));
        return page;
    }

    [Fact]
    public void TheRunsAreListedWithTheirStatusAndOnlyTheRightActionsPerRow() => InCulture("en", () =>
    {
        var page = Render();

        page.FindAll("#rp-runs tbody tr").Select(r => r.GetAttribute("data-run")).ShouldBe(["2027-01", "2026-12"]);
        page.Find("#rp-runs tr[data-run='2027-01']").TextContent.ShouldContain("Draft");
        page.FindAll("#rp-runs tr[data-run='2027-01'] .rp-r-final, #rp-runs tr[data-run='2027-01'] .rp-r-delete").Count.ShouldBe(2);
        page.FindAll("#rp-runs tr[data-run='2027-01'] .rp-r-reopen").Count.ShouldBe(0);
        page.Find("#rp-runs tr[data-run='2026-12']").TextContent.ShouldContain("bob");
        page.FindAll("#rp-runs tr[data-run='2026-12'] .rp-r-reopen").Count.ShouldBe(1);
        page.FindAll("#rp-runs tr[data-run='2026-12'] .rp-r-final, #rp-runs tr[data-run='2026-12'] .rp-r-delete").Count.ShouldBe(0);
    });

    [Fact]
    public void OpeningADraftShowsLiveFiguresRatesAndHistory() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-runs tr[data-run='2027-01'] .rp-r-open").Click();

        page.WaitForAssertion(() => page.Find("#rp-figures"));
        page.Find("#rp-frozen").TextContent.ShouldContain("worked out now");
        page.Find("tr[data-line='1000']").TextContent.ShouldContain("50.00");
        page.Find("#rp-rates").TextContent.ShouldContain("0.05");
        page.Find("#rp-differences").ShouldNotBeNull();
        page.Find("#rp-history tr[data-action='created']").TextContent.ShouldContain("ann");
    });

    [Fact]
    public void OpeningAFinalRunWithoutFiguresSaysTheyAreLeftOut() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-runs tr[data-run='2026-12'] .rp-r-open").Click();

        page.WaitForAssertion(() => page.Find("#rp-restricted").ShouldNotBeNull());
        page.Find("#rp-frozen").TextContent.ShouldContain("frozen");
        page.FindAll("#rp-figures").Count.ShouldBe(0);
        page.FindAll("#rp-history tbody tr").Count.ShouldBe(2);
    });

    [Fact]
    public void StartingMakingFinalAndReopeningSendTheirCalls() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-month").Change("2");
        page.Find("#rp-filter").Submit();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("POST", "/api/erp-consolidation/groups/NILE/runs")));
        Api.Bodies["POST /api/erp-consolidation/groups/NILE/runs"].ShouldContain("\"month\":2");

        page.Find("#rp-runs tr[data-run='2027-01'] .rp-r-final").Click();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("POST", "/api/erp-consolidation/groups/NILE/runs/2027/1/finalize")));

        page.Find("#rp-runs tr[data-run='2026-12'] .rp-r-reopen").Click();
        page.WaitForAssertion(() => page.Find("#rp-reopen-form"));
        page.Find("#rp-reason").Change("late entry");
        page.Find("#rp-reopen-form").Submit();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("POST", "/api/erp-consolidation/groups/NILE/runs/2026/12/reopen")));
        Api.Bodies["POST /api/erp-consolidation/groups/NILE/runs/2026/12/reopen"].ShouldContain("late entry");
    });

    [Fact]
    public void InArabicTheStatusesAreTranslated() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-runs tr[data-run='2027-01']").TextContent.ShouldContain("مسودة");
        page.Find("#rp-runs tr[data-run='2026-12']").TextContent.ShouldContain("نهائية");
    });
}
