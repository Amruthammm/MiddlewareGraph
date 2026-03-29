using MiddlewareGraph.Core;

namespace MiddlewareGraph.Validation;

/// <summary>
/// Validates that a middleware is at a specific position (first, last, or within top N).
/// </summary>
internal sealed class PositionRule : IPipelineRule
{
    private readonly string _typeName;
    private readonly string _displayName;
    private readonly Position _requiredPosition;
    private readonly int _maxPosition;

    internal enum Position
    {
        First,
        Last,
        WithinTop
    }

    public PositionRule(string typeName, string displayName, Position position, int maxPosition = 0)
    {
        _typeName = typeName;
        _displayName = displayName;
        _requiredPosition = position;
        _maxPosition = maxPosition;
    }

    public PipelineRuleResult Validate(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        var ruleName = _requiredPosition switch
        {
            Position.First => $"{_displayName} must be first in pipeline",
            Position.Last => $"{_displayName} must be last in pipeline",
            Position.WithinTop => $"{_displayName} must be within first {_maxPosition} middleware",
            _ => $"{_displayName} position rule"
        };

        int foundIndex = -1;
        for (int i = 0; i < pipeline.Count; i++)
        {
            if (MatchesType(pipeline[i]))
            {
                foundIndex = i;
                break;
            }
        }

        if (foundIndex == -1)
            return PipelineRuleResult.Pass(ruleName); // Not present — not applicable

        return _requiredPosition switch
        {
            Position.First when foundIndex == 0 => PipelineRuleResult.Pass(ruleName),
            Position.First => PipelineRuleResult.Fail(ruleName,
                $"'{_displayName}' is at position {foundIndex} but should be FIRST (position 0) " +
                $"in the pipeline. Move it before all other middleware in Program.cs.",
                RuleSeverity.Error),

            Position.Last when foundIndex == pipeline.Count - 1 => PipelineRuleResult.Pass(ruleName),
            Position.Last => PipelineRuleResult.Fail(ruleName,
                $"'{_displayName}' is at position {foundIndex} but should be LAST (position {pipeline.Count - 1}) " +
                $"in the pipeline.",
                RuleSeverity.Error),

            Position.WithinTop when foundIndex < _maxPosition => PipelineRuleResult.Pass(ruleName),
            Position.WithinTop => PipelineRuleResult.Fail(ruleName,
                $"'{_displayName}' is at position {foundIndex} but should be within the first {_maxPosition} middleware. " +
                $"Move it earlier in the pipeline.",
                RuleSeverity.Warning),

            _ => PipelineRuleResult.Pass(ruleName)
        };
    }

    private bool MatchesType(MiddlewareDescriptor descriptor)
    {
        return string.Equals(descriptor.FullTypeName, _typeName, StringComparison.Ordinal) ||
               descriptor.DisplayName.Contains(_displayName, StringComparison.OrdinalIgnoreCase) ||
               (descriptor.FullTypeName?.Contains(_typeName, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
