using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using MiddlewareGraph.Core;
using MiddlewareGraph.Diff;
using MiddlewareGraph.Metrics;

namespace MiddlewareGraph.Dashboard;

/// <summary>
/// Handles JSON API endpoints for the dashboard.
/// </summary>
internal static class JsonEndpointHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    /// <summary>
    /// Serves the pipeline as JSON.
    /// </summary>
    public static async Task HandleAsync(HttpContext context, IMiddlewareGraph graph)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var response = new
        {
            pipeline = graph.Pipeline,
            count = graph.Count,
            branches = graph.GetBranches()
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    /// <summary>
    /// Serves latency metrics as JSON.
    /// </summary>
    public static async Task HandleMetricsAsync(
        HttpContext context,
        IMiddlewareGraph graph,
        LatencyTracker tracker)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var middlewareList = graph.Pipeline
            .Select(d => (d.Order, d.DisplayName))
            .ToList();

        var metrics = tracker.GetAllMetrics(middlewareList);

        var response = new
        {
            enabled = tracker.Enabled,
            metrics = metrics.Select(m => new
            {
                m.MiddlewareName,
                m.MiddlewareIndex,
                m.SampleCount,
                minMs = m.Min.TotalMilliseconds,
                maxMs = m.Max.TotalMilliseconds,
                avgMs = m.Average.TotalMilliseconds,
                p50Ms = m.P50.TotalMilliseconds,
                p95Ms = m.P95.TotalMilliseconds,
                p99Ms = m.P99.TotalMilliseconds
            })
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    /// <summary>
    /// Serves a pipeline snapshot for environment comparison.
    /// </summary>
    public static async Task HandleSnapshotAsync(HttpContext context, IMiddlewareGraph graph)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var snapshot = PipelineSnapshot.Create(graph.Pipeline);
        await context.Response.WriteAsync(JsonSerializer.Serialize(snapshot, JsonOptions));
    }

    /// <summary>
    /// Serves startup timing data as JSON.
    /// </summary>
    public static async Task HandleStartupTimingsAsync(HttpContext context, IMiddlewareGraph graph)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var timings = StartupTimeTracker.GetStartupTimings(graph.Pipeline);
        var response = timings.Select(t => new
        {
            t.MiddlewareName,
            t.Order,
            registrationMs = t.RegistrationDuration.TotalMilliseconds
        });
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
