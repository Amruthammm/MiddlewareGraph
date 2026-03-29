namespace MiddlewareGraph.Validation;

/// <summary>
/// Result of a pipeline validation rule check.
/// </summary>
public sealed class PipelineRuleResult
{
    /// <summary>
    /// Whether the rule passed validation.
    /// </summary>
    public bool Passed { get; init; }

    /// <summary>
    /// Name of the rule that was checked.
    /// </summary>
    public string RuleName { get; init; } = "";

    /// <summary>
    /// Human-readable message describing the violation (null if passed).
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Severity of the violation.
    /// </summary>
    public RuleSeverity Severity { get; init; } = RuleSeverity.Error;

    /// <summary>
    /// Creates a passing result.
    /// </summary>
    public static PipelineRuleResult Pass(string ruleName) =>
        new() { Passed = true, RuleName = ruleName };

    /// <summary>
    /// Creates a failing result.
    /// </summary>
    public static PipelineRuleResult Fail(string ruleName, string message, RuleSeverity severity = RuleSeverity.Error) =>
        new() { Passed = false, RuleName = ruleName, Message = message, Severity = severity };
}

/// <summary>
/// Severity level for pipeline rule violations.
/// </summary>
public enum RuleSeverity
{
    /// <summary>Informational warning — pipeline works but may not be optimal.</summary>
    Warning,

    /// <summary>Error — pipeline has a likely bug that should be fixed.</summary>
    Error,

    /// <summary>Critical — pipeline has a security or correctness issue.</summary>
    Critical
}
