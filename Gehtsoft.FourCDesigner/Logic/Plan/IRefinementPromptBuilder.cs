namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// Builds refinement prompts based on user feedback.
/// </summary>
public interface IRefinementPromptBuilder
{
    /// <summary>
    /// Builds a refinement prompt that includes original prompt, result, and feedback.
    /// </summary>
    /// <param name="originalRequestId">The original request identifier.</param>
    /// <param name="originalPrompt">The original prompt sent to the AI.</param>
    /// <param name="originalResponse">The original AI response.</param>
    /// <param name="feedback">User feedback about what's wrong.</param>
    /// <returns>The refinement prompt to send to the AI.</returns>
    /// <exception cref="System.ArgumentNullException">Thrown when any parameter is null.</exception>
    string BuildRefinementPrompt(
        RequestId originalRequestId,
        string originalPrompt,
        string originalResponse,
        Controllers.Data.UserFeedback feedback);
}
