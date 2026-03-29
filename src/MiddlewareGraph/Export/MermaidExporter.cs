using System.Text;
using MiddlewareGraph.Core;

namespace MiddlewareGraph.Export;

/// <summary>
/// Exports the middleware pipeline as a Mermaid flowchart diagram.
/// Output can be pasted into GitHub markdown, Notion, or any Mermaid renderer.
/// </summary>
public static class MermaidExporter
{
    /// <summary>
    /// Exports the pipeline as Mermaid flowchart syntax.
    /// </summary>
    public static string Export(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        var sb = new StringBuilder();
        sb.AppendLine("graph TD");

        // Style definitions
        sb.AppendLine("    classDef framework fill:#0d419d,stroke:#388bfd,color:#79c0ff");
        sb.AppendLine("    classDef application fill:#0e4429,stroke:#3fb950,color:#3fb950");
        sb.AppendLine("    classDef thirdparty fill:#4a2800,stroke:#f0883e,color:#f0883e");
        sb.AppendLine("    classDef branch fill:#341a44,stroke:#d2a8ff,color:#d2a8ff");
        sb.AppendLine();

        // Entry point
        sb.AppendLine("    REQUEST([\"HTTP Request\"]) --> M0");
        sb.AppendLine();

        for (int i = 0; i < pipeline.Count; i++)
        {
            var item = pipeline[i];
            var nodeId = $"M{item.Order}";
            var nextNodeId = i < pipeline.Count - 1 ? $"M{pipeline[i + 1].Order}" : "RESPONSE";

            if (item.IsBranch)
            {
                sb.AppendLine($"    {nodeId}{{\"{Escape(item.DisplayName)}\"}}");
                sb.AppendLine($"    {nodeId}:::branch");

                // Branch children
                if (item.BranchChildren is { Count: > 0 })
                {
                    var branchFirst = $"B{item.Order}_0";
                    sb.AppendLine($"    {nodeId} -->|\"match\"| {branchFirst}");

                    for (int j = 0; j < item.BranchChildren.Count; j++)
                    {
                        var child = item.BranchChildren[j];
                        var childId = $"B{item.Order}_{j}";
                        var childNext = j < item.BranchChildren.Count - 1
                            ? $"B{item.Order}_{j + 1}"
                            : "RESPONSE";

                        sb.AppendLine($"    {childId}[\"{Escape(child.DisplayName)}\"]");
                        sb.AppendLine($"    {childId}:::{CategoryClass(child.Category)}");

                        if (j < item.BranchChildren.Count - 1)
                            sb.AppendLine($"    {childId} --> {childNext}");
                        else
                            sb.AppendLine($"    {childId} --> RESPONSE");
                    }

                    sb.AppendLine($"    {nodeId} -->|\"no match\"| {nextNodeId}");
                }
                else
                {
                    sb.AppendLine($"    {nodeId} --> {nextNodeId}");
                }
            }
            else
            {
                sb.AppendLine($"    {nodeId}[\"{Escape(item.DisplayName)}\"]");
                sb.AppendLine($"    {nodeId}:::{CategoryClass(item.Category)}");
                sb.AppendLine($"    {nodeId} --> {nextNodeId}");
            }

            sb.AppendLine();
        }

        sb.AppendLine("    RESPONSE([\"HTTP Response\"])");

        return sb.ToString();
    }

    private static string CategoryClass(MiddlewareCategory category) => category switch
    {
        MiddlewareCategory.Framework => "framework",
        MiddlewareCategory.Application => "application",
        MiddlewareCategory.ThirdParty => "thirdparty",
        _ => "framework"
    };

    private static string Escape(string value) =>
        value.Replace("\"", "&quot;").Replace("<", "&lt;").Replace(">", "&gt;");
}
