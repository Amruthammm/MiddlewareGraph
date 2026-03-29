using MiddlewareGraph.Core;

namespace MiddlewareGraph.Validation;

/// <summary>
/// Executes all pipeline validation rules and collects results.
/// </summary>
internal sealed class RuleEngine
{
    private readonly List<IPipelineRule> _rules;

    public RuleEngine(IEnumerable<IPipelineRule>? customRules = null)
    {
        _rules = new List<IPipelineRule>(BuiltInRules.GetAll());
        if (customRules is not null)
            _rules.AddRange(customRules);
    }

    /// <summary>
    /// Validates the pipeline against all rules.
    /// </summary>
    public IReadOnlyList<PipelineRuleResult> Validate(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        return _rules.Select(r => r.Validate(pipeline)).ToList();
    }

    /// <summary>
    /// Returns only the violations (failed rules).
    /// </summary>
    public IReadOnlyList<PipelineRuleResult> GetViolations(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        return Validate(pipeline).Where(r => !r.Passed).ToList();
    }
}
