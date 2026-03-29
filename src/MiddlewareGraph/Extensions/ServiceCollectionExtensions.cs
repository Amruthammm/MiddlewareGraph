using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MiddlewareGraph.Core;
using MiddlewareGraph.Health;
using MiddlewareGraph.Introspection;
using MiddlewareGraph.Metrics;
using MiddlewareGraph.Options;
using MiddlewareGraph.Validation;

namespace MiddlewareGraph.Extensions;

/// <summary>
/// Extension methods for registering MiddlewareGraph services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds MiddlewareGraph services to the DI container.
    /// Call this in Program.cs before building the app.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration callback.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddMiddlewareGraph(options =>
    /// {
    ///     options.Dashboard.Path = "/middlewaregraph";
    ///     options.Metrics.Enabled = true;
    ///     options.Validation.ThrowOnViolation = true;
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddMiddlewareGraph(
        this IServiceCollection services,
        Action<MiddlewareGraphOptions>? configure = null)
    {
        var options = new MiddlewareGraphOptions();
        configure?.Invoke(options);

        // Core services
        services.AddSingleton(options);
        services.AddSingleton<MiddlewareGraphBuilder>();
        services.AddSingleton<IMiddlewareGraph>(sp => sp.GetRequiredService<MiddlewareGraphBuilder>());
        services.AddSingleton(new LatencyTracker(options.Metrics.Enabled, options.Metrics.RingBufferSize));

        // Register startup filter at position 0 to capture the full pipeline
        services.Insert(0, ServiceDescriptor.Transient<IStartupFilter, MiddlewareGraphStartupFilter>());

        // Validation hosted service — runs after startup
        services.AddHostedService<PipelineValidationHostedService>();

        return services;
    }

    /// <summary>
    /// Adds a health check that monitors middleware pipeline latency.
    /// </summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="configure">Optional configuration for thresholds.</param>
    /// <returns>The health checks builder for chaining.</returns>
    public static IHealthChecksBuilder AddMiddlewareGraphHealth(
        this IHealthChecksBuilder builder,
        Action<MiddlewareHealthCheckOptions>? configure = null)
    {
        var options = new MiddlewareHealthCheckOptions();
        configure?.Invoke(options);

        builder.Services.AddSingleton(options);
        builder.AddCheck<MiddlewareHealthCheck>(
            "middleware-pipeline",
            HealthStatus.Degraded,
            new[] { "middleware", "pipeline", "latency" });

        return builder;
    }
}
