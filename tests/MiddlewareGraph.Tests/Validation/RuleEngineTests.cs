using FluentAssertions;
using MiddlewareGraph.Core;
using MiddlewareGraph.Validation;
using Xunit;

namespace MiddlewareGraph.Tests.Validation;

public class RuleEngineTests
{
    [Fact]
    public void OrderingRule_CorrectOrder_Passes()
    {
        var rule = new OrderingRule(
            "AuthenticationMiddleware", "AuthorizationMiddleware",
            "Authentication", "Authorization");

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "Authentication", FullTypeName = "AuthenticationMiddleware" },
            new() { Order = 1, DisplayName = "Authorization", FullTypeName = "AuthorizationMiddleware" }
        };

        var result = rule.Validate(pipeline);
        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void OrderingRule_WrongOrder_Fails()
    {
        var rule = new OrderingRule(
            "AuthenticationMiddleware", "AuthorizationMiddleware",
            "Authentication", "Authorization");

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "Authorization", FullTypeName = "AuthorizationMiddleware" },
            new() { Order = 1, DisplayName = "Authentication", FullTypeName = "AuthenticationMiddleware" }
        };

        var result = rule.Validate(pipeline);
        result.Passed.Should().BeFalse();
        result.Message.Should().Contain("ORDERING VIOLATION");
        result.Severity.Should().Be(RuleSeverity.Critical);
    }

    [Fact]
    public void OrderingRule_NeitherPresent_Passes()
    {
        var rule = new OrderingRule(
            "AuthenticationMiddleware", "AuthorizationMiddleware",
            "Authentication", "Authorization");

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "Routing", FullTypeName = "RoutingMiddleware" }
        };

        var result = rule.Validate(pipeline);
        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void PositionRule_First_CorrectPosition_Passes()
    {
        var rule = new PositionRule(
            "ExceptionHandler", "ExceptionHandler",
            PositionRule.Position.First);

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "ExceptionHandler" },
            new() { Order = 1, DisplayName = "Routing" }
        };

        var result = rule.Validate(pipeline);
        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void PositionRule_First_WrongPosition_Fails()
    {
        var rule = new PositionRule(
            "ExceptionHandler", "ExceptionHandler",
            PositionRule.Position.First);

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "Routing" },
            new() { Order = 1, DisplayName = "ExceptionHandler" }
        };

        var result = rule.Validate(pipeline);
        result.Passed.Should().BeFalse();
    }

    [Fact]
    public void RuleEngine_RunsAllRules()
    {
        var engine = new RuleEngine();
        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "Routing", FullTypeName = "Microsoft.AspNetCore.Routing.EndpointRoutingMiddleware" },
            new() { Order = 1, DisplayName = "Authentication", FullTypeName = "Microsoft.AspNetCore.Authentication.AuthenticationMiddleware" },
            new() { Order = 2, DisplayName = "Authorization", FullTypeName = "Microsoft.AspNetCore.Authorization.AuthorizationMiddleware" }
        };

        var results = engine.Validate(pipeline);
        results.Should().NotBeEmpty();
    }

    [Fact]
    public void RuleEngine_CustomRules_AreIncluded()
    {
        var customRule = new OrderingRule(
            "CustomA", "CustomB", "CustomA", "CustomB");

        var engine = new RuleEngine(new[] { customRule });

        var pipeline = new List<MiddlewareDescriptor>
        {
            new() { Order = 0, DisplayName = "CustomB", FullTypeName = "CustomB" },
            new() { Order = 1, DisplayName = "CustomA", FullTypeName = "CustomA" }
        };

        var violations = engine.GetViolations(pipeline);
        violations.Should().Contain(v => v.RuleName.Contains("CustomA"));
    }
}
