using LibrarySystem.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LibrarySystem.Services;

public class BookPricingHealthCheck : IHealthCheck
{
    private readonly FakePricingApiState _state;

    public BookPricingHealthCheck(FakePricingApiState state)
    {
        _state = state;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return _state.CurrentState switch
        {
            PricingApiState.Unhealthy => Task.FromResult(HealthCheckResult.Unhealthy("The external book-pricing API is unreachable.")),
            PricingApiState.Degraded => Task.FromResult(HealthCheckResult.Degraded("The external book-pricing API is reachable but responding slowly.")),
            _ => Task.FromResult(HealthCheckResult.Healthy("The external book-pricing API is reachable and responding normally."))
        };
    }
}
