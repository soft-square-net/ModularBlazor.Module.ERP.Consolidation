using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.Translation;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

public sealed record MemberAmountDto(string CompanyCode, decimal Amount);

/// <param name="Members">One amount per member column, net (debit positive), in the group currency.</param>
public sealed record TranslationLineDto(string Code, string NameEn, string NameAr, string Type, IReadOnlyList<MemberAmountDto> Members, decimal Total);

public sealed record TranslationMemberDto(string CompanyCode, string Currency);

/// <param name="Kind">closing, average, or currency (the member company is not known yet).</param>
public sealed record MissingRateDto(string From, string To, string Kind, string Period);

public sealed record RateUsedDto(string From, string To, string Kind, string Period, decimal Rate);

/// <param name="Complete">Every needed rate was found and every account with postings is mapped.</param>
/// <param name="UnmappedCount">Member accounts with postings and no mapping; their amounts are not in the lines.</param>
/// <param name="Restricted">Some members are left out because the caller may not read them.</param>
/// <param name="PriorYears">The results of earlier years of the revenue and expense accounts.</param>
/// <param name="Reserve">The translation difference that makes each member add up to nothing.</param>
/// <param name="Rates">The rates the figures were translated at.</param>
public sealed record TranslationDto(
    string Group, string Currency, int Year, int Month, bool Complete, int UnmappedCount, bool Restricted,
    IReadOnlyList<TranslationMemberDto> Members, IReadOnlyList<TranslationLineDto> Lines, TranslationLineDto PriorYears, TranslationLineDto Reserve, IReadOnlyList<MissingRateDto> Missing, IReadOnlyList<RateUsedDto> Rates);

public sealed record GetTranslationQuery(string Group, int Year, int Month) : IQuery<Result<TranslationDto>>;

