using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MiddlewareGraph.Core;
using MiddlewareGraph.Options;

namespace MiddlewareGraph.Validation;

/// <summary>
/// Runs pipeline validation at startup and either throws or logs warnings
/// based on configuration.
/// </summary>
internal sealed class PipelineValidationHostedService : IHostedService
{
    private readonly MiddlewareGraphBuilder _graphBuilder;
    private readonly MiddlewareGraphOptions _options;
    private readonly ILogger<PipelineValidationHostedService> _logger;

    public PipelineValidationHostedService(
        MiddlewareGraphBuilder graphBuilder,
        MiddlewareGraphOptions options,
        ILogger<PipelineValidationHostedService> logger)
    {
        _graphBuilder = graphBuilder;
        _options = options;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var engine = new RuleEngine(_options.Validation.Rules.CustomRules);
        var violations = engine.GetViolations(_graphBuilder.Pipeline);

        if (violations.Count == 0)
        {
            _logger.LogInformation(
                "MiddlewareGraph: Pipeline validation passed. {Count} middleware registered.",
                _graphBuilder.Pipeline.Count);
            return Task.CompletedTask;
        }

        foreach (var violation in violations)
        {
            switch (violation.Severity)
            {
                case RuleSeverity.Critical:
                    _logger.LogError("MiddlewareGraph CRITICAL: {Rule} — {Message}",
                        violation.RuleName, violation.Message);
                    break;
                case RuleSeverity.Error:
                    _logger.LogError("MiddlewareGraph ERROR: {Rule} — {Message}",
                        violation.RuleName, violation.Message);
                    break;
                case RuleSeverity.Warning:
                    _logger.LogWarning("MiddlewareGraph WARNING: {Rule} — {Message}",
                        violation.RuleName, violation.Message);
                    break;
            }
        }

        if (_options.Validation.ThrowOnViolation)
        {
            var criticalViolations = violations
                .Where(v => v.Severity >= RuleSeverity.Error)
                .ToList();

            if (criticalViolations.Count > 0)
            {
                var messages = string.Join(Environment.NewLine,
                    criticalViolations.Select(v => $"  - [{v.Severity}] {v.RuleName}: {v.Message}"));

                throw new MiddlewarePipelineValidationException(
                    $"Middleware pipeline validation failed with {criticalViolations.Count} violation(s):" +
                    Environment.NewLine + messages);
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// Thrown when middleware pipeline validation fails and ThrowOnViolation is enabled.
/// </summary>
public sealed class MiddlewarePipelineValidationException : Exception
{
    /// <summary>
    /// Creates a new validation exception.
    /// </summary>
    public MiddlewarePipelineValidationException(string message) : base(message) { }
}
