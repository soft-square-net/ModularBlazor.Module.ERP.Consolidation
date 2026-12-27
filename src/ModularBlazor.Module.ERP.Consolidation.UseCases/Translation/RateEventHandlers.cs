using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UseCases.Translation;

/// <summary>This module's copy of <c>erp-masterdata.exchange-rate-changed.v1</c>.</summary>
public sealed record ExchangeRateChanged(string From, string To, DateOnly Date, decimal Rate, bool Removed, int Version);

/// <summary>Keeps the daily rates. The platform saves with the inbox row, so this changes a tracked row or adds one and never saves.</summary>
public sealed class ExchangeRateChangedHandler(IRepository<RateCopy> rates) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ExchangeRateChanged>();
        var (from, to) = (Rules.Currency(e.From), Rules.Currency(e.To));
        if (from.Length == 0 || to.Length == 0 || from == to || e.Date.Year < 2000) return;
        if (await rates.FirstOrDefaultAsync(new RateByKeySpec(from, to, e.Date), ct) is { } copy) copy.Apply(e.Rate, e.Removed, e.Version);
        else await rates.AddAsync(RateCopy.Create(from, to, e.Date, e.Rate, e.Removed, e.Version), ct);
    }
}
