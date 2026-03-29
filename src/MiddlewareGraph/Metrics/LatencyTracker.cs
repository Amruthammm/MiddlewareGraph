using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace MiddlewareGraph.Metrics;

/// <summary>
/// Records per-middleware execution times and computes aggregated metrics.
/// Zero overhead when disabled.
/// </summary>
internal sealed class LatencyTracker
{
    private readonly RingBuffer<LatencySample> _buffer;
    private readonly bool _enabled;

    public LatencyTracker(bool enabled, int ringBufferSize)
    {
        _enabled = enabled;
        _buffer = new RingBuffer<LatencySample>(ringBufferSize);
    }

    /// <summary>
    /// Records a latency sample. Inlined for minimal overhead.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Record(int middlewareIndex, long elapsedTicks)
    {
        if (!_enabled) return;
        _buffer.Write(new LatencySample(middlewareIndex, elapsedTicks, Stopwatch.GetTimestamp()));
    }

    /// <summary>
    /// Gets aggregated metrics for a specific middleware.
    /// </summary>
    public MiddlewareMetrics GetMetrics(int middlewareIndex, string middlewareName)
    {
        if (!_enabled)
        {
            return new MiddlewareMetrics
            {
                MiddlewareName = middlewareName,
                MiddlewareIndex = middlewareIndex
            };
        }

        var snapshot = _buffer.Snapshot();
        var samples = snapshot
            .Where(s => s.MiddlewareIndex == middlewareIndex && s.ElapsedTicks > 0)
            .Select(s => s.ElapsedTicks)
            .ToArray();

        if (samples.Length == 0)
        {
            return new MiddlewareMetrics
            {
                MiddlewareName = middlewareName,
                MiddlewareIndex = middlewareIndex
            };
        }

        Array.Sort(samples);

        return new MiddlewareMetrics
        {
            MiddlewareName = middlewareName,
            MiddlewareIndex = middlewareIndex,
            SampleCount = samples.Length,
            Min = TicksToTimeSpan(samples[0]),
            Max = TicksToTimeSpan(samples[^1]),
            Average = TicksToTimeSpan((long)samples.Average()),
            P50 = TicksToTimeSpan(Percentile(samples, 0.50)),
            P95 = TicksToTimeSpan(Percentile(samples, 0.95)),
            P99 = TicksToTimeSpan(Percentile(samples, 0.99))
        };
    }

    /// <summary>
    /// Gets metrics for all middleware in the pipeline.
    /// </summary>
    public IReadOnlyList<MiddlewareMetrics> GetAllMetrics(
        IReadOnlyList<(int Index, string Name)> middleware)
    {
        if (!_enabled)
            return middleware.Select(m => new MiddlewareMetrics
            {
                MiddlewareName = m.Name,
                MiddlewareIndex = m.Index
            }).ToList();

        return middleware.Select(m => GetMetrics(m.Index, m.Name)).ToList();
    }

    /// <summary>
    /// Whether metrics collection is enabled.
    /// </summary>
    public bool Enabled => _enabled;

    private static long Percentile(long[] sorted, double percentile)
    {
        if (sorted.Length == 0) return 0;
        if (sorted.Length == 1) return sorted[0];

        double index = (sorted.Length - 1) * percentile;
        int lower = (int)Math.Floor(index);
        int upper = lower + 1;

        if (upper >= sorted.Length)
            return sorted[^1];

        double weight = index - lower;
        return (long)(sorted[lower] * (1 - weight) + sorted[upper] * weight);
    }

    private static TimeSpan TicksToTimeSpan(long stopwatchTicks)
    {
        if (Stopwatch.Frequency == 0) return TimeSpan.Zero;
        double seconds = (double)stopwatchTicks / Stopwatch.Frequency;
        return TimeSpan.FromSeconds(seconds);
    }
}
