using FluentAssertions;
using MiddlewareGraph.Metrics;
using Xunit;

namespace MiddlewareGraph.Tests.Metrics;

public class LatencyTrackerTests
{
    [Fact]
    public void Record_WhenDisabled_DoesNothing()
    {
        var tracker = new LatencyTracker(enabled: false, ringBufferSize: 64);
        tracker.Record(0, 1000);

        var metrics = tracker.GetMetrics(0, "Test");
        metrics.SampleCount.Should().Be(0);
    }

    [Fact]
    public void Record_WhenEnabled_CapturesSamples()
    {
        var tracker = new LatencyTracker(enabled: true, ringBufferSize: 64);
        tracker.Record(0, 10000);
        tracker.Record(0, 20000);
        tracker.Record(0, 30000);

        var metrics = tracker.GetMetrics(0, "TestMiddleware");
        metrics.SampleCount.Should().Be(3);
        metrics.MiddlewareName.Should().Be("TestMiddleware");
        metrics.Min.Should().BeLessThan(metrics.Max);
    }

    [Fact]
    public void GetAllMetrics_ReturnsMetricsPerMiddleware()
    {
        var tracker = new LatencyTracker(enabled: true, ringBufferSize: 64);
        tracker.Record(0, 1000);
        tracker.Record(1, 2000);
        tracker.Record(0, 1500);

        var middleware = new List<(int Index, string Name)>
        {
            (0, "First"),
            (1, "Second")
        };

        var metrics = tracker.GetAllMetrics(middleware);
        metrics.Should().HaveCount(2);
        metrics[0].MiddlewareName.Should().Be("First");
        metrics[0].SampleCount.Should().Be(2);
        metrics[1].MiddlewareName.Should().Be("Second");
        metrics[1].SampleCount.Should().Be(1);
    }

    [Fact]
    public void GetMetrics_NoSamples_ReturnsZeroes()
    {
        var tracker = new LatencyTracker(enabled: true, ringBufferSize: 64);

        var metrics = tracker.GetMetrics(0, "Empty");
        metrics.SampleCount.Should().Be(0);
        metrics.Min.Should().Be(TimeSpan.Zero);
        metrics.Max.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Enabled_ReflectsConfiguration()
    {
        var enabled = new LatencyTracker(enabled: true, ringBufferSize: 64);
        enabled.Enabled.Should().BeTrue();

        var disabled = new LatencyTracker(enabled: false, ringBufferSize: 64);
        disabled.Enabled.Should().BeFalse();
    }
}
