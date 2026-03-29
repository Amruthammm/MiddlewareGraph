namespace MiddlewareGraph.Metrics;

/// <summary>
/// A single latency measurement for a middleware execution.
/// </summary>
internal readonly struct LatencySample
{
    /// <summary>
    /// Index of the middleware in the pipeline.
    /// </summary>
    public readonly int MiddlewareIndex;

    /// <summary>
    /// Elapsed time in Stopwatch ticks.
    /// </summary>
    public readonly long ElapsedTicks;

    /// <summary>
    /// Timestamp when the sample was recorded (Stopwatch ticks).
    /// </summary>
    public readonly long TimestampTicks;

    public LatencySample(int middlewareIndex, long elapsedTicks, long timestampTicks)
    {
        MiddlewareIndex = middlewareIndex;
        ElapsedTicks = elapsedTicks;
        TimestampTicks = timestampTicks;
    }
}
