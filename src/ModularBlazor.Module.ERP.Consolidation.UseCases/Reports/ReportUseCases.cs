using System.Text.Json;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Eliminations;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Reports;

public sealed record ExportDto(string FileName, byte[] Content);

/// <summary>The figures a report is made from and where they came from.</summary>
public sealed record ReportSource(RunFigures Figures, string Basis);

/// <summary>
/// Finds the figures of a period: a final run's frozen figures when the period has one and the caller may read every member company, otherwise the figures worked out now from the current
/// copies (limited to the members the caller may read, which the translation says as <c>Restricted</c>).
/// </summary>
public sealed class ReportSourceReader(
    IReadRepository<Group> groups, IReadRepository<ConsolidationRun> runs, TranslationReader translation, EliminationReader eliminations,
    IReadRepository<AccountMapping> mappings, IReadRepository<EliminationRule> rules, CompanyScopes scopes)
{
    public async Task<Result<ReportSource>> ReadAsync(string groupCode, int year, int month, CancellationToken ct)
    {
        var code = Rules.Code(groupCode);
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(code, false), ct);
        if (group is null) return Result<ReportSource>.NotFound($"There is no group {groupCode}.");
        var run = await runs.FirstOrDefaultAsync(new RunByPeriodSpec(code, year, month), ct);
        if (run is { IsFinal: true })
        {
            var members = group.Members.Select(m => m.CompanyCode).ToList();
            if ((await scopes.AllowedAsync(ConsolidationPermissions.GroupsRead, members, ct)).Count == members.Count)
                return new ReportSource(JsonSerializer.Deserialize<RunFigures>(run.Snapshot!, RunDtos.Json)!, "final");
        }
        var translated = await translation.ReadAsync(new GetTranslationQuery(code, year, month), ct);
        if (!translated.IsSuccess) return translated.As<TranslationDto, ReportSource>();
        return new ReportSource(await new RunFiguresBuilder(eliminations, mappings, rules).BuildAsync(translated.Value, ct), "live");
    }
}

public sealed record GetGroupReportQuery(string Group, int Year, int Month, string Kind) : IQuery<Result<GroupReportDto>>;

/// <summary>One of the group reports (trial balance, balance sheet, income statement) for a month.</summary>
public sealed class GetGroupReportHandler(ReportSourceReader source) : IQueryHandler<GetGroupReportQuery, Result<GroupReportDto>>
{
    public async ValueTask<Result<GroupReportDto>> Handle(GetGroupReportQuery query, CancellationToken ct)
    {
        var kind = (query.Kind ?? "").Trim().ToLowerInvariant();
        if (!GroupReports.Kinds.Contains(kind)) return Result<GroupReportDto>.Invalid(new ValidationError($"A report is one of: {string.Join(", ", GroupReports.Kinds)}."));
        if (RunDtos.Validate(query.Year, query.Month) is { } bad) return Result<GroupReportDto>.Invalid(new ValidationError(bad));
        var found = await source.ReadAsync(query.Group, query.Year, query.Month, ct);
        if (!found.IsSuccess) return found.As<ReportSource, GroupReportDto>();
        return GroupReports.Build(kind, found.Value.Figures, found.Value.Basis);
    }
}

public sealed record ExportGroupReportQuery(string Group, int Year, int Month, string Kind, bool Arabic) : IQuery<Result<ExportDto>>;

/// <summary>The same report as an Excel workbook, in English or Arabic (right to left).</summary>
public sealed class ExportGroupReportHandler(GetGroupReportHandler reports) : IQueryHandler<ExportGroupReportQuery, Result<ExportDto>>
{
    public async ValueTask<Result<ExportDto>> Handle(ExportGroupReportQuery query, CancellationToken ct)
    {
        var report = await reports.Handle(new GetGroupReportQuery(query.Group, query.Year, query.Month, query.Kind), ct);
        if (!report.IsSuccess) return report.As<GroupReportDto, ExportDto>();
        var r = report.Value;
        return new ExportDto($"group-{r.Kind}-{r.Group}-{r.Year}{r.Month:00}.xlsx", WorkbookWriter.Write(Sheets(r, query.Arabic), query.Arabic));
    }

    public static IReadOnlyList<Sheet> Sheets(GroupReportDto r, bool arabic)
    {
        string T(string en, string ar) => arabic ? ar : en;
        var title = r.Kind switch
        {
            GroupReports.TrialBalance => T("Group trial balance", "ميزان مراجعة المجموعة"),
            GroupReports.BalanceSheet => T("Group balance sheet", "الميزانية العمومية للمجموعة"),
            _ => T("Group income statement", "قائمة دخل المجموعة")
        };
        var header = new List<object?> { T("Code", "الرمز"), T("Account", "الحساب") };
        header.AddRange(r.Columns.Select(c => c.Kind switch
        {
            "eliminations" => T("Eliminations", "الاستبعادات"),
            "group" => T("Group", "المجموعة"),
            _ => $"{c.Key} ({c.Currency})"
        }));
        var rows = new List<SheetRow>
        {
            new([title], true),
            new([T("Group", "المجموعة"), r.Group, T("Currency", "العملة"), r.Currency, T("Period", "الفترة"), $"{r.Year}-{r.Month:00}",
                 T("Basis", "الأساس"), r.Basis == "final" ? T("Final run (frozen)", "تشغيلة نهائية (مجمّدة)") : T("Worked out now", "محسوب الآن")]),
            new([T(r.Complete ? "Complete" : "Not complete: missing rates or unmapped accounts", r.Complete ? "مكتمل" : "غير مكتمل: أسعار ناقصة أو حسابات غير مربوطة")]),
            new([]),
            new([.. header], true)
        };
        foreach (var section in r.Sections)
        {
            rows.Add(new([T(section.TitleEn, section.TitleAr)], true));
            foreach (var row in section.Rows)
                rows.Add(new([row.Code, T(row.NameEn, row.NameAr), .. row.Amounts.Cast<object?>()], row.IsTotal));
        }
        return [new Sheet(title, rows)];
    }
}
