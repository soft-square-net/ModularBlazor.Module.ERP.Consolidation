using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class RunRules
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 9, 0, 0, TimeSpan.Zero);

    private static ConsolidationRun Draft() => ConsolidationRun.Create("NILE", 2027, 1, "ann", Now);

    [Fact]
    public void ARunStartsAsADraftWithItsFirstHistoryLineAndNeedsARealPeriod()
    {
        var run = Draft();

        (run.Status, run.Version, run.IsFinal, run.WasFinal, run.Snapshot).ShouldBe(("draft", 0, false, false, null));
        run.History.Select(h => (h.Action, h.By)).ShouldBe([("created", "ann")]);
        Should.Throw<DomainException>(() => ConsolidationRun.Create("NILE", 2027, 13, "ann", Now)).Message.ShouldContain("month");
        Should.Throw<DomainException>(() => ConsolidationRun.Create("NILE", 1999, 1, "ann", Now)).Message.ShouldContain("year");
    }

    [Fact]
    public void MakingItFinalKeepsTheFiguresWhoAndWhenAndAFinalRunCannotBeMadeFinalTwice()
    {
        var run = Draft();

        run.Finalize("{}", "bob", Now.AddDays(1));

        (run.Status, run.Snapshot, run.FinalizedBy, run.FinalizedAt, run.Version, run.WasFinal).ShouldBe(("final", "{}", "bob", Now.AddDays(1), 1, true));
        Should.Throw<DomainException>(() => run.Finalize("{}", "bob", Now)).Message.ShouldContain("already final");
        Should.Throw<DomainException>(() => Draft().Finalize(" ", "bob", Now)).Message.ShouldContain("figures");
    }

    [Fact]
    public void ReopeningNeedsAReasonDropsTheFiguresAndLeavesATrail()
    {
        var run = Draft();
        run.Finalize("{}", "bob", Now);

        Should.Throw<DomainException>(() => run.Reopen("  ", "cy", Now)).Message.ShouldContain("why");
        Should.Throw<DomainException>(() => Draft().Reopen("late entry", "cy", Now)).Message.ShouldContain("final run");
        run.Reopen(" late entry ", "cy", Now.AddDays(2));

        (run.Status, run.Snapshot, run.FinalizedBy, run.Version, run.WasFinal).ShouldBe(("reopened", null, null, 2, true));
        run.History.Select(h => (h.Action, h.By, h.Note)).ShouldBe([("created", "ann", null), ("finalized", "bob", null), ("reopened", "cy", "late entry")]);
        run.Finalize("{ }", "bob", Now.AddDays(3));
        run.IsFinal.ShouldBeTrue();
    }
}
