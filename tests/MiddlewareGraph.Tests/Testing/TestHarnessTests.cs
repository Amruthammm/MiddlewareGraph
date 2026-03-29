using FluentAssertions;
using Microsoft.AspNetCore.Http;
using MiddlewareGraph.Testing;
using Xunit;

namespace MiddlewareGraph.Tests.Testing;

// Sample middleware for testing
public class SampleMiddleware
{
    private readonly RequestDelegate _next;

    public SampleMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers.Append("X-Sample", "true");
        await _next(context);
    }
}

public class ShortCircuitMiddleware
{
    private readonly RequestDelegate _next;

    public ShortCircuitMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path == "/blocked")
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask; // Short-circuit — don't call _next
        }
        return _next(context);
    }
}

public class TestHarnessTests
{
    [Fact]
    public async Task For_SimpleMiddleware_ExecutesSuccessfully()
    {
        await using var runner = MiddlewareTestHarness
            .For<SampleMiddleware>()
            .Build();

        var context = await runner.SendAsync();

        context.Response.Headers["X-Sample"].ToString().Should().Be("true");
    }

    [Fact]
    public async Task For_ShortCircuitMiddleware_DoesNotCallNext()
    {
        bool nextCalled = false;

        await using var runner = MiddlewareTestHarness
            .For<ShortCircuitMiddleware>()
            .WithNext(ctx =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            })
            .WithRequest(ctx => ctx.Request.Path = "/blocked")
            .Build();

        var context = await runner.SendAsync();

        context.Response.StatusCode.Should().Be(403);
        nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task For_ShortCircuitMiddleware_PassesThrough_WhenPathDoesntMatch()
    {
        bool nextCalled = false;

        await using var runner = MiddlewareTestHarness
            .For<ShortCircuitMiddleware>()
            .WithNext(ctx =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            })
            .WithRequest(ctx => ctx.Request.Path = "/allowed")
            .Build();

        var context = await runner.SendAsync();

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_WithMethodAndPath_ConfiguresRequest()
    {
        await using var runner = MiddlewareTestHarness
            .For<SampleMiddleware>()
            .Build();

        var context = await runner.SendAsync(HttpMethod.Post, "/api/test");

        context.Request.Method.Should().Be("POST");
        context.Request.Path.Value.Should().Be("/api/test");
    }

    [Fact]
    public async Task WithPassthroughNext_WorksCorrectly()
    {
        await using var runner = MiddlewareTestHarness
            .For<SampleMiddleware>()
            .WithPassthroughNext()
            .Build();

        var context = await runner.SendAsync();

        context.Response.Headers["X-Sample"].ToString().Should().Be("true");
    }

    [Fact]
    public async Task WithThrowingNext_PropagatesException()
    {
        await using var runner = MiddlewareTestHarness
            .For<SampleMiddleware>()
            .WithThrowingNext(new InvalidOperationException("Test exception"))
            .Build();

        var act = async () => await runner.SendAsync();
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Test exception");
    }
}
