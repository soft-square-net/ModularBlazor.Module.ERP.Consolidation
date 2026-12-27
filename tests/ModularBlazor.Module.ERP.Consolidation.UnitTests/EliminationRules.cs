using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.Translation;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class EliminationRules
{
    [Fact]
    public void ARuleKeepsItsTwoAccountsInUpperCaseAndNeedsTwoDifferentOnes()
    {
        var rule = EliminationRule.Create("NILE", "ic-bal", "Intercompany balances", null, "2500", "1500");

        (rule.Code, rule.DebitAccount, rule.CreditAccount, rule.IsActive).ShouldBe(("IC-BAL", "2500", "1500", true));
        Should.Throw<DomainException>(() => EliminationRule.Create("NILE", "X", "X", null, "1500", "1500")).Message.ShouldContain("two different");
        Should.Throw<DomainException>(() => rule.Edit("X", null, "2500", "2500", true)).Message.ShouldContain("two different");
    }

    [Fact]
    public void EditingBumpsTheVersionAndCanSwitchTheRuleOff()
    {
        var rule = EliminationRule.Create("NILE", "R", "Rule", null, "2500", "1500");

        rule.Edit("Rule 2", "قاعدة", "4900", "5900", false);

        (rule.Version, rule.NameEn, rule.DebitAccount, rule.IsActive).ShouldBe((1, "Rule 2", "4900", false));
    }

    private static readonly Dictionary<string, decimal> Balances = new() { ["2500"] = -100m, ["1500"] = 120m, ["4900"] = -300m, ["5900"] = 300m, ["3000"] = -10m };

    [Fact]
    public void TheSmallerSideIsEliminatedAndTheDifferenceIsShownNotForced()
    {
        var (outcomes, entries) = Eliminator.Run([new("BAL", "2500", "1500"), new("TRADE", "4900", "5900")], Balances);

        outcomes.Select(o => (o.Code, o.DebitSide, o.CreditSide, o.Eliminated, o.Difference)).ShouldBe([("BAL", 100m, 120m, 100m, 20m), ("TRADE", 300m, 300m, 300m, 0m)]);
        entries.OrderBy(e => e.Key).Select(e => (e.Key, e.Value)).ShouldBe([("1500", -100m), ("2500", 100m), ("4900", 300m), ("5900", -300m)]);
        entries.Values.Sum().ShouldBe(0m);
    }

    [Fact]
    public void ASecondRuleOnTheSameAccountsNeverEliminatesTheSameMoneyTwice()
    {
        var (outcomes, entries) = Eliminator.Run([new("A", "2500", "1500"), new("B", "2500", "1500")], Balances);

        outcomes.Select(o => o.Eliminated).ShouldBe([100m, 0m]);
        outcomes[1].DebitSide.ShouldBe(0m);
        entries["2500"].ShouldBe(100m);
    }

    [Fact]
    public void NothingIsEliminatedWhenASideHasTheWrongSignOrNoBalance()
    {
        var (outcomes, entries) = Eliminator.Run([new("WRONG", "1500", "2500"), new("NONE", "7000", "7100")], Balances);

        outcomes.Select(o => o.Eliminated).ShouldBe([0m, 0m]);
        outcomes[0].Difference.ShouldBe(20m);         // debit side -120 and credit side -100: the balances sit the wrong way round
        entries.ShouldBeEmpty();
    }
}
