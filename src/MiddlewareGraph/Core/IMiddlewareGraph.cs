namespace MiddlewareGraph.Core;

/// <summary>
/// Provides read-only access to the captured middleware pipeline graph.
/// Register via <c>builder.Services.AddMiddlewareGraph()</c> and inject where needed.
/// </summary>
public interface IMiddlewareGraph
{
    /// <summary>
    /// All middleware in registration order (top-level only, branches nested).
    /// </summary>
    IReadOnlyList<MiddlewareDescriptor> Pipeline { get; }

    /// <summary>
    /// Flattened list of all middleware including branch children, in execution order.
    /// </summary>
    IReadOnlyList<MiddlewareDescriptor> FlattenedPipeline { get; }

    /// <summary>
    /// Gets all pipeline branches (Map/MapWhen entries).
    /// </summary>
    IReadOnlyList<MiddlewareDescriptor> GetBranches();

    /// <summary>
    /// Gets the pipeline as a tree for visualization.
    /// </summary>
    IReadOnlyList<PipelineNode> GetPipelineTree();

    /// <summary>
    /// Finds a middleware by its type. Returns null if not found.
    /// </summary>
    /// <typeparam name="T">The middleware type to search for.</typeparam>
    MiddlewareDescriptor? Find<T>() where T : class;

    /// <summary>
    /// Finds a middleware by type name (partial match, case-insensitive).
    /// </summary>
    MiddlewareDescriptor? Find(string typeName);

    /// <summary>
    /// Returns true if middleware A is registered before middleware B.
    /// </summary>
    /// <typeparam name="TBefore">The middleware that should appear first.</typeparam>
    /// <typeparam name="TAfter">The middleware that should appear after.</typeparam>
    bool IsBefore<TBefore, TAfter>() where TBefore : class where TAfter : class;

    /// <summary>
    /// Gets the total number of registered middleware (including branches).
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Exports the pipeline as a Mermaid flowchart diagram.
    /// </summary>
    string ExportMermaid();

    /// <summary>
    /// Exports the pipeline as a PlantUML activity diagram.
    /// </summary>
    string ExportPlantUml();
}
