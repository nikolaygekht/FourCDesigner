# Task 1.5: User-Engaged Retry with Feedback

## Overview

Allow users to refine AI responses by providing feedback on what's wrong. The system will send the original prompt, original response, and user feedback to the AI to generate an improved response.

## Design Goals

1. User-engaged approach (not automatic)
2. Preserve original context for reference
3. Flexible feedback options (preset + custom)
4. Reuse existing result display
5. Allow chained refinements (can refine a refinement)

## User Flow

```
[User clicks Review/Suggest]
    → [AI Response displayed with "Refine" button]
    → [User clicks "Refine"]
    → [Feedback form appears: checkboxes + textarea]
    → [User submits feedback]
    → [POST /api/plan/refine with original context + feedback]
    → [Refined result displayed (with new "Refine" button)]
    → [Can refine again if needed]
```

---

## Implementation Plan

### Task 1.5.1: Update AI Response UI

**File**: `wwwroot/plan.html`

**Changes**:
1. Modify result display area to include "Refine" button (initially hidden)
2. Add collapsible feedback form (hidden by default):
   - Checkbox: "Too vague or generic"
   - Checkbox: "Not relevant to my needs"
   - Checkbox: "Doesn't follow field scope"
   - Textarea: "Additional feedback (optional)"
   - Button: "Submit Refinement"
   - Button: "Cancel"

**HTML Structure**:
```html
<div id="ai-result-container" style="display:none;">
    <div class="alert alert-info">
        <div id="ai-result-content"></div>
        <button id="refine-button" class="btn btn-warning mt-3">Refine This Response</button>
    </div>

    <!-- Refinement feedback form (hidden by default) -->
    <div id="refinement-form" style="display:none;" class="card mt-3">
        <div class="card-body">
            <h5>Refine AI Response</h5>
            <p class="text-muted">Select what's wrong with the response:</p>

            <div class="form-check">
                <input type="checkbox" class="form-check-input" id="feedback-vague">
                <label class="form-check-label" for="feedback-vague">
                    Too vague or overgeneralized
                </label>
            </div>
            <div class="form-check">
                <input type="checkbox" class="form-check-input" id="feedback-irrelevant">
                <label class="form-check-label" for="feedback-irrelevant">
                    Not relevant to my specific needs
                </label>
            </div>
            <div class="form-check">
                <input type="checkbox" class="form-check-input" id="feedback-scope">
                <label class="form-check-label" for="feedback-scope">
                    Doesn't follow the field scope
                </label>
            </div>

            <div class="mt-3">
                <label for="feedback-text">Additional feedback (optional):</label>
                <textarea id="feedback-text" class="form-control" rows="3"
                    placeholder="Explain what you need or what's missing..."></textarea>
            </div>

            <div class="mt-3">
                <button id="submit-refinement" class="btn btn-primary">Submit Refinement</button>
                <button id="cancel-refinement" class="btn btn-secondary">Cancel</button>
            </div>
        </div>
    </div>
</div>
```

**Estimated Effort**: 2 hours

---

### Task 1.5.2: Update JavaScript - State Management & Event Handlers

**File**: `wwwroot/js/plan.js`

**Changes**:

1. **Add state variables** to track refinement context:
```javascript
let currentRefinementContext = null; // Stores {requestId, originalResult, lessonPlan}
```

2. **Modify `callPlanApi()` or result display** to show "Refine" button after success

3. **Add event handlers**:
```javascript
// Show refinement form
$('#refine-button').on('click', function() {
    $('#refinement-form').slideDown();
    $('#refine-button').hide();
});

// Cancel refinement
$('#cancel-refinement').on('click', function() {
    $('#refinement-form').slideUp();
    $('#refine-button').show();
    clearRefinementForm();
});

// Submit refinement
$('#submit-refinement').on('click', function() {
    submitRefinement();
});

function submitRefinement() {
    // Collect feedback
    const feedback = {
        tooVague: $('#feedback-vague').is(':checked'),
        irrelevant: $('#feedback-irrelevant').is(':checked'),
        outOfScope: $('#feedback-scope').is(':checked'),
        customFeedback: $('#feedback-text').val()
    };

    // Call refine API
    callRefineApi(currentRefinementContext, feedback);
}

function callRefineApi(context, feedback) {
    const request = {
        originalRequestId: context.requestId,
        originalResponse: context.originalResult,
        feedback: feedback,
        lessonPlan: context.lessonPlan
    };

    $.ajax({
        url: '/api/plan/refine',
        method: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(request),
        success: function(response) {
            displayAiResult(response.result, context.requestId);
            $('#refinement-form').hide();
            clearRefinementForm();
        },
        error: function(xhr) {
            alert('Refinement failed: ' + xhr.responseText);
        }
    });
}

function clearRefinementForm() {
    $('#feedback-vague').prop('checked', false);
    $('#feedback-irrelevant').prop('checked', false);
    $('#feedback-scope').prop('checked', false);
    $('#feedback-text').val('');
}
```

