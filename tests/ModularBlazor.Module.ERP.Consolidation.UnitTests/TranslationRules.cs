using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class TranslationRules
{
    private static RateCopy Rate(string from, string to, string date, decimal rate, bool removed = false, int version = 1) =>
        RateCopy.Create(from, to, DateOnly.Parse(date), rate, removed, version);

    [Fact]
    public void ARateCopyTakesANewerVersionAndIgnoresAnOlderOne()
    {
        var rate = Rate("egp", "usd", "2027-01-10", 0.04m);

        rate.Apply(0.05m, false, 2).ShouldBeTrue();
        rate.Apply(0.09m, false, 1).ShouldBeFalse();
        rate.Apply(0.05m, false, 2).ShouldBeFalse();

        (rate.From, rate.To, rate.Rate).ShouldBe(("EGP", "USD", 0.05m));
    }

    [Fact]
    public void TheClosingRateIsTheLatestOneOnOrBeforeTheDayAndAnInvertedPairIsUsedWhenOnlyTheOtherWayWasEntered()
    {
        var book = new RateBook([Rate("EGP", "USD", "2027-01-10", 0.04m), Rate("EGP", "USD", "2027-01-31", 0.05m), Rate("USD", "EGP", "2027-02-10", 20m), Rate("USD", "EGP", "2027-01-31", 99m)]);

        book.Closing("EGP", "USD", new DateOnly(2027, 1, 9)).ShouldBeNull();
        book.Closing("EGP", "USD", new DateOnly(2027, 1, 30)).ShouldBe(0.04m);
        book.Closing("EGP", "USD", new DateOnly(2027, 1, 31)).ShouldBe(0.05m);   // the direct rate wins over the inverse of a rate of the same day
        book.Closing("EGP", "USD", new DateOnly(2027, 2, 11)).ShouldBe(0.05m);   // 1 / 20 on Feb 10
        book.Closing("USD", "USD", new DateOnly(2000, 1, 1)).ShouldBe(1m);
        book.Closing("EGP", "EUR", new DateOnly(2027, 2, 11)).ShouldBeNull();
    }

    [Fact]
    public void TheAverageRateIsTheMeanOfTheMonthOrTheRateInForceWhenItBegan()
    {
        var book = new RateBook([Rate("EGP", "USD", "2027-01-01", 0.02m), Rate("EGP", "USD", "2027-01-15", 0.04m), Rate("EGP", "USD", "2027-01-20", 0.06m), Rate("EGP", "USD", "2027-03-02", 0.1m), Rate("EGP", "USD", "2027-02-02", 0.1m, removed: true)]);

        book.Average("EGP", "USD", 2027, 1).ShouldBe(0.04m);
        book.Average("EGP", "USD", 2027, 2).ShouldBe(0.06m);                      // none entered (the removed one does not count): the January closing carries on
        book.Average("EGP", "USD", 2027, 3).ShouldBe(0.1m);
        book.Average("EGP", "USD", 2026, 12).ShouldBeNull();
    }

    private static readonly RateBook Rates = new([Rate("EGP", "USD", "2026-12-10", 0.02m), Rate("EGP", "USD", "2027-01-01", 0.02m), Rate("EGP", "USD", "2027-01-15", 0.04m), Rate("EGP", "USD", "2027-02-28", 0.05m)]);

    [Fact]
    public void AssetsAreAtTheClosingRateEquityAtTheRateOfItsMonthResultsAtTheirMonthsAndTheReserveBalancesTheMember()
    {
        MappedPosting[] postings =
        [
            new("1000", "asset", 2027, 1, 1000m, 0m), new("3000", "equity", 2027, 1, 0m, 1000m),
            new("1000", "asset", 2027, 2, 500m, 0m), new("4000", "revenue", 2027, 2, 0m, 500m),
            new("1000", "asset", 2026, 12, 0m, 100m), new("5000", "expense", 2026, 12, 100m, 0m),   // last year's result
            new("1000", "asset", 2027, 3, 9999m, 0m)                                                  // after the period: left out
        ];

        var result = Translator.Translate("EGP", "USD", postings, Rates, 2027, 2);

        result.Accounts["1000"].ShouldBe(70.00m);        // 1400 at 0.05
        result.Accounts["3000"].ShouldBe(-30.00m);       // 1000 at the January average, 0.03
        result.Accounts["4000"].ShouldBe(-25.00m);       // 500 at the February average, 0.05
        result.PriorYears.ShouldBe(2.00m);               // 100 at the December average, 0.02
        result.Reserve.ShouldBe(-17.00m);
        (result.Accounts.Values.Sum() + result.PriorYears + result.Reserve).ShouldBe(0m);
        result.Gaps.ShouldBeEmpty();
        result.Rates.Select(r => $"{r.Kind} {r.Period} {r.Rate}").ShouldBe(["average 2026-12 0.02", "average 2027-01 0.03", "average 2027-02 0.05", "closing 2027-02 0.05"]);
    }

    [Fact]
    public void AMissingRateIsReportedOnceAndItsAmountCountsAsZero()
    {
        MappedPosting[] postings = [new("1000", "asset", 2027, 1, 100m, 0m), new("1010", "asset", 2027, 2, 50m, 0m), new("4000", "revenue", 2027, 1, 0m, 100m), new("4000", "revenue", 2027, 2, 0m, 50m)];

        var result = Translator.Translate("EGP", "EUR", postings, new RateBook([]), 2027, 2);

        result.Accounts.ShouldBeEmpty();
        result.Gaps.Select(g => $"{g.Kind} {g.Period}").ShouldBe(["closing 2027-02", "average 2027-01", "average 2027-02"]);
        result.Gaps.ShouldAllBe(g => g.From == "EGP" && g.To == "EUR");
    }

    [Fact]
    public void AMemberInTheGroupCurrencyNeedsNoRates()
    {
        var result = Translator.Translate("USD", "USD", [new("1000", "asset", 2027, 1, 100m, 0m), new("4000", "revenue", 2027, 1, 0m, 100m)], new RateBook([]), 2027, 1);

        (result.Accounts["1000"], result.Accounts["4000"], result.Reserve, result.Gaps.Count).ShouldBe((100m, -100m, 0m, 0));
    }
}
