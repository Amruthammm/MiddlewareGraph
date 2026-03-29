using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace MiddlewareGraph.Diagnostics;

/// <summary>
/// Traces the flow of a request through the middleware pipeline.
/// Records which middleware executed, short-circuited, or was skipped.
/// </summary>
internal static class RequestFlowTracer
{
    private const string TraceItemsKey = "MiddlewareGraph.FlowTrace";

    /// <summary>
    /// Records that a middleware has been entered.
    /// </summary>
    internal static void RecordEntry(HttpContext context, int order, string name)
    {
        var records = GetOrCreateRecords(context);
        records.Add(new RequestFlowRecord
        {
            MiddlewareOrder = order,
            MiddlewareName = name,
            Action = FlowAction.Entered,
            TimestampTicks = Stopwatch.GetTimestamp()
        });
    }

    /// <summary>
    /// Records that a middleware has completed execution.
    /// </summary>
    internal static void RecordExit(HttpContext context, int order, string name, long elapsedTicks, bool shortCircuited)
    {
        var records = GetOrCreateRecords(context);
        records.Add(new RequestFlowRecord
        {
            MiddlewareOrder = order,
            MiddlewareName = name,
            Action = shortCircuited ? FlowAction.ShortCircuited : FlowAction.Completed,
            ElapsedTicks = elapsedTicks,
            TimestampTicks = Stopwatch.GetTimestamp()
        });
    }

    /// <summary>
    /// Gets all flow records for the current request.
    /// </summary>
    internal static List<RequestFlowRecord> GetRecords(HttpContext context)
    {
        return GetOrCreateRecords(context);
    }

    /// <summary>
    /// Builds the compact X-MiddlewareGraph-Trace header value.
    /// Format: Name(1.2ms)→Name(0.5ms)→[SHORT-CIRCUIT]
    /// </summary>
    internal static string BuildTraceHeader(HttpContext context)
    {
        var records = GetRecords(context);
        if (records.Count == 0) return "";

        var sb = new StringBuilder();
        var exitRecords = records.Where(r => r.Action != FlowAction.Entered).ToList();

        for (int i = 0; i < exitRecords.Count; i++)
        {
            if (i > 0) sb.Append('→');

            var record = exitRecords[i];
            var ms = TicksToMs(record.ElapsedTicks);
            sb.Append($"{record.MiddlewareName}({ms:F2}ms)");

            if (record.Action == FlowAction.ShortCircuited)
            {
                sb.Append("→[SHORT-CIRCUIT]");
                break;
            }
        }

        return sb.ToString();
    }

    private static List<RequestFlowRecord> GetOrCreateRecords(HttpContext context)
    {
        if (context.Items.TryGetValue(TraceItemsKey, out var existing) && existing is List<RequestFlowRecord> records)
            return records;

        var newRecords = new List<RequestFlowRecord>();
        context.Items[TraceItemsKey] = newRecords;
        return newRecords;
    }

    private static double TicksToMs(long stopwatchTicks)
    {
        if (Stopwatch.Frequency == 0) return 0;
        return (double)stopwatchTicks / Stopwatch.Frequency * 1000;
    }
}

/// <summary>
/// Record of a middleware's participation in request processing.
/// </summary>
internal sealed class RequestFlowRecord
{
    public int MiddlewareOrder { get; init; }
    public string MiddlewareName { get; init; } = "";
    public FlowAction Action { get; init; }
    public long ElapsedTicks { get; init; }
    public long TimestampTicks { get; init; }
}

/// <summary>
/// The action a middleware took during request processing.
/// </summary>
internal enum FlowAction
{
    Entered,
    Completed,
    ShortCircuited
}
