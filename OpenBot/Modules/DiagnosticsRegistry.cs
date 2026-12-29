using System.Collections.Concurrent;
using OpenBot.API.Diagnostics;

namespace OpenBot.Modules;

internal sealed class DiagnosticsRegistry : IHealthRegistry, IMetricsRegistry
{
    internal static DiagnosticsRegistry Instance { get; } = new();
    private readonly ConcurrentDictionary<string, IHealthCheck> _checks = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, double> _metrics = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IHealthCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        ArgumentException.ThrowIfNullOrWhiteSpace(check.Name);
        if (!_checks.TryAdd(check.Name, check)) throw new InvalidOperationException($"Health check '{check.Name}' already exists.");
    }
    public bool Unregister(string name) => _checks.TryRemove(name, out _);
    public IReadOnlyCollection<IHealthCheck> GetChecks() => _checks.Values.ToArray();
    public void IncrementCounter(string name, long amount = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _metrics.AddOrUpdate(name, amount, (_, current) => current + amount);
    }
    public void SetGauge(string name, double value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
        _metrics[name] = value;
    }
    public IReadOnlyDictionary<string, double> Snapshot() => new Dictionary<string, double>(_metrics);
}
