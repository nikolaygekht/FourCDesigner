using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Gehtsoft.FourCDesigner.Logic.Plan;

namespace Gehtsoft.FourCDesigner.Controllers.Data;

/// <summary>
/// Request DTO for refining an AI response based on user feedback.
/// </summary>
public class RefineRequest
{
    /// <summary>
    /// Gets or sets the original request ID that produced the response.
    /// </summary>
    [Required(ErrorMessage = "Original request ID is required")]
    [JsonPropertyName("originalRequestId")]
    public string OriginalRequestId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the original AI response that needs refinement.
    /// </summary>
    [Required(ErrorMessage = "Original response is required")]
    [JsonPropertyName("originalResponse")]
    public string OriginalResponse { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user feedback about what's wrong with the response.
    /// </summary>
    [Required(ErrorMessage = "Feedback is required")]
    [JsonPropertyName("feedback")]
    public UserFeedback Feedback { get; set; } = new UserFeedback();

    /// <summary>
    /// Gets or sets the current lesson plan (for context).
    /// </summary>
    [Required(ErrorMessage = "Lesson plan is required")]
    [JsonPropertyName("lessonPlan")]
    public LessonPlan LessonPlan { get; set; } = new LessonPlan();
}

/// <summary>
/// User feedback on AI response quality.
/// </summary>
public class UserFeedback
{
    /// <summary>
    /// Gets or sets a value indicating whether the response was too vague or overgeneralized.
    /// </summary>
    [JsonPropertyName("tooVague")]
    public bool TooVague { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the response was not relevant to user's needs.
    /// </summary>
    [JsonPropertyName("irrelevant")]
    public bool Irrelevant { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the response didn't follow the field scope.
    /// </summary>
    [JsonPropertyName("outOfScope")]
    public bool OutOfScope { get; set; }

    /// <summary>
    /// Gets or sets additional customer feedback from the user.
    /// </summary>
    [JsonPropertyName("customerFeedback")]
    public string? CustomerFeedback { get; set; }
}
