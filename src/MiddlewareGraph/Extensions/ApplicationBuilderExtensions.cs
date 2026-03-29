using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using MiddlewareGraph.Dashboard;
using MiddlewareGraph.Diagnostics;
using MiddlewareGraph.Options;

namespace MiddlewareGraph.Extensions;

/// <summary>
/// Extension methods for adding MiddlewareGraph middleware to the pipeline.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds the MiddlewareGraph dashboard and diagnostics middleware.
    /// Call this before other middleware for best results.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    /// <example>
    /// <code>
    /// app.UseMiddlewareGraph();
    /// app.UseHttpsRedirection();
    /// app.UseRouting();
    /// app.UseAuthentication();
    /// app.UseAuthorization();
    /// </code>
    /// </example>
    public static IApplicationBuilder UseMiddlewareGraph(this IApplicationBuilder app)
    {
        var options = app.ApplicationServices.GetRequiredService<MiddlewareGraphOptions>();

        // Add request flow tracing if enabled
        if (options.Diagnostics.EnableRequestTracing)
        {
            app.UseMiddleware<FlowTraceMiddleware>();
        }

        // Add dashboard endpoint
        if (options.Dashboard.Enabled)
        {
            app.UseMiddleware<DashboardMiddleware>();
        }

        return app;
    }
}
