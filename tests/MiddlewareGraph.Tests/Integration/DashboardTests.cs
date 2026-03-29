using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MiddlewareGraph.Tests.Integration;

public class DashboardTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DashboardTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
        });
    }

    [Fact]
    public async Task Dashboard_ReturnsHtml()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/middlewaregraph");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/html");

        var html = await response.Content.ReadAsStringAsync();
        html.Should().Contain("MiddlewareGraph");
        html.Should().Contain("Middleware Pipeline");
    }

    [Fact]
    public async Task JsonEndpoint_ReturnsPipeline()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/middlewaregraph/json");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");

        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("pipeline");
        json.Should().Contain("count");
    }

    [Fact]
    public async Task MetricsEndpoint_ReturnsMetrics()
    {
        var client = _factory.CreateClient();

        // Make a few requests first to generate metrics
        await client.GetAsync("/api/hello");
        await client.GetAsync("/api/hello");

        var response = await client.GetAsync("/middlewaregraph/metrics");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("metrics");
    }

    [Fact]
    public async Task MermaidEndpoint_ReturnsMermaidSyntax()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/middlewaregraph/mermaid");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("graph TD");
    }

    [Fact]
    public async Task SnapshotEndpoint_ReturnsSnapshot()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/middlewaregraph/snapshot");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("entries");
        json.Should().Contain("timestamp");
    }

    [Fact]
    public async Task PipelineApi_ReturnsMiddlewareInfo()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/pipeline");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("totalMiddleware");
        json.Should().Contain("pipeline");
    }

    [Fact]
    public async Task RequestTracing_ResponseSucceeds()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/hello");

        // Request should succeed even with tracing enabled
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Hello from MiddlewareGraph");
    }
}
