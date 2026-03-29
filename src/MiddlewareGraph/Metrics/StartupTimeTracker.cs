using System.Diagnostics;
using MiddlewareGraph.Core;

namespace MiddlewareGraph.Metrics;

/// <summary>
/// Tracks how long each middleware took to register during application startup.
/// </summary>
internal static class StartupTimeTracker
{
    /// <summary>
    /// Gets startup registration times for all middleware in the pipeline.
    /// </summary>
    public static IReadOnlyList<StartupTimingEntry> GetStartupTimings(
        IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        return pipeline.Select(d => new StartupTimingEntry
        {
            MiddlewareName = d.DisplayName,
            Order = d.Order,
            RegistrationDuration = TicksToTimeSpan(d.RegistrationTimeTicks)
        }).ToList();
    }

    private static TimeSpan TicksToTimeSpan(long stopwatchTicks)
    {
        if (Stopwatch.Frequency == 0) return TimeSpan.Zero;
        return TimeSpan.FromSeconds((double)stopwatchTicks / Stopwatch.Frequency);
    }
}

/// <summary>
/// Startup time entry for a single middleware registration.
/// </summary>
public sealed class StartupTimingEntry
{
    /// <summary>
    /// Name of the middleware.
    /// </summary>
    public string MiddlewareName { get; init; } = "";

    /// <summary>
    /// Registration order.
    /// </summary>
    public int Order { get; init; }

    /// <summary>
    /// Time taken to register this middleware.
    /// </summary>
    public TimeSpan RegistrationDuration { get; init; }
}
