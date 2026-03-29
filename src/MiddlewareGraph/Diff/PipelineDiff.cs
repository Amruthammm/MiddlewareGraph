namespace MiddlewareGraph.Diff;

/// <summary>
/// Compares two pipeline snapshots and produces a diff showing
/// added, removed, and reordered middleware.
/// </summary>
public static class PipelineDiff
{
    /// <summary>
    /// Compares two snapshots and returns the differences.
    /// </summary>
    public static PipelineDiffResult Compare(PipelineSnapshot baseline, PipelineSnapshot target)
    {
        var baselineNames = baseline.Entries.Select(e => e.DisplayName).ToList();
        var targetNames = target.Entries.Select(e => e.DisplayName).ToList();

        var baselineSet = new HashSet<string>(baselineNames);
        var targetSet = new HashSet<string>(targetNames);

        var added = targetNames.Where(n => !baselineSet.Contains(n)).ToList();
        var removed = baselineNames.Where(n => !targetSet.Contains(n)).ToList();

        // Find reordered items (present in both but at different positions)
        var reordered = new List<ReorderedEntry>();
        var commonItems = baselineNames.Where(n => targetSet.Contains(n)).ToList();

        foreach (var item in commonItems)
        {
            var baseIndex = baselineNames.IndexOf(item);
            var targetIndex = targetNames.IndexOf(item);
            if (baseIndex != targetIndex)
            {
                reordered.Add(new ReorderedEntry
                {
                    Name = item,
                    BaselinePosition = baseIndex,
                    TargetPosition = targetIndex
                });
            }
        }

        return new PipelineDiffResult
        {
            BaselineEnvironment = baseline.Environment,
            TargetEnvironment = target.Environment,
            BaselineTimestamp = baseline.Timestamp,
            TargetTimestamp = target.Timestamp,
            Added = added,
            Removed = removed,
            Reordered = reordered,
            BaselineCount = baseline.Entries.Count,
            TargetCount = target.Entries.Count
        };
    }
}

/// <summary>
/// Result of comparing two pipeline snapshots.
/// </summary>
public sealed class PipelineDiffResult
{
    public string? BaselineEnvironment { get; init; }
    public string? TargetEnvironment { get; init; }
    public DateTime BaselineTimestamp { get; init; }
    public DateTime TargetTimestamp { get; init; }
    public IReadOnlyList<string> Added { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Removed { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ReorderedEntry> Reordered { get; init; } = Array.Empty<ReorderedEntry>();
    public int BaselineCount { get; init; }
    public int TargetCount { get; init; }

    /// <summary>
    /// True if the pipelines are identical in composition and order.
    /// </summary>
    public bool AreIdentical => Added.Count == 0 && Removed.Count == 0 && Reordered.Count == 0;
}

/// <summary>
/// A middleware that exists in both pipelines but at different positions.
/// </summary>
public sealed class ReorderedEntry
{
    public string Name { get; init; } = "";
    public int BaselinePosition { get; init; }
    public int TargetPosition { get; init; }
}
