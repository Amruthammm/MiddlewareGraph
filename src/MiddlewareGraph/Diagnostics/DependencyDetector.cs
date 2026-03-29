using MiddlewareGraph.Core;

namespace MiddlewareGraph.Diagnostics;

/// <summary>
/// Detects implicit dependencies between middleware based on
/// HttpContext property access patterns. Runs at startup.
/// </summary>
public sealed class MiddlewareDependency
{
    /// <summary>
    /// The middleware that provides (writes) a value.
    /// </summary>
    public string Provider { get; init; } = "";

    /// <summary>
    /// The middleware that consumes (reads) the value.
    /// </summary>
    public string Consumer { get; init; } = "";

    /// <summary>
    /// The property or feature that creates the dependency.
    /// </summary>
    public string Property { get; init; } = "";
}

/// <summary>
/// Static analysis of known middleware dependencies.
/// Based on documented ASP.NET Core middleware behavior.
/// </summary>
internal static class DependencyDetector
{
    /// <summary>
    /// Returns known dependencies based on the middleware in the pipeline.
    /// This uses a static knowledge base of ASP.NET Core middleware behavior.
    /// </summary>
    public static IReadOnlyList<MiddlewareDependency> Detect(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        var dependencies = new List<MiddlewareDependency>();
        var names = pipeline.Select(p => p.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Authentication → sets HttpContext.User
        // Authorization → reads HttpContext.User
        if (names.Any(n => n.Contains("Authentication", StringComparison.OrdinalIgnoreCase)) &&
            names.Any(n => n.Contains("Authorization", StringComparison.OrdinalIgnoreCase)))
        {
            dependencies.Add(new MiddlewareDependency
            {
                Provider = "Authentication",
                Consumer = "Authorization",
                Property = "HttpContext.User"
            });
        }

        // Routing → sets HttpContext.GetEndpoint()
        // Authorization → reads endpoint metadata for [Authorize]
        if (names.Any(n => n.Contains("Routing", StringComparison.OrdinalIgnoreCase)) &&
            names.Any(n => n.Contains("Authorization", StringComparison.OrdinalIgnoreCase)))
        {
            dependencies.Add(new MiddlewareDependency
            {
                Provider = "Routing",
                Consumer = "Authorization",
                Property = "Endpoint metadata ([Authorize])"
            });
        }

        // Routing → sets endpoint
        // CORS → reads endpoint metadata for [EnableCors]
        if (names.Any(n => n.Contains("Routing", StringComparison.OrdinalIgnoreCase)) &&
            names.Any(n => n.Contains("Cors", StringComparison.OrdinalIgnoreCase)))
        {
            dependencies.Add(new MiddlewareDependency
            {
                Provider = "Routing",
                Consumer = "CORS",
                Property = "Endpoint metadata ([EnableCors])"
            });
        }

        // Session → sets HttpContext.Session
        // Any custom middleware that reads Session
        if (names.Any(n => n.Contains("Session", StringComparison.OrdinalIgnoreCase)))
        {
            dependencies.Add(new MiddlewareDependency
            {
                Provider = "Session",
                Consumer = "Application middleware",
                Property = "HttpContext.Session"
            });
        }

        return dependencies;
    }
}
