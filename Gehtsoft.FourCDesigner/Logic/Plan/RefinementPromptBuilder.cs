using System;
using System.Collections.Generic;
using System.Text;
using Gehtsoft.FourCDesigner.Controllers.Data;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// Builds refinement prompts based on user feedback.
/// Registered as singleton since logic is stateless.
/// </summary>
public class RefinementPromptBuilder : IRefinementPromptBuilder
{
    /// <summary>
    /// Builds a refinement prompt that includes original prompt, result, and feedback.
    /// </summary>
    /// <param name="originalRequestId">The original request identifier.</param>
    /// <param name="originalPrompt">The original prompt sent to the AI.</param>
    /// <param name="originalResponse">The original AI response.</param>
    /// <param name="feedback">User feedback about what's wrong.</param>
    /// <returns>The refinement prompt to send to the AI.</returns>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public string BuildRefinementPrompt(
        RequestId originalRequestId,
        string originalPrompt,
        string originalResponse,
        UserFeedback feedback)
    {
        if (originalPrompt == null)
            throw new ArgumentNullException(nameof(originalPrompt));
        if (originalResponse == null)
            throw new ArgumentNullException(nameof(originalResponse));
        if (feedback == null)
            throw new ArgumentNullException(nameof(feedback));

        StringBuilder refinementPrompt = new StringBuilder();

        // Include original prompt for context
        refinementPrompt.AppendLine("## Original Task");
        refinementPrompt.AppendLine(originalPrompt);
        refinementPrompt.AppendLine();

        // Include original response
        refinementPrompt.AppendLine("## Your Previous Response");
        refinementPrompt.AppendLine("```");
        refinementPrompt.AppendLine(originalResponse);
        refinementPrompt.AppendLine("```");
        refinementPrompt.AppendLine();

        // Add feedback-specific refinement instructions
        refinementPrompt.AppendLine("## User Feedback");
        refinementPrompt.AppendLine("The user reviewed your response and provided the following feedback:");
        refinementPrompt.AppendLine();

        List<string> feedbackItems = new List<string>();
        if (feedback.TooVague)
        {
            feedbackItems.Add("- **Too vague or overgeneralized**: The response includes generic advice that applies to many situations rather than being specific to the given context.");
        }
        if (feedback.Irrelevant)
        {
            feedbackItems.Add("- **Not relevant**: The response doesn't address the user's specific needs or the particular field being worked on.");
        }
        if (feedback.OutOfScope)
        {
            feedbackItems.Add("- **Out of scope**: The response includes information that belongs in other fields or goes beyond what was asked.");
        }

        if (feedbackItems.Count > 0)
        {
            foreach (string item in feedbackItems)
            {
                refinementPrompt.AppendLine(item);
            }
            refinementPrompt.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(feedback.CustomerFeedback))
        {
            refinementPrompt.AppendLine("**Additional feedback from user**:");
            refinementPrompt.AppendLine(feedback.CustomerFeedback);
            refinementPrompt.AppendLine();
        }

        // Clear refinement instruction
        refinementPrompt.AppendLine("## Your Task: Refine Your Response");
        refinementPrompt.AppendLine("Based on this feedback, provide a **revised and improved** response that:");
        refinementPrompt.AppendLine("1. Addresses the specific concerns raised");
        refinementPrompt.AppendLine("2. Stays narrowly focused on the field scope");
        refinementPrompt.AppendLine("3. Provides concrete, specific guidance relevant to this particular lesson");
        refinementPrompt.AppendLine("4. Avoids generic or overgeneralized advice");
        refinementPrompt.AppendLine();
        refinementPrompt.AppendLine("Provide your refined response now:");

        return refinementPrompt.ToString();
    }
}