/// <summary>
/// A group's members translated into the group currency to the end of a month (see <see cref="Translator"/> for the rules). Only members the caller holds <c>groups.read</c> for are in it;
/// the others are left out and <c>Restricted</c> says so. Nothing is stored: it is worked out from the copies each time. The eliminations (G3) build on it.
/// </summary>
public sealed class TranslationReader(
    IReadRepository<Group> groups, IReadRepository<CompanyCopy> companies, IReadRepository<GroupAccount> chart, IReadRepository<AccountMapping> mappings,
    IReadRepository<MemberAccountCopy> memberAccounts, IReadRepository<MemberBalance> balances, IReadRepository<RateCopy> rates, CompanyScopes scopes)
{
    public async Task<Result<TranslationDto>> ReadAsync(GetTranslationQuery query, CancellationToken ct)
    {
        if (query.Year is < 2000 or > 2100 || query.Month is < 1 or > 12) return Result<TranslationDto>.Invalid(new ValidationError("Choose a year from 2000 and a month from 1 to 12."));
        var group = await groups.FirstOrDefaultAsync(new GroupByCodeSpec(Rules.Code(query.Group), false), ct);
        if (group is null) return Result<TranslationDto>.NotFound($"There is no group {query.Group}.");

        var everyone = group.Members.Select(m => m.CompanyCode).Order().ToList();
        var allowed = (await scopes.AllowedAsync(ConsolidationPermissions.GroupsRead, everyone, ct)).Order().ToList();
        var copies = (await companies.ListAsync(new CompaniesByCodesSpec(allowed), ct)).ToDictionary(c => c.Code);
        var currencies = allowed.Select(c => copies.GetValueOrDefault(c)?.BaseCurrency ?? "").Where(c => c.Length > 0).Append(group.Currency).Distinct().ToList();
        var book = new RateBook(await rates.ListAsync(new RatesOfCurrenciesSpec(currencies, RateBook.EndOf(query.Year, query.Month)), ct));

        var chartByCode = (await chart.ListAsync(new GroupAccountsSpec(group.Code), ct)).ToDictionary(a => a.Code);
        var mapped = (await mappings.ListAsync(new MappingsSpec(group.Code, null), ct)).ToDictionary(m => (m.CompanyCode, m.MemberAccount), m => m.GroupAccountCode);
        var headers = (await memberAccounts.ListAsync(new MemberAccountsOfCompaniesSpec(allowed), ct)).Where(a => a.IsGroup).Select(a => (a.CompanyCode, a.Code)).ToHashSet();
        var allBalances = await balances.ListAsync(new MemberBalancesOfCompaniesSpec(allowed), ct);

        var results = new Dictionary<string, MemberTranslation>();
        var missing = new List<MissingRateDto>();
        var usedRates = new List<RateUsedDto>();
        var unmapped = new HashSet<(string, string)>();
        foreach (var company in allowed)
        {
            if (copies.GetValueOrDefault(company) is not { } copy) { missing.Add(new MissingRateDto(company, group.Currency, "currency", "")); continue; }
            var postings = new List<MappedPosting>();
            foreach (var b in allBalances.Where(b => b.CompanyCode == company))
            {
                var key = (company, b.Account);
                if (!mapped.TryGetValue(key, out var groupAccount) || !chartByCode.TryGetValue(groupAccount, out var account))
                {
                    if ((b.Debit != 0m || b.Credit != 0m) && !headers.Contains(key)) unmapped.Add(key);
                    continue;
                }
                postings.Add(new MappedPosting(account.Code, account.Type, b.Year, b.Month, b.Debit, b.Credit));
            }
            var translation = Translator.Translate(copy.BaseCurrency, group.Currency, postings, book, query.Year, query.Month);
            results[company] = translation;
            usedRates.AddRange(translation.Rates.Select(r => new RateUsedDto(r.From, r.To, r.Kind, r.Period, r.Rate)));
            missing.AddRange(translation.Gaps.Select(g => new MissingRateDto(g.From, g.To, g.Kind, g.Period)));
        }

        var columns = results.Keys.Order().ToList();
        TranslationLineDto Line(string code, string nameEn, string nameAr, string type, Func<MemberTranslation, decimal> amount)
        {
            var amounts = columns.Select(c => new MemberAmountDto(c, amount(results[c]))).ToList();
            return new TranslationLineDto(code, nameEn, nameAr, type, amounts, amounts.Sum(a => a.Amount));
        }
        var lines = chartByCode.Values.OrderBy(a => a.Code, StringComparer.Ordinal)
            .Select(a => Line(a.Code, a.NameEn, a.NameAr, a.Type, t => t.Accounts.GetValueOrDefault(a.Code)))
            .Where(l => l.Members.Any(m => m.Amount != 0m)).ToList();
        var distinctMissing = missing.DistinctBy(m => (m.From, m.To, m.Kind, m.Period)).ToList();

        return Result<TranslationDto>.Success(new TranslationDto(
            group.Code, group.Currency, query.Year, query.Month, distinctMissing.Count == 0 && unmapped.Count == 0, unmapped.Count, allowed.Count < everyone.Count,
            [.. columns.Select(c => new TranslationMemberDto(c, copies[c].BaseCurrency))], lines,
            Line("", "Results of earlier years", "نتائج السنوات السابقة", "equity", t => t.PriorYears),
            Line("", "Translation reserve", "احتياطي الترجمة", "equity", t => t.Reserve), distinctMissing,
            [.. usedRates.DistinctBy(r => (r.From, r.To, r.Kind, r.Period)).OrderBy(r => r.From, StringComparer.Ordinal).ThenBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.Period, StringComparer.Ordinal)]));
    }
}

public sealed class GetTranslationHandler(TranslationReader reader) : IQueryHandler<GetTranslationQuery, Result<TranslationDto>>
{
    public async ValueTask<Result<TranslationDto>> Handle(GetTranslationQuery query, CancellationToken ct) => await reader.ReadAsync(query, ct);
}
