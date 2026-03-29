namespace MiddlewareGraph.Core;

/// <summary>
/// Represents a node in the middleware pipeline tree.
/// Used for visualizing branched pipelines (Map/MapWhen).
/// </summary>
public sealed class PipelineNode
{
    /// <summary>
    /// The middleware descriptor at this node.
    /// </summary>
    public required MiddlewareDescriptor Descriptor { get; init; }

    /// <summary>
    /// Child nodes (for branched pipelines).
    /// </summary>
    public List<PipelineNode> Children { get; init; } = new();

    /// <summary>
    /// Depth in the pipeline tree (0 = root level).
    /// </summary>
    public int Depth { get; init; }
}
