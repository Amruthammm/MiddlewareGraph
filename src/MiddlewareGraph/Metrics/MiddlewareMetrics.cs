namespace MiddlewareGraph.Metrics;

/// <summary>
/// Aggregated latency metrics for a single middleware component.
/// </summary>
public sealed class MiddlewareMetrics
{
    /// <summary>
    /// Display name of the middleware.
    /// </summary>
    public string MiddlewareName { get; init; } = "";

    /// <summary>
    /// Index in the pipeline.
    /// </summary>
    public int MiddlewareIndex { get; init; }

    /// <summary>
    /// Number of samples used for this calculation.
    /// </summary>
    public int SampleCount { get; init; }

    /// <summary>
    /// Minimum execution time.
    /// </summary>
    public TimeSpan Min { get; init; }

    /// <summary>
    /// Maximum execution time.
    /// </summary>
    public TimeSpan Max { get; init; }

    /// <summary>
    /// Average execution time.
    /// </summary>
    public TimeSpan Average { get; init; }

    /// <summary>
    /// 50th percentile (median) execution time.
    /// </summary>
    public TimeSpan P50 { get; init; }

    /// <summary>
    /// 95th percentile execution time.
    /// </summary>
    public TimeSpan P95 { get; init; }

    /// <summary>
    /// 99th percentile execution time.
    /// </summary>
    public TimeSpan P99 { get; init; }
}
