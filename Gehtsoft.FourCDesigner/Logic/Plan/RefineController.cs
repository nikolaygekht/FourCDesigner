using System;
using System.Threading.Tasks;
using Gehtsoft.FourCDesigner.Controllers.Data;
using Gehtsoft.FourCDesigner.Logic.AI;
using Microsoft.Extensions.Logging;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// ECB Controller for refining AI responses based on user feedback.
/// </summary>
public class RefineController : IRefineController
{
    private readonly IPromptFactory mPromptFactory;
    private readonly ILessonPlanFormatter mFormatter;
    private readonly IRefinementPromptBuilder mRefinementPromptBuilder;
    private readonly IAIDriver mAIDriver;
    private readonly ILogger<RefineController> mLogger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RefineController"/> class.
    /// </summary>
    /// <param name="promptFactory">The factory for retrieving prompts.</param>
    /// <param name="formatter">The formatter for converting lesson plans to structured input.</param>
    /// <param name="refinementPromptBuilder">The builder for refinement prompts.</param>
    /// <param name="aiDriver">The AI driver for making AI requests.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public RefineController(
        IPromptFactory promptFactory,
        ILessonPlanFormatter formatter,
        IRefinementPromptBuilder refinementPromptBuilder,
        IAIDriver aiDriver,
        ILogger<RefineController> logger)
    {
        if (promptFactory == null)
            throw new ArgumentNullException(nameof(promptFactory));

        if (formatter == null)
            throw new ArgumentNullException(nameof(formatter));

        if (refinementPromptBuilder == null)
            throw new ArgumentNullException(nameof(refinementPromptBuilder));

        if (aiDriver == null)
            throw new ArgumentNullException(nameof(aiDriver));

        if (logger == null)
            throw new ArgumentNullException(nameof(logger));

        mPromptFactory = promptFactory;
        mFormatter = formatter;
        mRefinementPromptBuilder = refinementPromptBuilder;
        mAIDriver = aiDriver;
        mLogger = logger;
    }

    /// <summary>
    /// Refines an AI response based on user feedback.
    /// </summary>
    /// <param name="originalRequestId">The original request identifier.</param>
    /// <param name="originalResponse">The original AI response.</param>
    /// <param name="feedback">User feedback about what's wrong.</param>
    /// <param name="lessonPlan">The current lesson plan (for context).</param>
    /// <returns>An AIResult containing the refined response or error information.</returns>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public async Task<AIResult> RefineResponseAsync(
        RequestId originalRequestId,
        string originalResponse,
        UserFeedback feedback,
        LessonPlan lessonPlan)
    {
        if (originalResponse == null)
            throw new ArgumentNullException(nameof(originalResponse));

        if (feedback == null)
            throw new ArgumentNullException(nameof(feedback));

        if (lessonPlan == null)
            throw new ArgumentNullException(nameof(lessonPlan));

        mLogger.LogInformation(
            "Refining response for {RequestId} with feedback",
            originalRequestId);

        try
        {
            // Get original prompt
            string originalPrompt = mPromptFactory.GetPrompt(originalRequestId);

            // Format lesson plan context (same as original request)
            string formattedContext = mFormatter.FormatLessonPlan(lessonPlan, originalRequestId);

            // Build refinement prompt
            string refinementPrompt = mRefinementPromptBuilder.BuildRefinementPrompt(
                originalRequestId,
                originalPrompt,
                originalResponse,
                feedback);

            // Validate user input (formatted context)
            mLogger.LogDebug(
                "Validating refinement input for request {RequestId}",
                originalRequestId);

            AIResult validationResult = await mAIDriver.ValidateUserInputAsync(formattedContext);

            if (!validationResult.Successful)
            {
                mLogger.LogWarning(
                    "Refinement input validation failed for request {RequestId}: {ErrorCode}",
                    originalRequestId,
                    validationResult.ErrorCode);

                return AIResult.Failed(
                    "VALIDATION_FAILED",
                    $"Input validation failed: {validationResult.ErrorCode}");
            }

            // Call AI with refinement prompt (instructions) and formatted context (user input)
            mLogger.LogDebug(
                "Sending refinement request {RequestId}",
                originalRequestId);

            AIResult result = await mAIDriver.GetSuggestionsAsync(refinementPrompt, formattedContext);

            if (result.Successful)
            {
                mLogger.LogInformation(
                    "Successfully refined response for {RequestId}",
                    originalRequestId);
            }
            else
            {
                mLogger.LogWarning(
                    "Failed to refine response for {RequestId}: {ErrorCode}",
                    originalRequestId,
                    result.ErrorCode);
            }

            return result;
        }
        catch (ArgumentException ex)
        {
            mLogger.LogError(
                ex,
                "Invalid request ID or configuration error for {RequestId}",
                originalRequestId);

            return AIResult.Failed("INVALID_REQUEST", ex.Message);
        }
        catch (Exception ex)
        {
            mLogger.LogError(
                ex,
                "Error refining response for {RequestId}",
                originalRequestId);

            return AIResult.Failed("INTERNAL_ERROR", "An unexpected error occurred while refining the response");
        }
    }
}
