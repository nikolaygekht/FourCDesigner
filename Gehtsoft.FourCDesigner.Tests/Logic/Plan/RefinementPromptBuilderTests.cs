using Gehtsoft.FourCDesigner.Controllers.Data;
using Gehtsoft.FourCDesigner.Logic.Plan;
using Xunit;
using FluentAssertions;
using System;

namespace Gehtsoft.FourCDesigner.Tests.Logic.Plan;

public class RefinementPromptBuilderTests
{
    [Fact]
    public void Constructor_InitializesSuccessfully()
    {
        // Act
        Action act = () => new RefinementPromptBuilder();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void BuildRefinementPrompt_WithValidInputs_ReturnsValidPrompt()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var originalPrompt = "Please suggest a topic for a lesson about programming.";
        var originalResponse = "Consider teaching about Python basics.";
        var feedback = new UserFeedback
        {
            TooVague = true,
            CustomerFeedback = "Please be more specific about what to cover."
        };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            originalPrompt,
            originalResponse,
            feedback);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("Original Task");
        result.Should().Contain(originalPrompt);
        result.Should().Contain("Previous Response");
        result.Should().Contain(originalResponse);
        result.Should().Contain("User Feedback");
        result.Should().Contain("Too vague");
        result.Should().Contain(feedback.CustomerFeedback);
        result.Should().Contain("Refine Your Response");
    }

    [Fact]
    public void BuildRefinementPrompt_WithTooVagueFeedback_IncludesVagueMessage()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback { TooVague = true };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Too vague or overgeneralized");
        result.Should().Contain("generic advice");
    }

    [Fact]
    public void BuildRefinementPrompt_WithIrrelevantFeedback_IncludesIrrelevantMessage()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback { Irrelevant = true };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Not relevant");
        result.Should().Contain("specific needs");
    }

    [Fact]
    public void BuildRefinementPrompt_WithOutOfScopeFeedback_IncludesOutOfScopeMessage()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback { OutOfScope = true };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Out of scope");
        result.Should().Contain("beyond what was asked");
    }

    [Fact]
    public void BuildRefinementPrompt_WithMultipleFeedbackTypes_IncludesAllMessages()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback
        {
            TooVague = true,
            Irrelevant = true,
            OutOfScope = true
        };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Too vague");
        result.Should().Contain("Not relevant");
        result.Should().Contain("Out of scope");
    }

    [Fact]
    public void BuildRefinementPrompt_WithCustomFeedbackOnly_IncludesCustomMessage()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var customFeedback = "Please focus on beginner-friendly examples.";
        var feedback = new UserFeedback
        {
            CustomerFeedback = customFeedback
        };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Additional feedback from user");
        result.Should().Contain(customFeedback);
    }

    [Fact]
    public void BuildRefinementPrompt_WithNullOriginalPrompt_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback();

        // Act
        Action act = () => builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            null!,
            "Test response",
            feedback);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("originalPrompt");
    }

    [Fact]
    public void BuildRefinementPrompt_WithNullOriginalResponse_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback();

        // Act
        Action act = () => builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            null!,
            feedback);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("originalResponse");
    }

    [Fact]
    public void BuildRefinementPrompt_WithNullFeedback_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();

        // Act
        Action act = () => builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("feedback");
    }

    [Fact]
    public void BuildRefinementPrompt_ContainsRefinementInstructions()
    {
        // Arrange
        var builder = new RefinementPromptBuilder();
        var feedback = new UserFeedback { TooVague = true };

        // Act
        string result = builder.BuildRefinementPrompt(
            RequestId.SuggestTopic,
            "Test prompt",
            "Test response",
            feedback);

        // Assert
        result.Should().Contain("Addresses the specific concerns");
        result.Should().Contain("narrowly focused");
        result.Should().Contain("concrete, specific guidance");
        result.Should().Contain("Avoids generic");
    }
}
