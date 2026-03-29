using Microsoft.AspNetCore.Http;
using MiddlewareGraph.Validation;

namespace MiddlewareGraph.Options;

/// <summary>
/// Configuration options for the MiddlewareGraph library.
/// </summary>
public sealed class MiddlewareGraphOptions
{
    /// <summary>
    /// Dashboard configuration.
    /// </summary>
    public DashboardOptions Dashboard { get; } = new();

    /// <summary>
    /// Metrics and latency tracking configuration.
    /// </summary>
    public MetricsOptions Metrics { get; } = new();

    /// <summary>
    /// Pipeline validation configuration.
    /// </summary>
    public ValidationOptions Validation { get; } = new();

    /// <summary>
    /// Diagnostics and tracing configuration.
    /// </summary>
    public DiagnosticsOptions Diagnostics { get; } = new();
}

/// <summary>
/// Configuration for the debug dashboard.
/// </summary>
public sealed class DashboardOptions
{
    /// <summary>
    /// Base path for the dashboard endpoint. Default: "/middlewaregraph".
    /// </summary>
    public string Path { get; set; } = "/middlewaregraph";

    /// <summary>
    /// Whether the dashboard is enabled. Default: true (but only serves in Development environment unless AuthorizationFilter is set).
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Optional authorization filter. When set, the dashboard is accessible in any environment
    /// but only to requests passing this filter.
    /// </summary>
    public Func<HttpContext, bool>? AuthorizationFilter { get; set; }
}

/// <summary>
/// Configuration for per-middleware latency tracking.
/// </summary>
public sealed class MetricsOptions
{
    /// <summary>
    /// Whether metrics collection is enabled. Default: true.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Number of request samples to keep in the ring buffer. Must be a power of 2. Default: 128.
    /// </summary>
    public int RingBufferSize { get; set; } = 128;
}

/// <summary>
/// Configuration for pipeline ordering validation.
/// </summary>
public sealed class ValidationOptions
{
    /// <summary>
    /// Whether to throw an exception on validation failure. Default: false (warn only).
    /// </summary>
    public bool ThrowOnViolation { get; set; }

    /// <summary>
    /// Fluent rule builder for configuring custom ordering rules.
    /// </summary>
    public ValidationRuleSet Rules { get; } = new();
}

/// <summary>
/// Configuration for request diagnostics and tracing.
/// </summary>
public sealed class DiagnosticsOptions
{
    /// <summary>
    /// Enables per-request flow tracing with X-MiddlewareGraph-Trace response header.
    /// </summary>
    public bool EnableRequestTracing { get; set; }

    /// <summary>
    /// Enables middleware dependency detection at startup.
    /// </summary>
    public bool DetectDependencies { get; set; }
}

/// <summary>
/// Collects pipeline validation rules via a fluent API.
/// </summary>
public sealed class ValidationRuleSet
{
    internal List<IPipelineRule> CustomRules { get; } = new();

    /// <summary>
    /// Requires that middleware TBefore appears before TAfter in the pipeline.
    /// </summary>
    public ValidationRuleSet RequireBefore<TBefore, TAfter>()
        where TBefore : class where TAfter : class
    {
        CustomRules.Add(new OrderingRule(
            typeof(TBefore).FullName!,
            typeof(TAfter).FullName!,
            typeof(TBefore).Name,
            typeof(TAfter).Name));
        return this;
    }

    /// <summary>
    /// Requires that middleware T is the first in the pipeline.
    /// </summary>
    public ValidationRuleSet MustBeFirst<T>() where T : class
    {
        CustomRules.Add(new PositionRule(
            typeof(T).FullName!,
            typeof(T).Name,
            PositionRule.Position.First));
        return this;
    }

    /// <summary>
    /// Requires that middleware T is the last in the pipeline.
    /// </summary>
    public ValidationRuleSet MustBeLast<T>() where T : class
    {
        CustomRules.Add(new PositionRule(
            typeof(T).FullName!,
            typeof(T).Name,
            PositionRule.Position.Last));
        return this;
    }

    /// <summary>
    /// Adds a custom validation rule.
    /// </summary>
    public ValidationRuleSet Custom(IPipelineRule rule)
    {
        CustomRules.Add(rule);
        return this;
    }
}
