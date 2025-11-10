using System.Threading.Tasks;
using Gehtsoft.FourCDesigner.Controllers.Data;
using Gehtsoft.FourCDesigner.Logic.AI;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// ECB Controller for refining AI responses based on user feedback.
/// </summary>
public interface IRefineController
{
    /// <summary>
    /// Refines an AI response based on user feedback.
    /// </summary>
    /// <param name="originalRequestId">The original request identifier.</param>
    /// <param name="originalResponse">The original AI response.</param>
    /// <param name="feedback">User feedback about what's wrong.</param>
    /// <param name="lessonPlan">The current lesson plan (for context).</param>
    /// <returns>An AIResult containing the refined response or error information.</returns>
    /// <exception cref="System.ArgumentNullException">Thrown when any parameter is null.</exception>
    Task<AIResult> RefineResponseAsync(
        RequestId originalRequestId,
        string originalResponse,
        UserFeedback feedback,
        LessonPlan lessonPlan);
}
