namespace OpenBot.API.Diagnostics;

public enum HealthStatus { Healthy, Degraded, Unhealthy }

public sealed record HealthCheckResult(string Name, HealthStatus Status, string? Description = null, TimeSpan? Duration = null);

public interface IHealthCheck
{
    string Name { get; }
    ValueTask<HealthCheckResult> CheckAsync(CancellationToken cancellationToken = default);
}

public interface IHealthRegistry
{
    void Register(IHealthCheck check);
    bool Unregister(string name);
    IReadOnlyCollection<IHealthCheck> GetChecks();
}

/// <summary>Small thread-safe counter and gauge registry for extension diagnostics.</summary>
public interface IMetricsRegistry
{
    void IncrementCounter(string name, long amount = 1);
    void SetGauge(string name, double value);
    IReadOnlyDictionary<string, double> Snapshot();
}
