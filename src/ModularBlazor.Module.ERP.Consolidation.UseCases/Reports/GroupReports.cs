using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Reports;

/// <param name="Kind">member (a company's own figures translated), eliminations, or group.</param>
public sealed record ReportColumnDto(string Key, string Kind, string? Currency);

/// <param name="Amounts">One amount per column, in the order of the report's columns.</param>
public sealed record ReportRowDto(string Code, string NameEn, string NameAr, IReadOnlyList<decimal> Amounts, bool IsTotal);

public sealed record ReportSectionDto(string TitleEn, string TitleAr, IReadOnlyList<ReportRowDto> Rows);

/// <param name="Basis">final (a final run's frozen figures) or live (worked out now).</param>
/// <param name="Complete">The translation under it is complete (all rates found, all accounts mapped).</param>
/// <param name="Restricted">Some members are left out because the caller may not read them.</param>
public sealed record GroupReportDto(
    string Kind, string Group, string Currency, int Year, int Month, string Basis, bool Complete, bool Restricted, IReadOnlyList<ReportColumnDto> Columns, IReadOnlyList<ReportSectionDto> Sections);

/// <summary>
/// The group reports from a run's figures: the group trial balance, the balance sheet and the income statement, each with a column per member company (translated), one for the eliminations
/// and one for the group. Pure, so it is tested without a database. Trial balance rows are net with debits positive; the balance sheet and income statement show every account on its own side
/// (assets and expenses debit, liabilities, equity and revenue credit) so each reads as a positive figure.
/// </summary>
public static class GroupReports
{
    public const string TrialBalance = "trial-balance";
    public const string BalanceSheet = "balance-sheet";
    public const string IncomeStatement = "income-statement";

    public static IReadOnlyList<string> Kinds { get; } = [TrialBalance, BalanceSheet, IncomeStatement];

    private sealed record Line(string Code, string NameEn, string NameAr, string Type, decimal[] Amounts);

    public static GroupReportDto Build(string kind, RunFigures f, string basis)
    {
        var t = f.Translation;
        var columns = new List<ReportColumnDto>([.. t.Members.Select(m => new ReportColumnDto(m.CompanyCode, "member", m.Currency)), new("ELIM", "eliminations", t.Currency), new("GROUP", "group", t.Currency)]);
        var lines = Lines(f);
        var sections = kind switch
        {
            TrialBalance => TrialBalanceSections(lines, columns.Count),
            BalanceSheet => BalanceSheetSections(lines, columns.Count),
            IncomeStatement => IncomeStatementSections(lines, columns.Count),
            _ => throw new ArgumentException("Unknown report " + kind)
        };
        return new GroupReportDto(kind, t.Group, t.Currency, t.Year, t.Month, basis, t.Complete, t.Restricted, columns, sections);
    }

    /// <summary>The group's revenue, expenses and profit (year to date, after eliminations), for the Reporting tile.</summary>
    public static (decimal Revenue, decimal Expenses, decimal Profit) Result(RunFigures f)
    {
        var lines = Lines(f);
        var revenue = -lines.Where(l => l.Type == GroupAccountTypes.Revenue).Sum(l => l.Amounts[^1]);
        var expenses = lines.Where(l => l.Type == GroupAccountTypes.Expense).Sum(l => l.Amounts[^1]);
        return (revenue, expenses, revenue - expenses);
    }

    /// <summary>Every account with its net amount per column: the members, the eliminations and the group (their sum). The two balancing lines come last.</summary>
    private static List<Line> Lines(RunFigures f)
    {
        var t = f.Translation;
        var members = t.Members.Select(m => m.CompanyCode).ToList();
        var width = members.Count + 2;
        var entries = f.Eliminations.Entries.ToDictionary(e => e.Account, StringComparer.Ordinal);

        Line Make(string code, string nameEn, string nameAr, string type, TranslationLineDto? source, decimal elimination)
        {
            var amounts = new decimal[width];
            for (var i = 0; i < members.Count; i++) amounts[i] = source?.Members.FirstOrDefault(m => m.CompanyCode == members[i])?.Amount ?? 0m;
            amounts[members.Count] = elimination;
            amounts[^1] = amounts.Take(members.Count + 1).Sum();
            return new Line(code, nameEn, nameAr, type, amounts);
        }

        var lines = t.Lines.Select(l => Make(l.Code, l.NameEn, l.NameAr, l.Type, l, entries.GetValueOrDefault(l.Code)?.Amount ?? 0m)).ToList();
        lines.AddRange(entries.Values.Where(e => lines.All(l => l.Code != e.Account)).Select(e => Make(e.Account, e.NameEn, e.NameAr, e.Type, null, e.Amount)));
        lines = [.. lines.OrderBy(l => l.Code, StringComparer.Ordinal)];
        lines.Add(Make("PRIOR", t.PriorYears.NameEn, t.PriorYears.NameAr, GroupAccountTypes.Equity, t.PriorYears, 0m));
        lines.Add(Make("RESERVE", t.Reserve.NameEn, t.Reserve.NameAr, GroupAccountTypes.Equity, t.Reserve, 0m));
        return lines;
    }

