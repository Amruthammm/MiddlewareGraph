using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using MiddlewareGraph.Core;
using MiddlewareGraph.Diagnostics;
using MiddlewareGraph.Metrics;

namespace MiddlewareGraph.Introspection;

/// <summary>
/// Decorates IApplicationBuilder to intercept all Use() calls,
/// capturing middleware metadata and injecting timing instrumentation.
/// </summary>
internal sealed class InstrumentingBuilder : IApplicationBuilder
{
    private readonly IApplicationBuilder _inner;
    private readonly MiddlewareGraphBuilder _graphBuilder;
    private readonly LatencyTracker _tracker;
    private readonly bool _tracingEnabled;
    private int _order;
    private readonly string? _branchPath;
    private readonly List<MiddlewareDescriptor> _branchDescriptors;

    internal InstrumentingBuilder(
        IApplicationBuilder inner,
        MiddlewareGraphBuilder graphBuilder,
        LatencyTracker tracker,
        bool tracingEnabled,
        int startOrder = 0,
        string? branchPath = null)
    {
        _inner = inner;
        _graphBuilder = graphBuilder;
        _tracker = tracker;
        _tracingEnabled = tracingEnabled;
        _order = startOrder;
        _branchPath = branchPath;
        _branchDescriptors = new List<MiddlewareDescriptor>();
    }

    public IServiceProvider ApplicationServices
    {
        get => _inner.ApplicationServices;
        set => _inner.ApplicationServices = value;
    }

    public IDictionary<string, object?> Properties => _inner.Properties;

    public IFeatureCollection ServerFeatures => _inner.ServerFeatures;

    public IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware)
    {
        var registrationStart = Stopwatch.GetTimestamp();

        int currentOrder = Interlocked.Increment(ref _order) - 1;
        var (displayName, fullTypeName, assemblyName) = MiddlewareNameExtractor.Extract(middleware);
        var category = CategoryClassifier.Classify(assemblyName);

        var registrationElapsed = Stopwatch.GetTimestamp() - registrationStart;

        var descriptor = new MiddlewareDescriptor
        {
            Order = currentOrder,
            DisplayName = displayName,
            FullTypeName = fullTypeName,
            AssemblyName = assemblyName,
            Category = category,
            RegistrationTimeTicks = registrationElapsed
        };

        if (_branchPath is not null)
        {
            _branchDescriptors.Add(descriptor);
        }
        else
        {
            _graphBuilder.Add(descriptor);
        }

        // Wrap with timing and optional tracing
        Func<RequestDelegate, RequestDelegate> wrapped = next =>
        {
            var instrumented = middleware(next);
            return async ctx =>
            {
                var startTimestamp = Stopwatch.GetTimestamp();
                bool shortCircuited = true;
                try
                {
                    // Track that this middleware was entered
                    if (_tracingEnabled)
                    {
                        RequestFlowTracer.RecordEntry(ctx, currentOrder, displayName);
                    }

                    // Create a "next" wrapper to detect short-circuiting
                    await instrumented(ctx);
                    shortCircuited = false;
                }
                finally
                {
                    var elapsed = Stopwatch.GetTimestamp() - startTimestamp;
                    _tracker.Record(currentOrder, elapsed);

                    if (_tracingEnabled)
                    {
                        RequestFlowTracer.RecordExit(ctx, currentOrder, displayName, elapsed, shortCircuited);
                    }
                }
            };
        };

        _inner.Use(wrapped);
        return this;
    }

    public IApplicationBuilder New()
    {
        var newInner = _inner.New();
        var branchPath = ExtractBranchPath();

        return new InstrumentingBuilder(
            newInner,
            _graphBuilder,
            _tracker,
            _tracingEnabled,
            _order,
            branchPath ?? "Conditional Branch");
    }

    public RequestDelegate Build()
    {
        // If this is a branch, add the branch descriptor to the parent graph
        if (_branchPath is not null && _branchDescriptors.Count > 0)
        {
            _graphBuilder.Add(new MiddlewareDescriptor
            {
                Order = _branchDescriptors[0].Order,
                DisplayName = $"Branch: {_branchPath}",
                IsBranch = true,
                BranchPath = _branchPath,
                BranchChildren = _branchDescriptors.AsReadOnly(),
                Category = MiddlewareCategory.Framework
            });
        }

        return _inner.Build();
    }

    internal IReadOnlyList<MiddlewareDescriptor> GetBranchDescriptors() => _branchDescriptors.AsReadOnly();

    private string? ExtractBranchPath()
    {
        // Map() sets the path in IApplicationBuilder.Properties
        if (Properties.TryGetValue("PathBase", out var pathBase) && pathBase is string path)
            return path;

        if (Properties.TryGetValue("path", out var pathObj) && pathObj is string pathStr)
            return pathStr;

        return null;
    }
}
