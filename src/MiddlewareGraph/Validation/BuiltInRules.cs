namespace MiddlewareGraph.Validation;

/// <summary>
/// Factory for built-in pipeline ordering rules based on ASP.NET Core best practices.
/// </summary>
internal static class BuiltInRules
{
    /// <summary>
    /// Returns all built-in rules.
    /// </summary>
    public static IReadOnlyList<IPipelineRule> GetAll()
    {
        return new IPipelineRule[]
        {
            AuthenticationBeforeAuthorization(),
            CorsBeforeRouting(),
            RoutingBeforeEndpoints(),
            ExceptionHandlerEarly(),
            HttpsRedirectionEarly()
        };
    }

    /// <summary>
    /// Authentication must come before Authorization.
    /// Putting Authorization before Authentication silently breaks security.
    /// </summary>
    public static IPipelineRule AuthenticationBeforeAuthorization() =>
        new OrderingRule(
            "Microsoft.AspNetCore.Authentication.AuthenticationMiddleware",
            "Microsoft.AspNetCore.Authorization.AuthorizationMiddleware",
            "Authentication",
            "Authorization");

    /// <summary>
    /// CORS must come before Routing.
    /// CORS preflight requests need to be handled before routing.
    /// </summary>
    public static IPipelineRule CorsBeforeRouting() =>
        new OrderingRule(
            "Microsoft.AspNetCore.Cors.Infrastructure.CorsMiddleware",
            "Microsoft.AspNetCore.Routing.EndpointRoutingMiddleware",
            "Cors",
            "Routing");

    /// <summary>
    /// UseRouting must come before UseEndpoints.
    /// </summary>
    public static IPipelineRule RoutingBeforeEndpoints() =>
        new OrderingRule(
            "Microsoft.AspNetCore.Routing.EndpointRoutingMiddleware",
            "Microsoft.AspNetCore.Routing.EndpointMiddleware",
            "Routing",
            "Endpoints");

    /// <summary>
    /// Exception handler should be among the first middleware.
    /// </summary>
    public static IPipelineRule ExceptionHandlerEarly() =>
        new PositionRule(
            "Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware",
            "ExceptionHandler",
            PositionRule.Position.WithinTop,
            maxPosition: 5);

    /// <summary>
    /// HTTPS redirection should be early in the pipeline.
    /// </summary>
    public static IPipelineRule HttpsRedirectionEarly() =>
        new PositionRule(
            "Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware",
            "HttpsRedirection",
            PositionRule.Position.WithinTop,
            maxPosition: 5);
}
