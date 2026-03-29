using MiddlewareGraph.Core;

namespace MiddlewareGraph.Diff;

/// <summary>
/// A portable snapshot of a middleware pipeline that can be serialized,
/// stored, and compared across environments.
/// </summary>
public sealed class PipelineSnapshot
{
    /// <summary>
    /// When this snapshot was taken.
    /// </summary>
    public DateTime Timestamp { get; init; }

    /// <summary>
    /// Environment name (e.g., "Development", "Staging", "Production").
    /// </summary>
    public string? Environment { get; init; }

    /// <summary>
    /// Machine name where the snapshot was taken.
    /// </summary>
    public string? MachineName { get; init; }

    /// <summary>
    /// The middleware entries in the snapshot.
    /// </summary>
    public IReadOnlyList<SnapshotEntry> Entries { get; init; } = Array.Empty<SnapshotEntry>();

    /// <summary>
    /// Creates a snapshot from the current pipeline.
    /// </summary>
    public static PipelineSnapshot Create(IReadOnlyList<MiddlewareDescriptor> pipeline, string? environment = null)
    {
        return new PipelineSnapshot
        {
            Timestamp = DateTime.UtcNow,
            Environment = environment ?? System.Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            MachineName = System.Environment.MachineName,
            Entries = pipeline.Select(d => new SnapshotEntry
            {
                Order = d.Order,
                DisplayName = d.DisplayName,
                FullTypeName = d.FullTypeName,
                AssemblyName = d.AssemblyName,
                Category = d.Category.ToString(),
                IsBranch = d.IsBranch
            }).ToList()
        };
    }
}

/// <summary>
/// A single entry in a pipeline snapshot.
/// </summary>
public sealed class SnapshotEntry
{
    public int Order { get; init; }
    public string DisplayName { get; init; } = "";
    public string? FullTypeName { get; init; }
    public string? AssemblyName { get; init; }
    public string Category { get; init; } = "";
    public bool IsBranch { get; init; }
}
