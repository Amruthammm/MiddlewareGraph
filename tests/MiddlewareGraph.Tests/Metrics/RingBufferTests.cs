using FluentAssertions;
using MiddlewareGraph.Metrics;
using Xunit;

namespace MiddlewareGraph.Tests.Metrics;

public class RingBufferTests
{
    [Fact]
    public void Write_SingleItem_CanBeRead()
    {
        var buffer = new RingBuffer<int>(4);
        buffer.Write(42);

        var snapshot = buffer.Snapshot();
        snapshot.Should().ContainSingle().Which.Should().Be(42);
    }

    [Fact]
    public void Write_FillsBuffer_ReturnsAllItems()
    {
        var buffer = new RingBuffer<int>(4);
        buffer.Write(1);
        buffer.Write(2);
        buffer.Write(3);
        buffer.Write(4);

        var snapshot = buffer.Snapshot();
        snapshot.Should().HaveCount(4);
        snapshot.Should().BeEquivalentTo(new[] { 1, 2, 3, 4 });
    }

    [Fact]
    public void Write_OverflowsBuffer_OverwritesOldest()
    {
        var buffer = new RingBuffer<int>(4);
        for (int i = 1; i <= 6; i++)
            buffer.Write(i);

        var snapshot = buffer.Snapshot();
        snapshot.Should().HaveCount(4);
        snapshot.Should().BeEquivalentTo(new[] { 3, 4, 5, 6 });
    }

    [Fact]
    public void Capacity_RoundsUpToPowerOfTwo()
    {
        var buffer = new RingBuffer<int>(5);
        buffer.Capacity.Should().Be(8);

        var buffer2 = new RingBuffer<int>(16);
        buffer2.Capacity.Should().Be(16);

        var buffer3 = new RingBuffer<int>(3);
        buffer3.Capacity.Should().Be(4);
    }

    [Fact]
    public void Snapshot_EmptyBuffer_ReturnsEmptyArray()
    {
        var buffer = new RingBuffer<int>(4);
        buffer.Snapshot().Should().BeEmpty();
    }

    [Fact]
    public void TotalWrites_TracksCorrectly()
    {
        var buffer = new RingBuffer<int>(4);
        buffer.TotalWrites.Should().Be(0);

        buffer.Write(1);
        buffer.TotalWrites.Should().Be(1);

        for (int i = 0; i < 10; i++)
            buffer.Write(i);

        buffer.TotalWrites.Should().Be(11);
    }

    [Fact]
    public async Task ConcurrentWrites_DoNotCorrupt()
    {
        var buffer = new RingBuffer<int>(1024);
        var tasks = Enumerable.Range(0, 100)
            .Select(i => Task.Run(() =>
            {
                for (int j = 0; j < 100; j++)
                    buffer.Write(i * 100 + j);
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        buffer.TotalWrites.Should().Be(10000);
        var snapshot = buffer.Snapshot();
        snapshot.Should().HaveCount(1024);
    }
}
