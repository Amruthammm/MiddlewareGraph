using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using MiddlewareGraph.Core;
using MiddlewareGraph.Metrics;
using MiddlewareGraph.Options;

namespace MiddlewareGraph.Dashboard;

/// <summary>
/// Serves the MiddlewareGraph debug dashboard, JSON pipeline, and metrics endpoints.
/// Only active in Development environment by default.
/// </summary>
internal sealed class DashboardMiddleware
{
    private readonly RequestDelegate _next;
    private readonly MiddlewareGraphBuilder _graphBuilder;
    private readonly LatencyTracker _tracker;
    private readonly MiddlewareGraphOptions _options;
    private readonly IHostEnvironment _env;

    public DashboardMiddleware(
        RequestDelegate next,
        MiddlewareGraphBuilder graphBuilder,
        LatencyTracker tracker,
        MiddlewareGraphOptions options,
        IHostEnvironment env)
    {
        _next = next;
        _graphBuilder = graphBuilder;
        _tracker = tracker;
        _options = options;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!ShouldHandle(context))
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value!;
        var basePath = _options.Dashboard.Path.TrimEnd('/');

        if (path.Equals(basePath + "/json", StringComparison.OrdinalIgnoreCase))
        {
            await JsonEndpointHandler.HandleAsync(context, _graphBuilder);
        }
        else if (path.Equals(basePath + "/metrics", StringComparison.OrdinalIgnoreCase))
        {
            await JsonEndpointHandler.HandleMetricsAsync(context, _graphBuilder, _tracker);
        }
        else if (path.Equals(basePath + "/mermaid", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync(_graphBuilder.ExportMermaid());
        }
        else if (path.Equals(basePath + "/plantuml", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync(_graphBuilder.ExportPlantUml());
        }
        else if (path.Equals(basePath + "/snapshot", StringComparison.OrdinalIgnoreCase))
        {
            await JsonEndpointHandler.HandleSnapshotAsync(context, _graphBuilder);
        }
        else if (path.Equals(basePath + "/startup", StringComparison.OrdinalIgnoreCase))
        {
            await JsonEndpointHandler.HandleStartupTimingsAsync(context, _graphBuilder);
        }
        else if (path.Equals(basePath, StringComparison.OrdinalIgnoreCase))
        {
            var html = HtmlRenderer.Render(_graphBuilder, _tracker, _options);
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(html);
        }
        else
        {
            await _next(context);
        }
    }

    private bool ShouldHandle(HttpContext context)
    {
        if (!_options.Dashboard.Enabled)
            return false;

        if (!context.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase))
            return false;

        var path = context.Request.Path.Value;
        if (path is null)
            return false;

        var basePath = _options.Dashboard.Path.TrimEnd('/');
        if (!path.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
            return false;

        // Check authorization
        if (_options.Dashboard.AuthorizationFilter is not null)
            return _options.Dashboard.AuthorizationFilter(context);

        // Default: only in Development
        return _env.IsDevelopment();
    }
}
