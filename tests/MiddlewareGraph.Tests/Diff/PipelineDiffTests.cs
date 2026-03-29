using FluentAssertions;
using MiddlewareGraph.Core;
using MiddlewareGraph.Diff;
using Xunit;

namespace MiddlewareGraph.Tests.Diff;

public class PipelineDiffTests
{
    [Fact]
    public void Compare_IdenticalPipelines_AreIdentical()
    {
        var pipeline = CreatePipeline("Auth", "Routing", "Endpoints");
        var baseline = PipelineSnapshot.Create(pipeline, "Dev");
        var target = PipelineSnapshot.Create(pipeline, "Staging");

        var diff = PipelineDiff.Compare(baseline, target);

        diff.AreIdentical.Should().BeTrue();
        diff.Added.Should().BeEmpty();
        diff.Removed.Should().BeEmpty();
        diff.Reordered.Should().BeEmpty();
    }

    [Fact]
    public void Compare_AddedMiddleware_Detected()
    {
        var baseline = PipelineSnapshot.Create(CreatePipeline("Auth", "Routing"), "Dev");
        var target = PipelineSnapshot.Create(CreatePipeline("Auth", "CORS", "Routing"), "Staging");

        var diff = PipelineDiff.Compare(baseline, target);

        diff.AreIdentical.Should().BeFalse();
        diff.Added.Should().Contain("CORS");
    }

    [Fact]
    public void Compare_RemovedMiddleware_Detected()
    {
        var baseline = PipelineSnapshot.Create(CreatePipeline("Auth", "CORS", "Routing"), "Dev");
        var target = PipelineSnapshot.Create(CreatePipeline("Auth", "Routing"), "Staging");

        var diff = PipelineDiff.Compare(baseline, target);

        diff.AreIdentical.Should().BeFalse();
        diff.Removed.Should().Contain("CORS");
    }

    [Fact]
    public void Compare_ReorderedMiddleware_Detected()
    {
        var baseline = PipelineSnapshot.Create(CreatePipeline("Auth", "CORS", "Routing"), "Dev");
        var target = PipelineSnapshot.Create(CreatePipeline("CORS", "Auth", "Routing"), "Staging");

        var diff = PipelineDiff.Compare(baseline, target);

        diff.AreIdentical.Should().BeFalse();
        diff.Reordered.Should().NotBeEmpty();
    }

    private static List<MiddlewareDescriptor> CreatePipeline(params string[] names)
    {
        return names.Select((n, i) => new MiddlewareDescriptor
        {
            Order = i,
            DisplayName = n,
            FullTypeName = n
        }).ToList();
    }
}
