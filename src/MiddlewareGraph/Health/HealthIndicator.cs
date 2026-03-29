using MiddlewareGraph.Metrics;

namespace MiddlewareGraph.Health;

/// <summary>
/// Health status for a middleware component.
/// </summary>
public enum MiddlewareHealthStatus
{
    /// <summary>Middleware is performing well within thresholds.</summary>
    Healthy,

    /// <summary>Middleware is approaching performance thresholds.</summary>
    Degraded,

    /// <summary>Middleware has exceeded performance thresholds.</summary>
    Unhealthy
}

/// <summary>
/// Per-middleware health assessment based on latency thresholds.
/// </summary>
public sealed class MiddlewareHealthIndicator
{
    /// <summary>
    /// Name of the middleware.
    /// </summary>
    public string MiddlewareName { get; init; } = "";

    /// <summary>
    /// Current health status.
    /// </summary>
    public MiddlewareHealthStatus Status { get; init; }

    /// <summary>
    /// P95 latency of the middleware.
    /// </summary>
    public TimeSpan P95Latency { get; init; }

    /// <summary>
    /// Human-readable description of the health state.
    /// </summary>
    public string Description { get; init; } = "";

    /// <summary>
    /// Evaluates health for a middleware based on its metrics and thresholds.
    /// </summary>
    public static MiddlewareHealthIndicator Evaluate(
        MiddlewareMetrics metrics,
        TimeSpan degradedThreshold,
        TimeSpan unhealthyThreshold)
    {
        if (metrics.SampleCount == 0)
        {
            return new MiddlewareHealthIndicator
            {
                MiddlewareName = metrics.MiddlewareName,
                Status = MiddlewareHealthStatus.Healthy,
                P95Latency = TimeSpan.Zero,
                Description = "No samples recorded"
            };
        }

        var status = metrics.P95 >= unhealthyThreshold
            ? MiddlewareHealthStatus.Unhealthy
            : metrics.P95 >= degradedThreshold
                ? MiddlewareHealthStatus.Degraded
                : MiddlewareHealthStatus.Healthy;

        var description = status switch
        {
            MiddlewareHealthStatus.Unhealthy =>
                $"P95 latency ({metrics.P95.TotalMilliseconds:F1}ms) exceeds unhealthy threshold ({unhealthyThreshold.TotalMilliseconds:F0}ms)",
            MiddlewareHealthStatus.Degraded =>
                $"P95 latency ({metrics.P95.TotalMilliseconds:F1}ms) exceeds degraded threshold ({degradedThreshold.TotalMilliseconds:F0}ms)",
            _ =>
                $"P95 latency ({metrics.P95.TotalMilliseconds:F1}ms) is within healthy range"
        };

        return new MiddlewareHealthIndicator
        {
            MiddlewareName = metrics.MiddlewareName,
            Status = status,
            P95Latency = metrics.P95,
            Description = description
        };
    }
}
