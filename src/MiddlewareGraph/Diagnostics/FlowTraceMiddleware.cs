using Microsoft.AspNetCore.Http;
using MiddlewareGraph.Options;

namespace MiddlewareGraph.Diagnostics;

/// <summary>
/// Middleware that adds the X-MiddlewareGraph-Trace response header
/// with a compact representation of the request's middleware flow.
/// Must be registered first in the pipeline.
/// </summary>
internal sealed class FlowTraceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly MiddlewareGraphOptions _options;

    public FlowTraceMiddleware(RequestDelegate next, MiddlewareGraphOptions options)
    {
        _next = next;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.Diagnostics.EnableRequestTracing)
        {
            await _next(context);
            return;
        }

        // Register a callback to add the trace header before the response is sent
        context.Response.OnStarting(() =>
        {
            var traceValue = RequestFlowTracer.BuildTraceHeader(context);
            if (!string.IsNullOrEmpty(traceValue))
            {
                context.Response.Headers["X-MiddlewareGraph-Trace"] = traceValue;
            }
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
