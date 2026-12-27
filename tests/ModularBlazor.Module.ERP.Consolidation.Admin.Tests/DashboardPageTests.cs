using ModularBlazor.Module.ERP.Consolidation.Admin.Pages;

namespace ModularBlazor.Module.ERP.Consolidation.Admin.Tests;

public sealed class DashboardPageTests : ConsolidationTestContext
{
    private IRenderedComponent<Dashboard> Render()
    {
        var page = Render<Dashboard>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-consolidation/dashboard")));
        page.WaitForAssertion(() => page.Find("#rp-tiles"));
        return page;
    }

    [Fact]
    public void InEnglishItShowsTheTilesAndNoEmptyState() => InCulture("en", () =>
    {
        var page = Render();

        page.FindAll("[data-tile]").Select(t => t.GetAttribute("data-tile")).ShouldBe(["groups", "members"]);
        page.Find("[data-tile='groups']").TextContent.ShouldContain("Active groups");
        page.Find("[data-tile='members'] h3 + p").TextContent.ShouldBe("2");
        page.Find("#rp-generated").TextContent.ShouldContain("2027-03-15 09:00 UTC");
        page.FindAll("#rp-empty").Count.ShouldBe(0);
    });

    [Fact]
    public void InArabicItShowsTheArabicTitles() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("[data-tile='groups']").TextContent.ShouldContain("المجموعات النشطة");
        page.Markup.ShouldNotContain("Active groups");
    });

    [Fact]
    public void WhenEveryFigureIsZeroItSaysToMakeAGroupFirst() => InCulture("en", () =>
    {
        Api.Answers["/api/erp-consolidation/dashboard"] = """{ "generatedAt": "2027-03-15T09:00:00+00:00", "tiles": [ { "code": "groups", "titleEn": "Active groups", "titleAr": "x", "value": "0", "drillTo": null } ] }""";
        var page = Render();

        page.Find("#rp-empty").TextContent.ShouldContain("No groups yet");
    });

    [Fact]
    public void EveryTextTheScreensAskForHasAnArabicTranslation()
    {
        var resource = typeof(Dashboard).Assembly.GetManifestResourceNames().Where(n => n.EndsWith("ar.json", StringComparison.Ordinal)).ShouldHaveSingleItem();
        var ar = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(typeof(Dashboard).Assembly.GetManifestResourceStream(resource)!)!;
        var en = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(typeof(Dashboard).Assembly.GetManifestResourceStream(resource.Replace("ar.json", "en.json"))!)!;
        var keys = new[] { "Dashboard.razor", "Groups.razor", "Chart.razor", "Mapping.razor" }
            .SelectMany(file => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), "L\\[\"(.*?)\"[\\],]").Select(m => m.Groups[1].Value))
            .Distinct().ToList();

        keys.ShouldNotBeEmpty();
        foreach (var key in keys)
        {
            ar.ShouldContainKey(key);
            en.ShouldContainKey(key);
            ar[key].ShouldNotBe(key);
        }
    }
}
