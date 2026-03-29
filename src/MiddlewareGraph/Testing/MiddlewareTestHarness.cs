namespace MiddlewareGraph.Testing;

/// <summary>
/// Entry point for testing middleware in isolation.
/// No TestServer required — pure in-memory pipeline.
/// </summary>
/// <example>
/// <code>
/// var result = await MiddlewareTestHarness
///     .For&lt;MyMiddleware&gt;()
///     .WithServices(services => services.AddSingleton&lt;IDep, MockDep&gt;())
///     .WithRequest(ctx => ctx.Request.Path = "/test")
///     .Build()
///     .SendAsync();
/// Assert.Equal(200, result.Response.StatusCode);
/// </code>
/// </example>
public static class MiddlewareTestHarness
{
    /// <summary>
    /// Creates a test harness builder for the specified middleware type.
    /// </summary>
    /// <typeparam name="TMiddleware">The middleware class to test.</typeparam>
    public static TestHarnessBuilder<TMiddleware> For<TMiddleware>() where TMiddleware : class
    {
        return new TestHarnessBuilder<TMiddleware>();
    }
}
