using MiddlewareGraph.Core;

namespace MiddlewareGraph.Validation;

/// <summary>
/// Validates that middleware A appears before middleware B in the pipeline.
/// </summary>
internal sealed class OrderingRule : IPipelineRule
{
    private readonly string _beforeTypeName;
    private readonly string _afterTypeName;
    private readonly string _beforeDisplayName;
    private readonly string _afterDisplayName;

    public OrderingRule(string beforeTypeName, string afterTypeName,
        string beforeDisplayName, string afterDisplayName)
    {
        _beforeTypeName = beforeTypeName;
        _afterTypeName = afterTypeName;
        _beforeDisplayName = beforeDisplayName;
        _afterDisplayName = afterDisplayName;
    }

    public PipelineRuleResult Validate(IReadOnlyList<MiddlewareDescriptor> pipeline)
    {
        var ruleName = $"{_beforeDisplayName} must come before {_afterDisplayName}";

        int beforeIndex = -1;
        int afterIndex = -1;

        for (int i = 0; i < pipeline.Count; i++)
        {
            if (MatchesType(pipeline[i], _beforeTypeName, _beforeDisplayName) && beforeIndex == -1)
                beforeIndex = i;

            if (MatchesType(pipeline[i], _afterTypeName, _afterDisplayName) && afterIndex == -1)
                afterIndex = i;
        }

        // If neither exists, the rule is not applicable — pass
        if (beforeIndex == -1 && afterIndex == -1)
            return PipelineRuleResult.Pass(ruleName);

        // If only "after" exists but "before" is missing, that's a potential issue
        if (beforeIndex == -1 && afterIndex >= 0)
        {
            return PipelineRuleResult.Fail(ruleName,
                $"'{_afterDisplayName}' is registered at position {afterIndex} but '{_beforeDisplayName}' " +
                $"is missing from the pipeline. '{_beforeDisplayName}' is typically required before '{_afterDisplayName}'.",
                RuleSeverity.Warning);
        }

        // If only "before" exists, that's fine
        if (afterIndex == -1)
            return PipelineRuleResult.Pass(ruleName);

        // Both exist — check ordering
        if (beforeIndex < afterIndex)
            return PipelineRuleResult.Pass(ruleName);

        return PipelineRuleResult.Fail(ruleName,
            $"ORDERING VIOLATION: '{_beforeDisplayName}' is at position {beforeIndex} but " +
            $"'{_afterDisplayName}' is at position {afterIndex}. " +
            $"'{_beforeDisplayName}' must be registered BEFORE '{_afterDisplayName}'. " +
            $"Move the '{_beforeDisplayName}' registration earlier in Program.cs.",
            RuleSeverity.Critical);
    }

    private static bool MatchesType(MiddlewareDescriptor descriptor, string typeName, string displayName)
    {
        return string.Equals(descriptor.FullTypeName, typeName, StringComparison.Ordinal) ||
               descriptor.DisplayName.Contains(displayName, StringComparison.OrdinalIgnoreCase) ||
               (descriptor.FullTypeName?.Contains(typeName, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
