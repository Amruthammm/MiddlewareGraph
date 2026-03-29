using MiddlewareGraph.Core;

namespace MiddlewareGraph.Validation;

/// <summary>
/// Defines a validation rule for the middleware pipeline ordering.
/// </summary>
public interface IPipelineRule
{
    /// <summary>
    /// Validates the pipeline against this rule.
    /// </summary>
    /// <param name="pipeline">The ordered middleware pipeline to validate.</param>
    /// <returns>The validation result.</returns>
    PipelineRuleResult Validate(IReadOnlyList<MiddlewareDescriptor> pipeline);
}
