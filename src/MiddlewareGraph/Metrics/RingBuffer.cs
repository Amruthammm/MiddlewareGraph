namespace MiddlewareGraph.Metrics;

/// <summary>
/// Lock-free ring buffer for high-throughput latency sampling.
/// Uses Interlocked.Increment for the write index and power-of-2 sizing
/// for branchless modulo via bitwise AND.
/// </summary>
/// <typeparam name="T">The value type to store.</typeparam>
internal sealed class RingBuffer<T> where T : struct
{
    private readonly T[] _buffer;
    private readonly int _mask;
    private long _writeIndex;

    /// <summary>
    /// Creates a ring buffer. Size is rounded up to the next power of 2.
    /// </summary>
    public RingBuffer(int requestedSize)
    {
        int size = RoundUpToPowerOfTwo(Math.Max(requestedSize, 2));
        _buffer = new T[size];
        _mask = size - 1;
        _writeIndex = -1;
    }

    /// <summary>
    /// The capacity of the buffer.
    /// </summary>
    public int Capacity => _buffer.Length;

    /// <summary>
    /// The total number of writes (may exceed capacity).
    /// </summary>
    public long TotalWrites => Interlocked.Read(ref _writeIndex) + 1;

    /// <summary>
    /// Writes an item to the buffer. Lock-free and safe for concurrent writers.
    /// </summary>
    public void Write(T item)
    {
        long index = Interlocked.Increment(ref _writeIndex);
        _buffer[index & _mask] = item;
    }

    /// <summary>
    /// Takes a snapshot of the current buffer contents.
    /// Returns items in write order (oldest first).
    /// </summary>
    public T[] Snapshot()
    {
        long currentIndex = Interlocked.Read(ref _writeIndex);
        if (currentIndex < 0)
            return Array.Empty<T>();

        long count = Math.Min(currentIndex + 1, _buffer.Length);
        var result = new T[count];

        long startIndex = currentIndex + 1 - count;
        for (long i = 0; i < count; i++)
        {
            result[i] = _buffer[(startIndex + i) & _mask];
        }

        return result;
    }

    private static int RoundUpToPowerOfTwo(int value)
    {
        value--;
        value |= value >> 1;
        value |= value >> 2;
        value |= value >> 4;
        value |= value >> 8;
        value |= value >> 16;
        value++;
        return value;
    }
}
