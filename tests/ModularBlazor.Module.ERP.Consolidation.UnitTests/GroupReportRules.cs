using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Reports;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class GroupReportRules
{
    private static TranslationLineDto Line(string code, string type, decimal hq, decimal br, string? nameEn = null) =>
        new(code, nameEn ?? "Account " + code, "حساب " + code, type, [new("HQ", hq), new("BR", br)], hq + br);

    /// <summary>HQ: cash 130, capital -100, revenue -30. BR: cash 50, capital -20, revenue -40, purchases 10. The two sell to each other for 10: Dr revenue 10, Cr purchases 10.</summary>
    private static RunFigures Figures() => new(
        new TranslationDto("NILE", "USD", 2027, 1, true, 0, false, [new("HQ", "USD"), new("BR", "USD")],
            [Line("1000", "asset", 130m, 50m), Line("3000", "equity", -100m, -20m), Line("4000", "revenue", -30m, -40m), Line("5000", "expense", 0m, 10m)],
            Line("", "equity", 0m, 0m), Line("", "equity", 0m, 0m), [], []),
        new EliminationsDto("NILE", "USD", 2027, 1, true, false, [], [new("4000", "Account 4000", "حساب 4000", 10m, "revenue"), new("5000", "Account 5000", "حساب 5000", -10m, "expense")]),
        [], []);

    [Fact]
    public void TheTrialBalanceHasAColumnPerMemberTheEliminationsAndTheGroupAndAddsUpToNothing()
    {
        var report = GroupReports.Build(GroupReports.TrialBalance, Figures(), "live");

        report.Columns.Select(c => (c.Key, c.Kind)).ShouldBe([("HQ", "member"), ("BR", "member"), ("ELIM", "eliminations"), ("GROUP", "group")]);
        var rows = report.Sections.Single().Rows;
        rows.Select(r => r.Code).ShouldBe(["1000", "3000", "4000", "5000", "PRIOR", "RESERVE", ""]);
        rows.Single(r => r.Code == "4000").Amounts.ShouldBe([-30m, -40m, 10m, -60m]);
        rows.Single(r => r.Code == "5000").Amounts.ShouldBe([0m, 10m, -10m, 0m]);
        rows[^1].IsTotal.ShouldBeTrue();
        rows[^1].Amounts.ShouldAllBe(a => a == 0m);
    }

    [Fact]
    public void TheIncomeStatementShowsEachAccountOnItsOwnSideAndTheProfitAfterEliminations()
    {
        var report = GroupReports.Build(GroupReports.IncomeStatement, Figures(), "final");

        report.Basis.ShouldBe("final");
        report.Sections.Select(s => s.TitleEn).ShouldBe(["Revenue", "Expenses", "Result"]);
        report.Sections[0].Rows.Single(r => r.Code == "4000").Amounts.ShouldBe([30m, 40m, -10m, 60m]);
        report.Sections[0].Rows[^1].Amounts.ShouldBe([30m, 40m, -10m, 60m]);
        report.Sections[1].Rows[^1].Amounts.ShouldBe([0m, 10m, -10m, 0m]);
        report.Sections[2].Rows.Single().Amounts.ShouldBe([30m, 30m, 0m, 60m]);
    }

    [Fact]
    public void TheBalanceSheetBalancesWithTheResultOfTheYearInEquity()
    {
        var report = GroupReports.Build(GroupReports.BalanceSheet, Figures(), "live");

        var assets = report.Sections.Single(s => s.TitleEn == "Assets").Rows[^1].Amounts;
        var equity = report.Sections.Single(s => s.TitleEn == "Equity").Rows;
        equity.Single(r => r.Code == "RESULT").Amounts.ShouldBe([30m, 30m, 0m, 60m]);
        equity[^1].Amounts.ShouldBe([130m, 50m, 0m, 180m]);   // capital plus the result of the year
        assets.ShouldBe([130m, 50m, 0m, 180m]);
        var liabilitiesAndEquity = report.Sections.Single(s => s.TitleEn == "Check").Rows.Single().Amounts;
        liabilitiesAndEquity.ShouldBe([130m, 50m, 0m, 180m]);
    }

    [Fact]
    public void TheResultForTheTileIsTheGroupsRevenueExpensesAndProfit()
    {
        var (revenue, expenses, profit) = GroupReports.Result(Figures());

        (revenue, expenses, profit).ShouldBe((60m, 0m, 60m));
    }

    [Fact]
    public void TheWorkbookIsAZipWithTheReportInEnglishOrArabic()
    {
        var report = GroupReports.Build(GroupReports.IncomeStatement, Figures(), "live");

        var english = ExportGroupReportHandler.Sheets(report, false).Single();
        var arabic = ExportGroupReportHandler.Sheets(report, true).Single();

        english.Name.ShouldBe("Group income statement");
        english.Rows[4].Cells.Select(c => c?.ToString()).ShouldBe(["Code", "Account", "HQ (USD)", "BR (USD)", "Eliminations", "Group"]);
        arabic.Rows[4].Cells.Select(c => c?.ToString()).ShouldBe(["الرمز", "الحساب", "HQ (USD)", "BR (USD)", "الاستبعادات", "المجموعة"]);
        WorkbookWriter.Write([english], false).Take(2).ShouldBe([(byte)'P', (byte)'K']);
        WorkbookWriter.Write([arabic], true).Length.ShouldBeGreaterThan(500);
    }
}
