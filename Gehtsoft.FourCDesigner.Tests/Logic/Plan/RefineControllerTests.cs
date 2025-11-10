using Gehtsoft.FourCDesigner.Controllers.Data;
using Gehtsoft.FourCDesigner.Logic.AI;
using Gehtsoft.FourCDesigner.Logic.Plan;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using FluentAssertions;
using System;
using System.Threading.Tasks;

namespace Gehtsoft.FourCDesigner.Tests.Logic.Plan;

public class RefineControllerTests
{
    private readonly Mock<IPromptFactory> mMockPromptFactory;
    private readonly Mock<ILessonPlanFormatter> mMockFormatter;
    private readonly Mock<IRefinementPromptBuilder> mMockRefinementPromptBuilder;
    private readonly Mock<IAIDriver> mMockAiDriver;
    private readonly Mock<ILogger<RefineController>> mMockLogger;

    public RefineControllerTests()
    {
        mMockPromptFactory = new Mock<IPromptFactory>();
        mMockFormatter = new Mock<ILessonPlanFormatter>();
        mMockRefinementPromptBuilder = new Mock<IRefinementPromptBuilder>();
        mMockAiDriver = new Mock<IAIDriver>();
        mMockLogger = new Mock<ILogger<RefineController>>();
    }

    private static LessonPlan CreateSampleLessonPlan()
    {
        return new LessonPlan
        {
            Topic = "Test Topic",
            Audience = "Test Audience",
            LearningOutcomes = "Test Outcomes"
        };
    }

    private static UserFeedback CreateSampleFeedback()
    {
        return new UserFeedback
        {
            TooVague = true,
            CustomerFeedback = "Please be more specific."
        };
    }

    private RefineController CreateController()
    {
        return new RefineController(
            mMockPromptFactory.Object,
            mMockFormatter.Object,
            mMockRefinementPromptBuilder.Object,
            mMockAiDriver.Object,
            mMockLogger.Object);
    }

    private void SetupSuccessfulMocks(
        string originalPrompt = "Original prompt",
        string formattedContext = "Formatted context",
        string refinementPrompt = "Refinement prompt",
        string aiOutput = "Refined response")
    {
        mMockPromptFactory
            .Setup(p => p.GetPrompt(It.IsAny<RequestId>()))
            .Returns(originalPrompt);

        mMockFormatter
            .Setup(f => f.FormatLessonPlan(It.IsAny<LessonPlan>(), It.IsAny<RequestId>()))
            .Returns(formattedContext);

        mMockRefinementPromptBuilder
            .Setup(b => b.BuildRefinementPrompt(
                It.IsAny<RequestId>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<UserFeedback>()))
            .Returns(refinementPrompt);

        mMockAiDriver
            .Setup(d => d.ValidateUserInputAsync(It.IsAny<string>()))
            .ReturnsAsync(AIResult.Success("Validation passed"));

        mMockAiDriver
            .Setup(d => d.GetSuggestionsAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AIResult.Success(aiOutput));
    }

    // Constructor Tests

    [Fact]
    public void Constructor_WithNullPromptFactory_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => new RefineController(
            null!,
            mMockFormatter.Object,
            mMockRefinementPromptBuilder.Object,
            mMockAiDriver.Object,
            mMockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("promptFactory");
    }

    [Fact]
    public void Constructor_WithNullFormatter_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => new RefineController(
            mMockPromptFactory.Object,
            null!,
            mMockRefinementPromptBuilder.Object,
            mMockAiDriver.Object,
            mMockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("formatter");
    }

    [Fact]
    public void Constructor_WithNullRefinementPromptBuilder_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => new RefineController(
            mMockPromptFactory.Object,
            mMockFormatter.Object,
            null!,
            mMockAiDriver.Object,
            mMockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("refinementPromptBuilder");
    }

