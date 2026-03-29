using MiddlewareGraph.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register MiddlewareGraph with full configuration
builder.Services.AddMiddlewareGraph(options =>
{
    // Dashboard
    options.Dashboard.Path = "/middlewaregraph";
    options.Dashboard.Enabled = true;

    // Metrics
    options.Metrics.Enabled = true;
    options.Metrics.RingBufferSize = 128;

    // Validation — will warn about ordering issues at startup
    options.Validation.ThrowOnViolation = false; // Set to true to fail on violations

    // Diagnostics
    options.Diagnostics.EnableRequestTracing = true;
});

builder.Services.AddAuthorization();

// Optional: Add health check for middleware latency
builder.Services.AddHealthChecks()
    .AddMiddlewareGraphHealth(options =>
    {
        options.DegradedThreshold = TimeSpan.FromMilliseconds(100);
        options.UnhealthyThreshold = TimeSpan.FromMilliseconds(500);
    });

var app = builder.Build();

// UseMiddlewareGraph FIRST — enables dashboard + request tracing
app.UseMiddlewareGraph();

// Standard ASP.NET Core middleware pipeline
app.UseHttpsRedirection();
app.UseRouting();

// Sample custom middleware
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Custom-Header", "MiddlewareGraph-Sample");
    await next();
});

app.UseAuthorization();

// Health check endpoint
app.MapHealthChecks("/health");

// Sample endpoints
app.MapGet("/", () => "Welcome to MiddlewareGraph Sample! Visit /middlewaregraph for the dashboard.");

app.MapGet("/api/hello", () => new { message = "Hello from MiddlewareGraph!", timestamp = DateTime.UtcNow });

app.MapGet("/api/slow", async () =>
{
    await Task.Delay(100); // Simulate slow endpoint
    return new { message = "This was slow!", delayMs = 100 };
});

app.MapGet("/api/pipeline", (MiddlewareGraph.Core.IMiddlewareGraph graph) =>
{
    return new
    {
        totalMiddleware = graph.Count,
        pipeline = graph.Pipeline.Select(p => new
        {
            p.Order,
            p.DisplayName,
            p.AssemblyName,
            category = p.Category.ToString()
        }),
        branches = graph.GetBranches().Select(b => new
        {
            b.DisplayName,
            b.BranchPath,
            children = b.BranchChildren?.Count ?? 0
        }),
        mermaid = graph.ExportMermaid()
    };
});

app.Run();

// Make the implicit Program class public so test projects can reference it
public partial class Program { }
