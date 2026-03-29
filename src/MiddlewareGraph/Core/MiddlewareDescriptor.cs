using System.Text.Json.Serialization;

namespace MiddlewareGraph.Core;

/// <summary>
/// Describes a single middleware component in the pipeline.
/// </summary>
public sealed class MiddlewareDescriptor
{
    /// <summary>
    /// Zero-based position in the pipeline registration order.
    /// </summary>
    public int Order { get; init; }

    /// <summary>
    /// Human-readable display name (e.g. "AuthenticationMiddleware").
    /// </summary>
    public string DisplayName { get; init; } = "Unknown";

    /// <summary>
    /// Fully qualified type name of the middleware, if available.
    /// </summary>
    public string? FullTypeName { get; init; }

    /// <summary>
    /// Assembly that defines this middleware.
    /// </summary>
    public string? AssemblyName { get; init; }

    /// <summary>
    /// Classification: Framework, ThirdParty, or Application.
    /// </summary>
    public MiddlewareCategory Category { get; init; }

    /// <summary>
    /// True if this entry represents a pipeline branch (Map/MapWhen).
    /// </summary>
    public bool IsBranch { get; init; }

    /// <summary>
    /// The path prefix for Map() branches (e.g. "/api").
    /// </summary>
    public string? BranchPath { get; init; }

    /// <summary>
    /// Child middleware descriptors within this branch.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<MiddlewareDescriptor>? BranchChildren { get; init; }

    /// <summary>
    /// Time taken to register this middleware at startup (ticks).
    /// </summary>
    public long RegistrationTimeTicks { get; init; }
}
