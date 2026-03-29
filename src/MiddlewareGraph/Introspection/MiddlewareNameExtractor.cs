using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace MiddlewareGraph.Introspection;

/// <summary>
/// Extracts human-readable middleware names from delegate instances.
/// Uses reflection at startup time only — never at request time.
/// </summary>
internal static class MiddlewareNameExtractor
{
    /// <summary>
    /// Extracts the middleware type name from a Use() delegate.
    /// </summary>
    internal static (string DisplayName, string? FullTypeName, string? AssemblyName) Extract(
        Func<RequestDelegate, RequestDelegate> middleware)
    {
        // Strategy 1: Check if the delegate's target contains a captured middleware Type.
        // UseMiddleware<T>() stores the type in a closure field.
        if (middleware.Target is not null)
        {
            var targetType = middleware.Target.GetType();
            foreach (var field in targetType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.FieldType == typeof(Type))
                {
                    var typeValue = field.GetValue(middleware.Target) as Type;
                    if (typeValue is not null)
                    {
                        return (
                            CleanTypeName(typeValue.Name),
                            typeValue.FullName,
                            typeValue.Assembly.GetName().Name);
                    }
                }
            }

            // Strategy 2: Check for IMiddleware implementations captured as type references.
            foreach (var field in targetType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.FieldType == typeof(Type[]))
                {
                    var types = field.GetValue(middleware.Target) as Type[];
                    if (types is { Length: > 0 })
                    {
                        var first = types[0];
                        return (
                            CleanTypeName(first.Name),
                            first.FullName,
                            first.Assembly.GetName().Name);
                    }
                }
            }
        }

        // Strategy 3: Inspect the delegate method's declaring type.
        var method = middleware.Method;
        var declaringType = method.DeclaringType;

        if (declaringType is not null)
        {
            // If the declaring type is a well-known ASP.NET Core extension class,
            // try to extract the middleware name from the method name.
            var declaringName = declaringType.FullName ?? declaringType.Name;

            if (IsCompilerGenerated(declaringName))
            {
                // Compiler-generated closure — extract the outer class name.
                var cleanName = ExtractOuterTypeName(declaringName);
                if (cleanName is not null)
                {
                    return (cleanName, declaringType.FullName, declaringType.Assembly.GetName().Name);
                }
            }

            // Check if it is a known extension method pattern like "UseXxx"
            if (method.Name.StartsWith("Use", StringComparison.Ordinal) ||
                method.Name.Contains("Middleware", StringComparison.OrdinalIgnoreCase))
            {
                var name = method.Name.Replace("Use", "");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return (name + "Middleware", declaringType.FullName, declaringType.Assembly.GetName().Name);
                }
            }

            return (
                CleanTypeName(declaringType.Name),
                declaringType.FullName,
                declaringType.Assembly.GetName().Name);
        }

        // Strategy 4: Use the method name as a last resort.
        return (method.Name, null, null);
    }

    private static string CleanTypeName(string name)
    {
        // Remove generic arity suffix (e.g., `1)
        var backtickIndex = name.IndexOf('`');
        if (backtickIndex > 0)
            name = name[..backtickIndex];

        return name;
    }

    private static bool IsCompilerGenerated(string typeName)
    {
        return typeName.Contains("<>c__DisplayClass", StringComparison.Ordinal) ||
               typeName.Contains("+<>c", StringComparison.Ordinal) ||
               typeName.Contains("<<", StringComparison.Ordinal);
    }

    private static string? ExtractOuterTypeName(string compilerGeneratedName)
    {
        // Pattern: Namespace.OuterType+<>c__DisplayClass0_0
        var plusIndex = compilerGeneratedName.IndexOf('+');
        if (plusIndex > 0)
        {
            var dotIndex = compilerGeneratedName.LastIndexOf('.', plusIndex);
            if (dotIndex >= 0)
                return compilerGeneratedName[(dotIndex + 1)..plusIndex];
            return compilerGeneratedName[..plusIndex];
        }

        return null;
    }
}
