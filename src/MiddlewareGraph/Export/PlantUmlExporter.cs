using System.Text;
using MiddlewareGraph.Core;

namespace MiddlewareGraph.Export;

/// <summary>
/// Exports the middleware pipeline as a PlantUML activity diagram.
/// </summary>
public static class PlantUmlExporter
{
    /// <summary>
    /// Exports the pipeline as PlantUML activity diagram syntax.
    /// </summary>
    public static string Export(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@startuml MiddlewarePipeline");
        sb.AppendLine("title Middleware Pipeline");
        sb.AppendLine();
        sb.AppendLine("start");
        sb.AppendLine(":HTTP Request;");
        sb.AppendLine();

        foreach (var item in pipeline)
        {
            if (item.IsBranch)
            {
                sb.AppendLine($"if ({Escape(item.BranchPath ?? "condition")}) then (match)");

                if (item.BranchChildren is { Count: > 0 })
                {
                    foreach (var child in item.BranchChildren)
                    {
                        var color = CategoryColor(child.Category);
                        sb.AppendLine($"  {color}:{Escape(child.DisplayName)};");
                    }
                }

                sb.AppendLine("else (no match)");
                sb.AppendLine("endif");
            }
            else
            {
                var color = CategoryColor(item.Category);
                sb.AppendLine($"{color}:{Escape(item.DisplayName)}");
                sb.AppendLine($"  //[{item.Order}] {Escape(item.AssemblyName ?? "")}//{";"}");
            }

            sb.AppendLine();
        }

        sb.AppendLine(":HTTP Response;");
        sb.AppendLine("stop");
        sb.AppendLine();
        sb.AppendLine("legend right");
        sb.AppendLine("  |= Category |= Color |");
        sb.AppendLine("  | Framework | <#4488ff> Blue |");
        sb.AppendLine("  | Application | <#44bb66> Green |");
        sb.AppendLine("  | Third-Party | <#ff8844> Orange |");
        sb.AppendLine("endlegend");
        sb.AppendLine();
        sb.AppendLine("@enduml");

        return sb.ToString();
    }

    private static string CategoryColor(MiddlewareCategory category) => category switch
    {
        MiddlewareCategory.Framework => "#4488ff",
        MiddlewareCategory.Application => "#44bb66",
        MiddlewareCategory.ThirdParty => "#ff8844",
        _ => "#4488ff"
    };

    private static string Escape(string value) =>
        value.Replace(";", ",").Replace("\n", " ");
}
