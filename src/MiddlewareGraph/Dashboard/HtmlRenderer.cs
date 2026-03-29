using System.Diagnostics;
using System.Text;
using MiddlewareGraph.Core;
using MiddlewareGraph.Metrics;
using MiddlewareGraph.Options;
using MiddlewareGraph.Validation;

namespace MiddlewareGraph.Dashboard;

/// <summary>
/// Renders the MiddlewareGraph debug dashboard as pure HTML+CSS.
/// No JavaScript frameworks — just server-rendered HTML.
/// </summary>
internal static class HtmlRenderer
{
    public static string Render(
        MiddlewareGraphBuilder graphBuilder,
        LatencyTracker tracker,
        MiddlewareGraphOptions options)
    {
        var pipeline = graphBuilder.Pipeline;
        var middlewareList = pipeline.Select(d => (d.Order, d.DisplayName)).ToList();
        var allMetrics = tracker.GetAllMetrics(middlewareList);
        var engine = new RuleEngine(options.Validation.Rules.CustomRules);
        var violations = engine.GetViolations(pipeline);
        var startupTimings = StartupTimeTracker.GetStartupTimings(pipeline);

        var sb = new StringBuilder(8192);

        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        sb.AppendLine("<title>MiddlewareGraph — Pipeline Inspector</title>");
        RenderStyles(sb);
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");

        // Header
        sb.AppendLine("<header>");
        sb.AppendLine("<h1>MiddlewareGraph</h1>");
        sb.AppendLine("<p class=\"subtitle\">ASP.NET Core Middleware Pipeline Inspector</p>");
        sb.AppendLine("<nav>");
        sb.AppendLine("<a href=\"#pipeline\">Pipeline</a>");
        sb.AppendLine("<a href=\"#metrics\">Metrics</a>");
        sb.AppendLine("<a href=\"#validation\">Validation</a>");
        sb.AppendLine("<a href=\"#startup\">Startup</a>");
        sb.AppendLine("<a href=\"#export\">Export</a>");
        sb.AppendLine("</nav>");
        sb.AppendLine("</header>");
        sb.AppendLine("<main>");

        // Pipeline section
        RenderPipelineSection(sb, pipeline);

        // Metrics section
        RenderMetricsSection(sb, allMetrics, pipeline);

        // Validation section
        RenderValidationSection(sb, violations, engine.Validate(pipeline));

        // Startup timing section
        RenderStartupSection(sb, startupTimings);

        // Export section
        RenderExportSection(sb, options);

        sb.AppendLine("</main>");

        // Footer
        sb.AppendLine("<footer>");
        sb.AppendLine($"<p>Generated at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC | {pipeline.Count} middleware registered</p>");
        sb.AppendLine("<p>MiddlewareGraph v1.0.0 | <a href=\"https://github.com/Amruthammm/MiddlewareGraph\">GitHub</a></p>");
        sb.AppendLine("</footer>");

        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    private static void RenderStyles(StringBuilder sb)
    {
        sb.AppendLine("<style>");
        sb.AppendLine(@"
* { margin: 0; padding: 0; box-sizing: border-box; }
body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, monospace; background: #0d1117; color: #c9d1d9; line-height: 1.6; }
header { background: #161b22; border-bottom: 1px solid #30363d; padding: 1.5rem 2rem; }
h1 { color: #58a6ff; font-size: 1.5rem; font-weight: 600; }
.subtitle { color: #8b949e; font-size: 0.875rem; margin-top: 0.25rem; }
nav { margin-top: 1rem; display: flex; gap: 1rem; }
nav a { color: #58a6ff; text-decoration: none; padding: 0.25rem 0.75rem; border-radius: 6px; font-size: 0.875rem; }
nav a:hover { background: #1f2937; }
main { max-width: 1200px; margin: 2rem auto; padding: 0 2rem; }
section { margin-bottom: 2.5rem; }
h2 { color: #f0f6fc; font-size: 1.25rem; margin-bottom: 1rem; padding-bottom: 0.5rem; border-bottom: 1px solid #21262d; }
.pipeline-list { list-style: none; }
.pipeline-item { display: grid; grid-template-columns: 40px 1fr 150px 120px; gap: 1rem; align-items: center; padding: 0.75rem 1rem; border: 1px solid #21262d; border-radius: 6px; margin-bottom: 0.5rem; transition: border-color 0.2s; }
.pipeline-item:hover { border-color: #388bfd; }
.order { color: #8b949e; font-size: 0.875rem; font-weight: 600; text-align: center; }
.name { font-weight: 500; }
.assembly { color: #8b949e; font-size: 0.75rem; }
.badge { display: inline-block; padding: 0.15rem 0.5rem; border-radius: 12px; font-size: 0.7rem; font-weight: 600; text-transform: uppercase; }
.badge-framework { background: #0d419d; color: #79c0ff; }
.badge-application { background: #0e4429; color: #3fb950; }
.badge-thirdparty { background: #4a2800; color: #f0883e; }
.badge-branch { background: #341a44; color: #d2a8ff; }
.branch-children { margin-left: 2rem; border-left: 2px solid #30363d; padding-left: 1rem; margin-top: 0.5rem; }
.metrics-table { width: 100%; border-collapse: collapse; }
.metrics-table th { text-align: left; padding: 0.75rem; border-bottom: 2px solid #21262d; color: #8b949e; font-size: 0.75rem; text-transform: uppercase; }
.metrics-table td { padding: 0.75rem; border-bottom: 1px solid #21262d; font-size: 0.875rem; }
.metrics-table tr:hover { background: #161b22; }
.bar-container { width: 100px; height: 8px; background: #21262d; border-radius: 4px; overflow: hidden; display: inline-block; vertical-align: middle; margin-right: 8px; }
.bar { height: 100%; border-radius: 4px; }
.bar-fast { background: #3fb950; }
.bar-medium { background: #d29922; }
.bar-slow { background: #f85149; }
.violation { padding: 0.75rem 1rem; border-radius: 6px; margin-bottom: 0.5rem; }
.violation-critical { background: #3d1214; border: 1px solid #f85149; }
.violation-error { background: #3d1214; border: 1px solid #f85149; }
.violation-warning { background: #2d2000; border: 1px solid #d29922; }
.passed { color: #3fb950; }
.failed { color: #f85149; }
.health-healthy { color: #3fb950; }
.health-degraded { color: #d29922; }
.health-unhealthy { color: #f85149; }
.export-links { display: flex; gap: 1rem; flex-wrap: wrap; }
.export-link { display: inline-block; padding: 0.5rem 1rem; background: #21262d; border: 1px solid #30363d; border-radius: 6px; color: #58a6ff; text-decoration: none; font-size: 0.875rem; }
.export-link:hover { background: #30363d; }
footer { text-align: center; padding: 2rem; color: #484f58; font-size: 0.75rem; border-top: 1px solid #21262d; }
footer a { color: #58a6ff; text-decoration: none; }
details { margin-bottom: 0.5rem; }
summary { cursor: pointer; padding: 0.5rem; }
summary:hover { background: #161b22; border-radius: 6px; }
");
        sb.AppendLine("</style>");
    }

    private static void RenderPipelineSection(StringBuilder sb, IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        sb.AppendLine("<section id=\"pipeline\">");
        sb.AppendLine($"<h2>Middleware Pipeline ({pipeline.Count} registered)</h2>");
        sb.AppendLine("<p style=\"color:#8b949e;font-size:0.875rem;margin-bottom:1rem\">Request flows top → bottom. Response flows bottom → top.</p>");
        sb.AppendLine("<ol class=\"pipeline-list\">");

        foreach (var item in pipeline)
        {
            if (item.IsBranch)
            {
                RenderBranch(sb, item);
            }
            else
            {
                RenderPipelineItem(sb, item);
            }
        }

        sb.AppendLine("</ol>");
        sb.AppendLine("</section>");
    }

    private static void RenderPipelineItem(StringBuilder sb, MiddlewareDescriptor item)
    {
        var badgeClass = item.Category switch
        {
            MiddlewareCategory.Framework => "badge-framework",
            MiddlewareCategory.ThirdParty => "badge-thirdparty",
            MiddlewareCategory.Application => "badge-application",
            _ => "badge-framework"
        };

        sb.AppendLine("<li class=\"pipeline-item\">");
        sb.AppendLine($"  <span class=\"order\">{item.Order}</span>");
        sb.AppendLine($"  <span class=\"name\">{Encode(item.DisplayName)}<br><span class=\"assembly\">{Encode(item.AssemblyName ?? "unknown")}</span></span>");
        sb.AppendLine($"  <span class=\"badge {badgeClass}\">{item.Category}</span>");
        sb.AppendLine($"  <span class=\"assembly\">{Encode(item.FullTypeName ?? "")}</span>");
        sb.AppendLine("</li>");
    }

    private static void RenderBranch(StringBuilder sb, MiddlewareDescriptor branch)
    {
        sb.AppendLine("<li>");
        sb.AppendLine($"<details open>");
        sb.AppendLine($"<summary class=\"pipeline-item\">");
        sb.AppendLine($"  <span class=\"order\">{branch.Order}</span>");
        sb.AppendLine($"  <span class=\"name\">{Encode(branch.DisplayName)}</span>");
        sb.AppendLine($"  <span class=\"badge badge-branch\">Branch</span>");
        sb.AppendLine($"  <span class=\"assembly\">{Encode(branch.BranchPath ?? "")}</span>");
        sb.AppendLine($"</summary>");

        if (branch.BranchChildren is { Count: > 0 })
        {
            sb.AppendLine("<div class=\"branch-children\">");
            sb.AppendLine("<ol class=\"pipeline-list\">");
            foreach (var child in branch.BranchChildren)
            {
                RenderPipelineItem(sb, child);
            }
            sb.AppendLine("</ol>");
            sb.AppendLine("</div>");
        }

        sb.AppendLine("</details>");
        sb.AppendLine("</li>");
    }

    private static void RenderMetricsSection(
        StringBuilder sb,
        IReadOnlyList<MiddlewareMetrics> metrics,
        IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        sb.AppendLine("<section id=\"metrics\">");
        sb.AppendLine("<h2>Per-Middleware Latency</h2>");

        if (metrics.All(m => m.SampleCount == 0))
        {
            sb.AppendLine("<p style=\"color:#8b949e\">No request samples recorded yet. Send some requests and refresh.</p>");
        }
        else
        {
            var maxP95 = metrics.Where(m => m.SampleCount > 0).Select(m => m.P95.TotalMilliseconds).DefaultIfEmpty(1).Max();
            if (maxP95 < 0.001) maxP95 = 1;

            sb.AppendLine("<table class=\"metrics-table\">");
            sb.AppendLine("<thead><tr>");
            sb.AppendLine("<th>#</th><th>Middleware</th><th>Samples</th><th>P50</th><th>P95</th><th>P99</th><th>Max</th><th>Latency</th>");
            sb.AppendLine("</tr></thead><tbody>");

            foreach (var m in metrics)
            {
                if (m.SampleCount == 0) continue;

                var barWidth = Math.Min(100, (m.P95.TotalMilliseconds / maxP95) * 100);
                var barClass = m.P95.TotalMilliseconds switch
                {
                    < 1 => "bar-fast",
                    < 10 => "bar-medium",
                    _ => "bar-slow"
                };

                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{m.MiddlewareIndex}</td>");
                sb.AppendLine($"<td>{Encode(m.MiddlewareName)}</td>");
                sb.AppendLine($"<td>{m.SampleCount}</td>");
                sb.AppendLine($"<td>{FormatMs(m.P50)}</td>");
                sb.AppendLine($"<td>{FormatMs(m.P95)}</td>");
                sb.AppendLine($"<td>{FormatMs(m.P99)}</td>");
                sb.AppendLine($"<td>{FormatMs(m.Max)}</td>");
                sb.AppendLine($"<td><span class=\"bar-container\"><span class=\"bar {barClass}\" style=\"width:{barWidth:F0}%\"></span></span>{FormatMs(m.P95)}</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");
        }

        sb.AppendLine("</section>");
    }

    private static void RenderValidationSection(
        StringBuilder sb,
        IReadOnlyList<PipelineRuleResult> violations,
        IReadOnlyList<PipelineRuleResult> allResults)
    {
        sb.AppendLine("<section id=\"validation\">");
        sb.AppendLine("<h2>Pipeline Validation</h2>");

        if (violations.Count == 0)
        {
            sb.AppendLine("<p class=\"passed\">All validation rules passed.</p>");
        }
        else
        {
            sb.AppendLine($"<p class=\"failed\">{violations.Count} violation(s) detected:</p>");
            foreach (var v in violations)
            {
                var severityClass = v.Severity switch
                {
                    RuleSeverity.Critical => "violation-critical",
                    RuleSeverity.Error => "violation-error",
                    _ => "violation-warning"
                };
                sb.AppendLine($"<div class=\"violation {severityClass}\">");
                sb.AppendLine($"<strong>[{v.Severity}] {Encode(v.RuleName)}</strong><br>");
                sb.AppendLine($"{Encode(v.Message ?? "")}");
                sb.AppendLine("</div>");
            }
        }

        // Show all rules and their status
        sb.AppendLine("<details style=\"margin-top:1rem\">");
        sb.AppendLine("<summary>All Rules</summary>");
        sb.AppendLine("<ul style=\"list-style:none;padding:0.5rem\">");
        foreach (var r in allResults)
        {
            var icon = r.Passed ? "&#10003;" : "&#10007;";
            var color = r.Passed ? "passed" : "failed";
            sb.AppendLine($"<li class=\"{color}\">{icon} {Encode(r.RuleName)}</li>");
        }
        sb.AppendLine("</ul>");
        sb.AppendLine("</details>");

        sb.AppendLine("</section>");
    }

    private static void RenderStartupSection(StringBuilder sb, IReadOnlyList<StartupTimingEntry> timings)
    {
        sb.AppendLine("<section id=\"startup\">");
        sb.AppendLine("<h2>Startup Registration Time</h2>");

        if (timings.Count == 0)
        {
            sb.AppendLine("<p style=\"color:#8b949e\">No startup timing data available.</p>");
        }
        else
        {
            var maxDuration = timings.Select(t => t.RegistrationDuration.TotalMilliseconds).DefaultIfEmpty(1).Max();
            if (maxDuration < 0.001) maxDuration = 1;

            sb.AppendLine("<table class=\"metrics-table\">");
            sb.AppendLine("<thead><tr><th>#</th><th>Middleware</th><th>Registration Time</th><th></th></tr></thead>");
            sb.AppendLine("<tbody>");

            foreach (var t in timings)
            {
                var barWidth = Math.Min(100, (t.RegistrationDuration.TotalMilliseconds / maxDuration) * 100);
                var barClass = t.RegistrationDuration.TotalMilliseconds switch
                {
                    < 1 => "bar-fast",
                    < 5 => "bar-medium",
                    _ => "bar-slow"
                };

                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{t.Order}</td>");
                sb.AppendLine($"<td>{Encode(t.MiddlewareName)}</td>");
                sb.AppendLine($"<td>{FormatMs(t.RegistrationDuration)}</td>");
                sb.AppendLine($"<td><span class=\"bar-container\"><span class=\"bar {barClass}\" style=\"width:{barWidth:F0}%\"></span></span></td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");
        }

        sb.AppendLine("</section>");
    }

    private static void RenderExportSection(StringBuilder sb, MiddlewareGraphOptions options)
    {
        var basePath = options.Dashboard.Path.TrimEnd('/');

        sb.AppendLine("<section id=\"export\">");
        sb.AppendLine("<h2>Export Pipeline</h2>");
        sb.AppendLine("<div class=\"export-links\">");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/json\">JSON</a>");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/mermaid\">Mermaid</a>");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/plantuml\">PlantUML</a>");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/metrics\">Metrics JSON</a>");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/snapshot\">Snapshot</a>");
        sb.AppendLine($"<a class=\"export-link\" href=\"{basePath}/startup\">Startup Timings</a>");
        sb.AppendLine("</div>");
        sb.AppendLine("</section>");
    }

    private static string Encode(string value) =>
        System.Net.WebUtility.HtmlEncode(value);

    private static string FormatMs(TimeSpan ts)
    {
        var ms = ts.TotalMilliseconds;
        return ms switch
        {
            < 0.01 => $"{ms * 1000:F1}µs",
            < 1 => $"{ms:F2}ms",
            < 100 => $"{ms:F1}ms",
            _ => $"{ms:F0}ms"
        };
    }
}