**Estimated Effort**: 3 hours

---

### Task 1.5.3: Create RefineRequest DTO

**New File**: `Gehtsoft.FourCDesigner/Controllers/Data/RefineRequest.cs`

```csharp
namespace Gehtsoft.FourCDesigner.Controllers.Data;

/// <summary>
/// Request for refining an AI response based on user feedback.
/// </summary>
public class RefineRequest
{
    /// <summary>
    /// The original request ID that produced the response.
    /// </summary>
    public string OriginalRequestId { get; set; }

    /// <summary>
    /// The original AI response that needs refinement.
    /// </summary>
    public string OriginalResponse { get; set; }

    /// <summary>
    /// User feedback about what's wrong with the response.
    /// </summary>
    public UserFeedback Feedback { get; set; }

    /// <summary>
    /// The current lesson plan (for context).
    /// </summary>
    public LessonPlan LessonPlan { get; set; }
}

/// <summary>
/// User feedback on AI response quality.
/// </summary>
public class UserFeedback
{
    /// <summary>
    /// Response was too vague or overgeneralized.
    /// </summary>
    public bool TooVague { get; set; }

    /// <summary>
    /// Response was not relevant to user's needs.
    /// </summary>
    public bool Irrelevant { get; set; }

    /// <summary>
    /// Response didn't follow the field scope.
    /// </summary>
    public bool OutOfScope { get; set; }

    /// <summary>
    /// Additional custom feedback from the user.
    /// </summary>
    public string CustomFeedback { get; set; }
}
```

**Estimated Effort**: 30 minutes

---

### Task 1.5.4: Create Refinement Prompt Builder

**New File**: `Gehtsoft.FourCDesigner/Logic/Plan/RefinementPromptBuilder.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Text;
using Gehtsoft.FourCDesigner.Controllers.Data;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// Builds refinement prompts based on user feedback.
/// </summary>
public interface IRefinementPromptBuilder
{
    /// <summary>
    /// Builds a refinement prompt that includes original prompt, result, and feedback.
    /// </summary>
    string BuildRefinementPrompt(
        RequestId originalRequestId,
        string originalPrompt,
        string originalResponse,
        UserFeedback feedback);
}

public class RefinementPromptBuilder : IRefinementPromptBuilder
{
    private readonly IPromptFactory mPromptFactory;

    public RefinementPromptBuilder(IPromptFactory promptFactory)
    {
        mPromptFactory = promptFactory ?? throw new ArgumentNullException(nameof(promptFactory));
    }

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
            feedbackItems.Add("- **Too vague or overgeneralized**: The response includes generic advice that applies to many situations rather than being specific to the given context.");
        if (feedback.Irrelevant)
            feedbackItems.Add("- **Not relevant**: The response doesn't address the user's specific needs or the particular field being worked on.");
        if (feedback.OutOfScope)
            feedbackItems.Add("- **Out of scope**: The response includes information that belongs in other fields or goes beyond what was asked.");

        if (feedbackItems.Count > 0)
        {
            foreach (string item in feedbackItems)
                refinementPrompt.AppendLine(item);
            refinementPrompt.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(feedback.CustomFeedback))
        {
            refinementPrompt.AppendLine("**Additional feedback from user**:");
            refinementPrompt.AppendLine(feedback.CustomFeedback);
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
```

**Estimated Effort**: 3 hours

---

### Task 1.5.5: Create Refinement Controller (Business Logic)

