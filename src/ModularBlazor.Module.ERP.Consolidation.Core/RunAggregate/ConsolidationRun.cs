namespace ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;

public static class RunStatuses
{
    public const string Draft = "draft";
    public const string Final = "final";
    public const string Reopened = "reopened";
}

public static class RunActions
{
    public const string Created = "created";
    public const string Finalized = "finalized";
    public const string Reopened = "reopened";
}

/// <summary>One line of a run's history: what happened, when, by whom, and the reason when a final run was reopened. Owned by the <see cref="ConsolidationRun"/>.</summary>
public sealed class RunEntry
{
    private RunEntry() { } // EF Core

    public RunEntry(string action, DateTimeOffset at, string by, string? note) => (Action, At, By, Note) = (action, at, by, note);

    public int Id { get; private set; }
    public string Action { get; private set; } = "";
    public DateTimeOffset At { get; private set; }
    public string By { get; private set; } = "";
    public string? Note { get; private set; }
}

/// <summary>
/// A consolidation of one group for one month. It starts as a draft, whose figures are worked out live from the current copies each time they are read. Making it final freezes them: the
/// translated balances, the eliminations, the rates, the mapping and the elimination rules are stored as they were (<see cref="Snapshot"/>) and no later change touches them. A final run is
/// reopened with a reason, then it is a draft again (status reopened) and can be made final once more. Everything that happens stays in <see cref="History"/>.
/// </summary>
public sealed class ConsolidationRun : AggregateRoot<int>, ITenantOwned
{
    private readonly List<RunEntry> _history = [];

    private ConsolidationRun() { } // EF Core

    public string TenantId { get; set; } = "";
    public string GroupCode { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string Status { get; private set; } = RunStatuses.Draft;
    public int Version { get; private set; }

    /// <summary>The frozen figures as JSON, only while the run is final.</summary>
    public string? Snapshot { get; private set; }

    public DateTimeOffset? FinalizedAt { get; private set; }
    public string? FinalizedBy { get; private set; }
    public IReadOnlyList<RunEntry> History => _history;

    public bool IsFinal => Status == RunStatuses.Final;

    /// <summary>True once the run was ever made final; such a run is kept for good.</summary>
    public bool WasFinal => _history.Any(h => h.Action == RunActions.Finalized);

    public static ConsolidationRun Create(string groupCode, int year, int month, string by, DateTimeOffset at)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12) throw new DomainException("Choose a year from 2000 and a month from 1 to 12.");
        var run = new ConsolidationRun { GroupCode = groupCode, Year = year, Month = month };
        run._history.Add(new RunEntry(RunActions.Created, at, by, null));
        return run;
    }

    public void Finalize(string snapshot, string by, DateTimeOffset at)
    {
        if (IsFinal) throw new DomainException("The run is already final.");
        if (string.IsNullOrWhiteSpace(snapshot)) throw new DomainException("A final run keeps its figures.");
        (Status, Snapshot, FinalizedAt, FinalizedBy) = (RunStatuses.Final, snapshot, at, by);
        _history.Add(new RunEntry(RunActions.Finalized, at, by, null));
        Version++;
    }

    public void Reopen(string? reason, string by, DateTimeOffset at)
    {
        if (!IsFinal) throw new DomainException("Only a final run can be reopened.");
        var text = reason?.Trim() ?? "";
        if (text.Length == 0) throw new DomainException("Say why the run is reopened.");
        if (text.Length > 500) throw new DomainException("The reason is at most 500 characters.");
        (Status, Snapshot, FinalizedAt, FinalizedBy) = (RunStatuses.Reopened, null, null, null);
        _history.Add(new RunEntry(RunActions.Reopened, at, by, text));
        Version++;
    }
}

public sealed class RunByPeriodSpec : SingleResultSpecification<ConsolidationRun>
{
    public RunByPeriodSpec(string group, int year, int month) => Query.Where(r => r.GroupCode == group && r.Year == year && r.Month == month).Include(r => r.History);
}

public sealed class RunsOfGroupSpec : Specification<ConsolidationRun>
{
    public RunsOfGroupSpec(string group) => Query.Where(r => r.GroupCode == group).OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).AsNoTracking();
}

/// <summary>The runs that are final or were final once (final or reopened), with their history.</summary>
public sealed class EverFinalRunsSpec : Specification<ConsolidationRun>
{
    public EverFinalRunsSpec() => Query.Where(r => r.Status != RunStatuses.Draft).Include(r => r.History).AsNoTracking();
}
