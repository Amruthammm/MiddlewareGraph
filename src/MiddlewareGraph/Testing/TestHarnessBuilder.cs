using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace MiddlewareGraph.Testing;

/// <summary>
/// Fluent builder for configuring middleware isolation tests.
/// </summary>
/// <typeparam name="TMiddleware">The middleware type to test.</typeparam>
public sealed class TestHarnessBuilder<TMiddleware> where TMiddleware : class
{
    private Action<IServiceCollection>? _configureServices;
    private Action<HttpContext>? _configureRequest;
    private RequestDelegate? _next;
    private object[]? _constructorArgs;

    /// <summary>
    /// Configures services available to the middleware via DI.
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithServices(Action<IServiceCollection> configure)
    {
        _configureServices = configure;
        return this;
    }

    /// <summary>
    /// Configures the HTTP request that will be sent through the middleware.
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithRequest(Action<HttpContext> configure)
    {
        _configureRequest = configure;
        return this;
    }

    /// <summary>
    /// Sets a custom "next" delegate. Use to test how the middleware interacts with the next component.
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithNext(RequestDelegate next)
    {
        _next = next;
        return this;
    }

    /// <summary>
    /// Sets the "next" delegate to do nothing (returns 200 OK by default).
    /// Useful for testing middleware that passes through.
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithPassthroughNext()
    {
        _next = ctx => Task.CompletedTask;
        return this;
    }

    /// <summary>
    /// Sets the "next" delegate to throw an exception.
    /// Useful for testing error-handling middleware.
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithThrowingNext(Exception exception)
    {
        _next = _ => throw exception;
        return this;
    }

    /// <summary>
    /// Provides additional constructor arguments for the middleware (beyond RequestDelegate and DI services).
    /// </summary>
    public TestHarnessBuilder<TMiddleware> WithConstructorArgs(params object[] args)
    {
        _constructorArgs = args;
        return this;
    }

    /// <summary>
    /// Builds the test harness, ready to execute requests.
    /// </summary>
    public TestHarnessRunner Build()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        _configureServices?.Invoke(services);

        var next = _next ?? (ctx => Task.CompletedTask);
        var serviceProvider = services.BuildServiceProvider();

        return new TestHarnessRunner(
            typeof(TMiddleware),
            serviceProvider,
            next,
            _configureRequest,
            _constructorArgs);
    }
}