**New File**: `Gehtsoft.FourCDesigner/Logic/Plan/RefineController.cs`

```csharp
using System;
using System.Threading.Tasks;
using Gehtsoft.FourCDesigner.Controllers.Data;
using Microsoft.Extensions.Logging;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// Controller for refining AI responses based on user feedback.
/// </summary>
public interface IRefineController
{
    /// <summary>
    /// Refines an AI response based on user feedback.
    /// </summary>
    Task<AIResult> RefineResponseAsync(
        RequestId originalRequestId,
        string originalResponse,
        UserFeedback feedback,
        LessonPlan lessonPlan);
}

public class RefineController : IRefineController
{
    private readonly IPromptFactory mPromptFactory;
    private readonly ILessonPlanFormatter mFormatter;
    private readonly IRefinementPromptBuilder mRefinementPromptBuilder;
    private readonly IAIDriver mAIDriver;
    private readonly ILogger<RefineController> mLogger;

    public RefineController(
        IPromptFactory promptFactory,
        ILessonPlanFormatter formatter,
        IRefinementPromptBuilder refinementPromptBuilder,
        IAIDriver aiDriver,
        ILogger<RefineController> logger)
    {
        mPromptFactory = promptFactory ?? throw new ArgumentNullException(nameof(promptFactory));
        mFormatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        mRefinementPromptBuilder = refinementPromptBuilder ?? throw new ArgumentNullException(nameof(refinementPromptBuilder));
        mAIDriver = aiDriver ?? throw new ArgumentNullException(nameof(aiDriver));
        mLogger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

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

        mLogger.LogInformation("Refining response for {RequestId}", originalRequestId);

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

            // Combine: refinement prompt + formatted context
            string fullPrompt = refinementPrompt + "\n\n## Current Lesson Plan Context\n" + formattedContext;

            // Validate input
            AIResult validationResult = await mAIDriver.ValidateUserInputAsync(fullPrompt);
            if (!validationResult.Success)
            {
                mLogger.LogWarning("Refinement input validation failed: {Message}", validationResult.ErrorMessage);
                return validationResult;
            }

            // Call AI with refinement prompt
            AIResult result = await mAIDriver.GetSuggestionsAsync(fullPrompt);

            if (result.Success)
                mLogger.LogInformation("Successfully refined response for {RequestId}", originalRequestId);
            else
                mLogger.LogWarning("Failed to refine response for {RequestId}: {Error}", originalRequestId, result.ErrorMessage);

            return result;
        }
        catch (Exception ex)
        {
            mLogger.LogError(ex, "Error refining response for {RequestId}", originalRequestId);
            return AIResult.Failure($"An error occurred while refining the response: {ex.Message}");
        }
    }
}
```

**Estimated Effort**: 3 hours

---

### Task 1.5.6: Create Refine API Endpoint

**New File**: `Gehtsoft.FourCDesigner/Controllers/PlanRefineApiController.cs`