    [Fact]
    public void Constructor_WithNullAiDriver_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => new RefineController(
            mMockPromptFactory.Object,
            mMockFormatter.Object,
            mMockRefinementPromptBuilder.Object,
            null!,
            mMockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("aiDriver");
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => new RefineController(
            mMockPromptFactory.Object,
            mMockFormatter.Object,
            mMockRefinementPromptBuilder.Object,
            mMockAiDriver.Object,
            null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    // RefineResponseAsync Tests

    [Fact]
    public async Task RefineResponseAsync_WithNullOriginalResponse_ThrowsArgumentNullException()
    {
        // Arrange
        var controller = CreateController();
        var feedback = CreateSampleFeedback();
        var lessonPlan = CreateSampleLessonPlan();

        // Act
        Func<Task> act = async () => await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            null!,
            feedback,
            lessonPlan);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("originalResponse");
    }

    [Fact]
    public async Task RefineResponseAsync_WithNullFeedback_ThrowsArgumentNullException()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();

        // Act
        Func<Task> act = async () => await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            null!,
            lessonPlan);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("feedback");
    }

    [Fact]
    public async Task RefineResponseAsync_WithNullLessonPlan_ThrowsArgumentNullException()
    {
        // Arrange
        var controller = CreateController();
        var feedback = CreateSampleFeedback();

        // Act
        Func<Task> act = async () => await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("lessonPlan");
    }

    [Fact]
    public async Task RefineResponseAsync_WithValidInputs_ReturnsSuccessfulResult()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();
        var originalResponse = "Original AI response";
        var refinedResponse = "Refined AI response";

        SetupSuccessfulMocks(aiOutput: refinedResponse);

        // Act
        AIResult result = await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            originalResponse,
            feedback,
            lessonPlan);

        // Assert
        result.Should().NotBeNull();
        result.Successful.Should().BeTrue();
        result.Output.Should().Be(refinedResponse);
    }

    [Fact]
    public async Task RefineResponseAsync_CallsPromptFactory()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();
        SetupSuccessfulMocks();

        // Act
        await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            lessonPlan);

        // Assert
        mMockPromptFactory.Verify(
            p => p.GetPrompt(RequestId.SuggestTopic),
            Times.Once);
    }

    [Fact]
    public async Task RefineResponseAsync_CallsFormatterWithCorrectParameters()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();
        SetupSuccessfulMocks();

        // Act
        await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            lessonPlan);

        // Assert
        mMockFormatter.Verify(
            f => f.FormatLessonPlan(lessonPlan, RequestId.SuggestTopic),
            Times.Once);
    }

    [Fact]
    public async Task RefineResponseAsync_CallsRefinementPromptBuilder()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();
        var originalResponse = "Original response";
        SetupSuccessfulMocks();

        // Act
        await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            originalResponse,
            feedback,
            lessonPlan);

        // Assert
        mMockRefinementPromptBuilder.Verify(
            b => b.BuildRefinementPrompt(
                RequestId.SuggestTopic,
                It.IsAny<string>(),
                originalResponse,
                feedback),
            Times.Once);
    }

    [Fact]
    public async Task RefineResponseAsync_ValidatesInputBeforeCallingAI()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();
        SetupSuccessfulMocks();

        // Act
        await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            lessonPlan);

        // Assert
        mMockAiDriver.Verify(
            d => d.ValidateUserInputAsync(It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task RefineResponseAsync_WhenValidationFails_ReturnsFailedResult()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();

        SetupSuccessfulMocks();
        mMockAiDriver
            .Setup(d => d.ValidateUserInputAsync(It.IsAny<string>()))
            .ReturnsAsync(AIResult.Failed("INVALID_INPUT", "Input is invalid"));

        // Act
        AIResult result = await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            lessonPlan);

        // Assert
        result.Successful.Should().BeFalse();
        result.ErrorCode.Should().Be("VALIDATION_FAILED");
    }

    [Fact]
    public async Task RefineResponseAsync_WhenAIFails_ReturnsFailedResult()
    {
        // Arrange
        var controller = CreateController();
        var lessonPlan = CreateSampleLessonPlan();
        var feedback = CreateSampleFeedback();

        SetupSuccessfulMocks();
        mMockAiDriver
            .Setup(d => d.GetSuggestionsAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AIResult.Failed("AI_ERROR", "AI service unavailable"));

        // Act
        AIResult result = await controller.RefineResponseAsync(
            RequestId.SuggestTopic,
            "Original response",
            feedback,
            lessonPlan);

        // Assert
        result.Successful.Should().BeFalse();
        result.ErrorCode.Should().Be("AI_ERROR");
    }
}
