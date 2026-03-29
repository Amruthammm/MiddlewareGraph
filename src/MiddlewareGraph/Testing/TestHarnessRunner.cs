using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace MiddlewareGraph.Testing;

/// <summary>
/// Executes middleware in isolation with a configured HttpContext.
/// </summary>
public sealed class TestHarnessRunner : IAsyncDisposable
{
    private readonly Type _middlewareType;
    private readonly ServiceProvider _serviceProvider;
    private readonly RequestDelegate _next;
    private readonly Action<HttpContext>? _configureRequest;
    private readonly object[]? _constructorArgs;

    internal TestHarnessRunner(
        Type middlewareType,
        ServiceProvider serviceProvider,
        RequestDelegate next,
        Action<HttpContext>? configureRequest,
        object[]? constructorArgs)
    {
        _middlewareType = middlewareType;
        _serviceProvider = serviceProvider;
        _next = next;
        _configureRequest = configureRequest;
        _constructorArgs = constructorArgs;
    }

    /// <summary>
    /// Sends a request through the middleware and returns the resulting HttpContext.
    /// </summary>
    public async Task<HttpContext> SendAsync()
    {
        return await SendAsync(null);
    }

    /// <summary>
    /// Sends a request through the middleware with additional per-request configuration.
    /// </summary>
    public async Task<HttpContext> SendAsync(Action<HttpContext>? configureRequest)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = _serviceProvider
        };

        // Set up a response body we can read later
        context.Response.Body = new MemoryStream();

        // Apply builder-level request configuration
        _configureRequest?.Invoke(context);

        // Apply per-call request configuration
        configureRequest?.Invoke(context);

        // Create the middleware instance
        var middleware = CreateMiddleware();
        var invokeMethod = FindInvokeMethod();

        // Build parameters for InvokeAsync (HttpContext + any DI parameters)
        var parameters = BuildInvokeParameters(invokeMethod, context);

        // Execute
        var result = invokeMethod.Invoke(middleware, parameters);
        if (result is Task task)
            await task;

        // Reset response body position for reading
        if (context.Response.Body.CanSeek)
            context.Response.Body.Position = 0;

        return context;
    }

    /// <summary>
    /// Sends a request with a specific HTTP method and path.
    /// </summary>
    public async Task<HttpContext> SendAsync(HttpMethod method, string path)
    {
        return await SendAsync(ctx =>
        {
            ctx.Request.Method = method.Method;
            ctx.Request.Path = path;
        });
    }

    private object CreateMiddleware()
    {
        // Try convention-based middleware: constructor takes (RequestDelegate, ..., DI services)
        var constructors = _middlewareType.GetConstructors();
        if (constructors.Length == 0)
            throw new InvalidOperationException(
                $"Middleware type '{_middlewareType.Name}' has no public constructors.");

        var ctor = constructors[0]; // Use the first public constructor
        var ctorParams = ctor.GetParameters();
        var args = new List<object>();

        foreach (var param in ctorParams)
        {
            if (param.ParameterType == typeof(RequestDelegate))
            {
                args.Add(_next);
            }
            else if (_constructorArgs is not null &&
                     _constructorArgs.Any(a => param.ParameterType.IsInstanceOfType(a)))
            {
                args.Add(_constructorArgs.First(a => param.ParameterType.IsInstanceOfType(a)));
            }
            else
            {
                var service = _serviceProvider.GetService(param.ParameterType);
                if (service is not null)
                {
                    args.Add(service);
                }
                else if (param.HasDefaultValue)
                {
                    args.Add(param.DefaultValue!);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Cannot resolve constructor parameter '{param.Name}' of type '{param.ParameterType.Name}' " +
                        $"for middleware '{_middlewareType.Name}'. " +
                        $"Register it with WithServices() or provide it with WithConstructorArgs().");
                }
            }
        }

        return ctor.Invoke(args.ToArray());
    }

    private MethodInfo FindInvokeMethod()
    {
        // ASP.NET Core convention: InvokeAsync or Invoke
        var method = _middlewareType.GetMethod("InvokeAsync",
            BindingFlags.Instance | BindingFlags.Public);

        method ??= _middlewareType.GetMethod("Invoke",
            BindingFlags.Instance | BindingFlags.Public);

        if (method is null)
            throw new InvalidOperationException(
                $"Middleware '{_middlewareType.Name}' does not have a public 'InvokeAsync' or 'Invoke' method.");

        return method;
    }

    private object[] BuildInvokeParameters(MethodInfo invokeMethod, HttpContext context)
    {
        var parameters = invokeMethod.GetParameters();
        var args = new object[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].ParameterType == typeof(HttpContext))
            {
                args[i] = context;
            }
            else
            {
                // Resolve from DI (method injection)
                var service = _serviceProvider.GetService(parameters[i].ParameterType);
                args[i] = service ?? throw new InvalidOperationException(
                    $"Cannot resolve InvokeAsync parameter '{parameters[i].Name}' of type " +
                    $"'{parameters[i].ParameterType.Name}' from DI. Register it with WithServices().");
            }
        }

        return args;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }
}