```csharp
using System;
using System.Threading.Tasks;
using Gehtsoft.FourCDesigner.Controllers.Data;
using Gehtsoft.FourCDesigner.Logic.Plan;
using Gehtsoft.FourCDesigner.Middleware.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Gehtsoft.FourCDesigner.Controllers;

/// <summary>
/// API endpoint for refining AI responses based on user feedback.
/// </summary>
[ApiController]
[Route("api/plan")]
[SessionAuthorization]
public class PlanRefineApiController : ControllerBase
{
    private readonly IRefineController mRefineController;
    private readonly IRequestIdConverter mRequestIdConverter;
    private readonly ILogger<PlanRefineApiController> mLogger;

    public PlanRefineApiController(
        IRefineController refineController,
        IRequestIdConverter requestIdConverter,
        ILogger<PlanRefineApiController> logger)
    {
        mRefineController = refineController ?? throw new ArgumentNullException(nameof(refineController));
        mRequestIdConverter = requestIdConverter ?? throw new ArgumentNullException(nameof(requestIdConverter));
        mLogger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Refines an AI response based on user feedback.
    /// </summary>
    /// <param name="request">The refinement request containing original response and feedback.</param>
    /// <returns>The refined AI response.</returns>
    [HttpPost("refine")]
    [ProducesResponseType(typeof(PlanAssistanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RefineResponse([FromBody] RefineRequest request)
    {
        if (!ModelState.IsValid)
        {
            mLogger.LogWarning("Invalid refine request model");
            return BadRequest(ModelState);
        }

        if (request.LessonPlan == null)
        {
            mLogger.LogWarning("Lesson plan is required for refinement");
            return BadRequest("Lesson plan is required");
        }

        try
        {
            // Convert operation ID string to RequestId enum
            RequestId requestId = mRequestIdConverter.Convert(request.OriginalRequestId);

            // Call refinement controller
            AIResult result = await mRefineController.RefineResponseAsync(
                requestId,
                request.OriginalResponse,
                request.Feedback,
                request.LessonPlan);

            // Return response
            PlanAssistanceResponse response = new PlanAssistanceResponse
            {
                Success = result.Success,
                Result = result.Result,
                ErrorMessage = result.ErrorMessage
            };

            if (result.Success)
                return Ok(response);
            else
                return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
        catch (ArgumentException ex)
        {
            mLogger.LogWarning(ex, "Invalid request ID: {RequestId}", request.OriginalRequestId);
            return BadRequest($"Invalid operation ID: {request.OriginalRequestId}");
        }
        catch (Exception ex)
        {
            mLogger.LogError(ex, "Error processing refine request");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request");
        }
    }
}
```

**Estimated Effort**: 2 hours

---

### Task 1.5.7: Register Services in DI Container

**File**: `Gehtsoft.FourCDesigner/Program.cs` or `Startup.cs`

```csharp
// Add to ConfigureServices
services.AddScoped<IRefinementPromptBuilder, RefinementPromptBuilder>();
services.AddScoped<IRefineController, RefineController>();
```

**Estimated Effort**: 15 minutes

---

### Task 1.5.8: Update Tests

**New Files**:
- `Gehtsoft.FourCDesigner.Tests/Logic/Plan/RefinementPromptBuilderTests.cs`
- `Gehtsoft.FourCDesigner.Tests/Logic/Plan/RefineControllerTests.cs`
- `Gehtsoft.FourCDesigner.ApiTests/PlanRefineApiTests.cs`

**Test Coverage**:
1. RefinementPromptBuilder:
   - Test prompt building with each feedback type
   - Test with custom feedback
   - Test with multiple feedback types combined
   - Test null argument handling

2. RefineController:
   - Test successful refinement
   - Test with invalid request ID
   - Test validation failure
   - Test AI driver failure

3. API Endpoint:
   - Test successful refinement
   - Test invalid model state
   - Test missing lesson plan
   - Test invalid operation ID

**Estimated Effort**: 4-5 hours

---

## Summary: Task 1.5 Implementation Plan

| Task | Component | Estimated Effort |
|------|-----------|------------------|
| 1.5.1 | Update HTML - Add Refine UI | 2 hours |
| 1.5.2 | Update JavaScript - State & Events | 3 hours |
| 1.5.3 | Create RefineRequest DTO | 30 min |
| 1.5.4 | Create RefinementPromptBuilder | 3 hours |
| 1.5.5 | Create RefineController | 3 hours |
| 1.5.6 | Create API Endpoint | 2 hours |
| 1.5.7 | Register in DI | 15 min |
| 1.5.8 | Write Tests | 4-5 hours |
| **Total** | | **17-19 hours** |

---

## Key Design Decisions

1. **✅ Checkboxes not radio buttons** - Allow multiple feedback types
2. **✅ Refinement is chainable** - Can refine a refinement
3. **✅ Context preserved** - Original prompt + response + feedback all sent to AI
4. **✅ Same display path** - Refined result uses existing UI
5. **✅ No database changes** - All client-side, no persistence needed
6. **✅ Refine button only shown after result** - Nothing to refine initially
7. **✅ Feedback form collapses** - Cleaner UI, only shown when needed

---

## Implementation Notes

- Task 1.5 is **deferred** until Tasks 1.1-1.4 are tested and validated
- This feature will be valuable for **both Approach 1 and Approach 2**
- UI should be responsive and work on mobile devices
- Error handling should be clear and user-friendly
- Loading indicators should be shown during API calls
