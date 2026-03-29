namespace MiddlewareGraph.Core;

/// <summary>
/// Classifies middleware by its origin.
/// </summary>
public enum MiddlewareCategory
{
    /// <summary>
    /// Built-in ASP.NET Core framework middleware (Microsoft.AspNetCore.* / Microsoft.Extensions.*).
    /// </summary>
    Framework,

    /// <summary>
    /// Middleware from third-party NuGet packages.
    /// </summary>
    ThirdParty,

    /// <summary>
    /// Application-defined custom middleware.
    /// </summary>
    Application
}
