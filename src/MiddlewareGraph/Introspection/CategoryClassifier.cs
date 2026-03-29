using System.Reflection;
using MiddlewareGraph.Core;

namespace MiddlewareGraph.Introspection;

/// <summary>
/// Classifies middleware into Framework, ThirdParty, or Application categories
/// based on the assembly that defines it.
/// </summary>
internal static class CategoryClassifier
{
    private static readonly string? EntryAssemblyName = Assembly.GetEntryAssembly()?.GetName().Name;

    private static readonly string[] FrameworkPrefixes =
    {
        "Microsoft.AspNetCore",
        "Microsoft.Extensions",
        "Microsoft.Net.Http",
        "System."
    };

    /// <summary>
    /// Classifies the middleware based on its assembly name.
    /// </summary>
    internal static MiddlewareCategory Classify(string? assemblyName)
    {
        if (string.IsNullOrEmpty(assemblyName))
            return MiddlewareCategory.Application;

        // Check if it's a framework assembly
        foreach (var prefix in FrameworkPrefixes)
        {
            if (assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return MiddlewareCategory.Framework;
        }

        // Check if it's the application assembly
        if (EntryAssemblyName is not null &&
            string.Equals(assemblyName, EntryAssemblyName, StringComparison.OrdinalIgnoreCase))
        {
            return MiddlewareCategory.Application;
        }

        // Everything else is third-party
        return MiddlewareCategory.ThirdParty;
    }
}
