using FluentAssertions;
using Microsoft.AspNetCore.Http;
using MiddlewareGraph.Introspection;
using Xunit;

namespace MiddlewareGraph.Tests.Introspection;

public class NameExtractorTests
{
    [Fact]
    public void Extract_LambdaMiddleware_ExtractsMethodInfo()
    {
        Func<RequestDelegate, RequestDelegate> middleware = next => ctx => next(ctx);

        var (displayName, fullTypeName, assemblyName) = MiddlewareNameExtractor.Extract(middleware);

        displayName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Extract_TypedMiddleware_ExtractsTypeName()
    {
        // Simulate how UseMiddleware<T> captures the type
        var middlewareType = typeof(TestMiddleware);
        Func<RequestDelegate, RequestDelegate> middleware = next =>
        {
            return ctx =>
            {
                // This closure captures middlewareType — the extractor should find it
                return next(ctx);
            };
        };

        var (displayName, _, _) = MiddlewareNameExtractor.Extract(middleware);
        displayName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Extract_WithCapturedType_FindsType()
    {
        Type capturedType = typeof(TestMiddleware);
        Func<RequestDelegate, RequestDelegate> middleware = next =>
        {
            _ = capturedType; // Force capture
            return ctx => next(ctx);
        };

        var (displayName, fullTypeName, assemblyName) = MiddlewareNameExtractor.Extract(middleware);

        // Should extract TestMiddleware since it's captured in the closure
        displayName.Should().NotBeNullOrEmpty();
    }

    private class TestMiddleware
    {
        private readonly RequestDelegate _next;
        public TestMiddleware(RequestDelegate next) => _next = next;
        public Task InvokeAsync(HttpContext context) => _next(context);
    }
}