    private static ReportRowDto Row(Line l, int sign) => new(l.Code, l.NameEn, l.NameAr, [.. l.Amounts.Select(a => a * sign)], false);

    private static ReportRowDto Total(string en, string ar, IEnumerable<decimal[]> rows, int width, int sign = 1)
    {
        var sums = new decimal[width];
        foreach (var row in rows) for (var i = 0; i < width; i++) sums[i] += row[i] * sign;
        return new ReportRowDto("", en, ar, sums, true);
    }

    private static List<ReportSectionDto> TrialBalanceSections(List<Line> lines, int width) =>
        [new("Accounts", "الحسابات", [.. lines.Select(l => Row(l, 1)), Total("Total (debit minus credit)", "المجموع (مدين ناقص دائن)", lines.Select(l => l.Amounts), width)])];

    private static List<ReportSectionDto> BalanceSheetSections(List<Line> lines, int width)
    {
        var assets = lines.Where(l => l.Type == GroupAccountTypes.Asset).ToList();
        var liabilities = lines.Where(l => l.Type == GroupAccountTypes.Liability).ToList();
        var equity = lines.Where(l => l.Type == GroupAccountTypes.Equity).ToList();
        var results = lines.Where(l => l.Type is GroupAccountTypes.Revenue or GroupAccountTypes.Expense).Select(l => l.Amounts).ToList();
        var profit = new decimal[width];
        foreach (var r in results) for (var i = 0; i < width; i++) profit[i] -= r[i];
        var profitRow = new ReportRowDto("RESULT", "Result of the year", "نتيجة السنة", profit, false);
        var liabilityTotal = Total("Total liabilities", "إجمالي الخصوم", liabilities.Select(l => l.Amounts), width, -1);
        var equityTotal = Total("Total equity", "إجمالي حقوق الملكية", equity.Select(l => l.Amounts).Append(profit.Select(p => -p).ToArray()), width, -1);
        return
        [
            new("Assets", "الأصول", [.. assets.Select(l => Row(l, 1)), Total("Total assets", "إجمالي الأصول", assets.Select(l => l.Amounts), width)]),
            new("Liabilities", "الخصوم", [.. liabilities.Select(l => Row(l, -1)), liabilityTotal]),
            new("Equity", "حقوق الملكية", [.. equity.Select(l => Row(l, -1)), profitRow, equityTotal]),
            new("Check", "مطابقة", [new ReportRowDto("", "Total liabilities and equity", "إجمالي الخصوم وحقوق الملكية", Add(liabilityTotal.Amounts, equityTotal.Amounts), true)])
        ];
    }

    private static decimal[] Add(IReadOnlyList<decimal> a, IReadOnlyList<decimal> b) => [.. a.Select((x, i) => x + b[i])];

    private static List<ReportSectionDto> IncomeStatementSections(List<Line> lines, int width)
    {
        var revenue = lines.Where(l => l.Type == GroupAccountTypes.Revenue).ToList();
        var expenses = lines.Where(l => l.Type == GroupAccountTypes.Expense).ToList();
        var totalRevenue = Total("Total revenue", "إجمالي الإيرادات", revenue.Select(l => l.Amounts), width, -1);
        var totalExpenses = Total("Total expenses", "إجمالي المصروفات", expenses.Select(l => l.Amounts), width);
        var profit = totalRevenue.Amounts.Select((a, i) => a - totalExpenses.Amounts[i]).ToArray();
        return
        [
            new("Revenue", "الإيرادات", [.. revenue.Select(l => Row(l, -1)), totalRevenue]),
            new("Expenses", "المصروفات", [.. expenses.Select(l => Row(l, 1)), totalExpenses]),
            new("Result", "النتيجة", [new ReportRowDto("", "Profit for the period (year to date)", "ربح الفترة (منذ بداية السنة)", profit, true)])
        ];
    }
}
