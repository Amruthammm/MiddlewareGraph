using Microsoft.Extensions.Diagnostics.HealthChecks;
using MiddlewareGraph.Core;
using MiddlewareGraph.Metrics;

namespace MiddlewareGraph.Health;

/// <summary>
/// ASP.NET Core Health Check that reports the health of the middleware pipeline
/// based on per-middleware latency thresholds.
/// </summary>
public sealed class MiddlewareHealthCheck : IHealthCheck
{
    private readonly MiddlewareGraphBuilder _graphBuilder;
    private readonly LatencyTracker _tracker;
    private readonly MiddlewareHealthCheckOptions _options;

    internal MiddlewareHealthCheck(
        MiddlewareGraphBuilder graphBuilder,
        LatencyTracker tracker,
        MiddlewareHealthCheckOptions options)
    {
        _graphBuilder = graphBuilder;
        _tracker = tracker;
        _options = options;
    }

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var pipeline = _graphBuilder.Pipeline;
        var middlewareList = pipeline.Select(d => (d.Order, d.DisplayName)).ToList();
        var allMetrics = _tracker.GetAllMetrics(middlewareList);

        var indicators = allMetrics
            .Select(m => MiddlewareHealthIndicator.Evaluate(m, _options.DegradedThreshold, _options.UnhealthyThreshold))
            .ToList();

        var unhealthy = indicators.Where(i => i.Status == MiddlewareHealthStatus.Unhealthy).ToList();
        var degraded = indicators.Where(i => i.Status == MiddlewareHealthStatus.Degraded).ToList();

        var data = new Dictionary<string, object>();
        foreach (var indicator in indicators.Where(i => i.Status != MiddlewareHealthStatus.Healthy))
        {
            data[indicator.MiddlewareName] = new
            {
                status = indicator.Status.ToString(),
                p95Ms = indicator.P95Latency.TotalMilliseconds,
                description = indicator.Description
            };
        }

        if (unhealthy.Count > 0)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"{unhealthy.Count} middleware component(s) are unhealthy: " +
                string.Join(", ", unhealthy.Select(u => u.MiddlewareName)),
                data: data));
        }

        if (degraded.Count > 0)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                $"{degraded.Count} middleware component(s) are degraded: " +
                string.Join(", ", degraded.Select(d => d.MiddlewareName)),
                data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            $"All {indicators.Count} middleware components are healthy."));
    }
}

/// <summary>
/// Configuration for the middleware health check.
/// </summary>
public sealed class MiddlewareHealthCheckOptions
{
    /// <summary>
    /// P95 latency threshold above which a middleware is considered degraded.
    /// Default: 100ms.
    /// </summary>
    public TimeSpan DegradedThreshold { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// P95 latency threshold above which a middleware is considered unhealthy.
    /// Default: 500ms.
    /// </summary>
    public TimeSpan UnhealthyThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
}
