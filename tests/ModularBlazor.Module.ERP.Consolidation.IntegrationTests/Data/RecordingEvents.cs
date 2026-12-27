using System.Text.Json;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Consolidation.UseCases.Runs;

namespace ModularBlazor.Module.ERP.Consolidation.IntegrationTests.Data;

/// <summary>Keeps what a handler published, as the platform's bus would be given it.</summary>
public sealed class RecordingEvents : IIntegrationEvents
{
    public List<(string Type, object Data, string Subject)> Sent { get; } = [];

    public IntegrationEnvelope Publish(string type, object data, string subject, string? unitPath = null, string? orgId = null)
    {
        Sent.Add((type, data, subject));
        return new IntegrationEnvelope(Guid.NewGuid(), type, "t", subject, DateTimeOffset.UnixEpoch, "x", "erp-consolidation", JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));
    }

    /// <summary>The run events sent so far, in order.</summary>
    public IReadOnlyList<RunChanged> Runs => [.. Sent.Where(s => s.Type == "erp-consolidation.run-changed.v1").Select(s => (RunChanged)s.Data)];
}
