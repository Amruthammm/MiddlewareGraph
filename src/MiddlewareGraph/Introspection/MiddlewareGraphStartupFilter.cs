using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using MiddlewareGraph.Core;
using MiddlewareGraph.Metrics;
using MiddlewareGraph.Options;

namespace MiddlewareGraph.Introspection;

/// <summary>
/// IStartupFilter that wraps the IApplicationBuilder with an InstrumentingBuilder
/// to capture the entire middleware pipeline. Registered at position 0 in DI to run
/// before all other startup filters.
/// </summary>
internal sealed class MiddlewareGraphStartupFilter : IStartupFilter
{
    private readonly MiddlewareGraphBuilder _graphBuilder;
    private readonly LatencyTracker _tracker;
    private readonly MiddlewareGraphOptions _options;

    public MiddlewareGraphStartupFilter(
        MiddlewareGraphBuilder graphBuilder,
        LatencyTracker tracker,
        MiddlewareGraphOptions options)
    {
        _graphBuilder = graphBuilder;
        _tracker = tracker;
        _options = options;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return builder =>
        {
            var instrumentingBuilder = new InstrumentingBuilder(
                builder,
                _graphBuilder,
                _tracker,
                _options.Diagnostics.EnableRequestTracing);

            next(instrumentingBuilder);

            _graphBuilder.Freeze();
        };
    }
}
