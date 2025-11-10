# AI Generalization Problem - Solution Plans

## Problem Summary

The AI assistant tends to give **overgeneralized responses** when asked about specific fields in complex pages (Concepts and Concrete Practice). For example:
- When asking about "goals" or "things to know," the AI includes advice about VARK learning styles and presentation activities
- This is appropriate for the **whole page** context
- But NOT appropriate when focusing on a **single field** (e.g., just "Need to Know" concepts)

## Root Causes Identified

From codebase analysis:

1. **Context Overload**: The `LessonPlanFormatter.cs` includes comprehensive context (Topic, Audience, Learning Outcomes, Context field) in every AI request, which can trigger broader thinking

2. **Prompt Instructions Too General**: The AI role description in `PromptFactory.cs` (lines 38-48) positions the assistant as a "Knowledge Base" and "Coach," which encourages expansive responses

3. **Cross-Phase Information**: Some formatters include information from multiple phases, potentially causing the AI to consider the entire lesson structure rather than focusing narrowly

4. **Six Trumps & VARK Principles in Base Context**: The standard context (lines 50-100 in PromptFactory.cs) always includes Six Trumps and VARK principles, which may trigger the AI to mention these even when not relevant to specific fields

---

# APPROACH 1: Overcome Generalization - Finetune Prompts

## Strategy

Focus AI on **specific element only** by:
- Adding explicit constraints to prompts
- Reducing context noise in formatters
- Creating field-specific guardrails
- Testing and iterating on prompt effectiveness

---

## Plan for Approach 1

### Task 1.1: Add Field-Level Scope Constraints to Prompts

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/PromptFactory.cs`

**Changes**:
- Add a new helper method `GetFieldScopeInstruction()` that returns narrow-scope instructions
- Modify all Concepts and Concrete Practice prompts to include this instruction

**Example New Instructions**:
```csharp
private static string GetFieldScopeInstruction(string fieldName, string fieldPurpose)
{
    return $"\n\n**SCOPE CONSTRAINT**: You are ONLY addressing the '{fieldName}' field. " +
           $"Your response must focus EXCLUSIVELY on {fieldPurpose}. " +
           $"Do NOT include:\n" +
           $"- Advice about other fields or phases\n" +
           $"- General instructional design tips\n" +
           $"- Recommendations about VARK learning styles (unless specifically about {fieldName})\n" +
           $"- Suggestions about materials, activities, or other aspects outside this field\n" +
           $"Stay laser-focused on answering the specific question about {fieldName} only.";
}
```

**Apply to Each Field**:
- `SuggestConceptsNeedToKnow`: "essential concepts that must be understood - list concepts only, no activities"
- `SuggestConceptsActivities`: "multi-sensory activities that engage VARK styles - focus on activity design only"
- `SuggestPracticeOutput`: "desired output of the exercise - describe what learners produce, not how"
- `SuggestPracticeActivities`: "practice activities - focus on exercise design only"

**Estimated Effort**: 4-6 hours

---

### Task 1.2: Fine-tune Context Inclusion Per Field

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/LessonPlanFormatter.cs`

**Changes**:
- Review each of the 22 case statements for Concepts and Concrete Practice
- For each field, determine the **minimal necessary context** based on dependencies
- Remove irrelevant context fields that might trigger AI generalization

**Context Inclusion Strategy**:

**Always Include (Core Context)**:
- `Context` field (user's scope definition)
- `Topic`
- `Audience`

**Conditional Inclusion Based on Field Dependencies**:

| Field | Additional Context to Include | Rationale |
|-------|------------------------------|-----------|
| `NeedToKnow` | Learning Outcomes | Need to align with outcomes |
| `GoodToKnow` | Learning Outcomes, NeedToKnow | Supplement to core concepts |
| `Theses` | Learning Outcomes, NeedToKnow, GoodToKnow | Main points from content |
| `Structure` | Timing, NeedToKnow, GoodToKnow, Theses | How to organize delivery |
| `Activities` | Timing, NeedToKnow, Theses, Structure | How to engage learners (exclude GoodToKnow - not essential for activities) |
| `Concepts.Materials` | Activities only | What activities require |
| `DesiredOutput` | Learning Outcomes, NeedToKnow | What learners produce |
| `FocusArea` | Learning Outcomes, NeedToKnow, DesiredOutput | Where to focus practice |
| `Practice.Activities` | Timing, DesiredOutput, FocusArea | Exercise design (exclude all concepts details) |
| `Practice.Details` | DesiredOutput, FocusArea, Activities | Step-by-step execution |
| `Practice.Materials` | Activities, Details | What practice requires |

**Implementation Approach**:
```csharp
// Example: ReviewConceptsNeedToKnow
// REMOVE: Timing (not relevant for content selection)
case RequestId.ReviewConceptsNeedToKnow:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Learning Outcomes", p => p.LearningOutcomes)
        .Add("Need to Know Concepts to Review", p => p.Concepts.NeedToKnow)
        .Build();

// Example: ReviewConceptsActivities
// REMOVE: GoodToKnow (nice-to-have, not essential for activity design)
case RequestId.ReviewConceptsActivities:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Concepts Phase Timing", p => $"{p.Concepts.Timing} minutes")
        .Add("Need to Know Concepts", p => p.Concepts.NeedToKnow)
        .Add("Theses", p => p.Concepts.Theses)
        .Add("Structure", p => p.Concepts.Structure)
        .Add("Activities to Review", p => p.Concepts.Activities)
        .Build();

// Example: SuggestPracticeActivities
// REMOVE: All detailed concepts (just reference that concepts were taught)
// ADD: Only summary context
case RequestId.SuggestPracticeActivities:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Practice Phase Timing", p => $"{p.ConcretePractice.Timing} minutes")
        .Add("Concepts Covered", p => "See learning outcomes") // Don't repeat all concepts
        .Add("Desired Output", p => p.ConcretePractice.DesiredOutput)
        .Add("Focus Area", p => p.ConcretePractice.FocusArea)
        .Build();
```

**Estimated Effort**: 10-12 hours (requires careful analysis of each of 22 fields)

---

### Task 1.3: Remove Six Trumps & VARK from Base Context (Conditionally)

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/PromptFactory.cs`

**Changes**:
- Create a method `GetBaseContextWithPrinciples(bool includePrinciples)`
- For non-activity fields, set `includePrinciples = false`
- For activity fields only (`concepts.activities`, `concretePractice.activities`), set `includePrinciples = true`

**Rationale**:
- Six Trumps and VARK are only relevant when designing activities
- Including them in prompts for "Need to Know" or "Theses" causes AI to mention activities inappropriately

**Example**:
```csharp
// For SuggestConceptsNeedToKnow
string baseContext = GetBaseContextWithPrinciples(includePrinciples: false);
return baseContext + GetFieldScopeInstruction("Need to Know Concepts", "essential knowledge") +
       "\n\nBased on the topic, audience, and learning outcomes, suggest essential concepts...";

// For SuggestConceptsActivities
string baseContext = GetBaseContextWithPrinciples(includePrinciples: true);
return baseContext + GetFieldScopeInstruction("Activities", "multi-sensory activity design") +
       "\n\nSuggest multi-sensory activities that engage VARK learning styles...";
```

**Estimated Effort**: 3-4 hours

---

### Task 1.4: Add Examples to Prompts (Few-Shot Learning)

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/PromptFactory.cs`

**Changes**:
- Add 1-2 concrete examples to each prompt showing the desired focused response

**Example for `SuggestConceptsNeedToKnow`**:
```
GOOD EXAMPLE:
Topic: "Photosynthesis for 5th graders"
Response:
- What is photosynthesis (definition)
- The role of sunlight in photosynthesis
- What plants need to perform photosynthesis (water, CO2, light)
- The products of photosynthesis (glucose, oxygen)
- Why photosynthesis matters for life on Earth

BAD EXAMPLE (too general):
Response:
- What is photosynthesis
- Students should see diagrams and videos (VISUAL LEARNERS)
- Consider having students act out the process (KINESTHETIC)
[This is BAD because it includes activity advice in a "concepts" field]
```

**Estimated Effort**: 6-8 hours (creating good examples for 22 prompts)

---

### Task 1.5: User-Engaged Retry with Feedback (DEFERRED)

**Status**: Implement AFTER Tasks 1.1, 1.2, 1.3, 1.4 are completed and tested

**Rationale**:
- Need to first validate that prompt refinement approach works
- User-engaged retry is valuable for BOTH Approach 1 and Approach 2
- Wait until we know which approach we're committing to

**Design** (when implemented):

**UI Changes** - `wwwroot/plan.html` and `wwwroot/js/plan.js`:
1. Add "Retry" button next to AI response display area
2. When clicked, show feedback dialog with options:
   - ☑ "Too generic (includes irrelevant advice)"
   - ☑ "Not relevant to my needs"
   - ☑ "Doesn't follow the field scope"
   - ☑ "Other" with text input field
3. Submit feedback + original request to API

**Backend Changes**:

**New File**: `Gehtsoft.FourCDesigner/Logic/Plan/RetryController.cs`
- Accept retry request with user feedback
- Build enhanced prompt based on feedback selection:
  - "Too generic" → "Your previous response was too generic. Focus narrowly on [field]. Do not include advice about other aspects."
  - "Not relevant" → "Your previous response didn't address the specific needs. Review the context and provide relevant suggestions for [field]."
  - "Doesn't follow scope" → "Your previous response went beyond the scope of [field]. Stay strictly within this field's boundaries."
  - "Other" → Include user's text directly in retry prompt

**New Endpoint**: `POST /api/plan/retry`
```csharp
public class RetryRequest
{
    public string OriginalRequestId { get; set; }
    public string PreviousResponse { get; set; }
    public List<string> FeedbackOptions { get; set; }  // Selected checkboxes
    public string CustomFeedback { get; set; }  // User's text input
    public LessonPlan LessonPlan { get; set; }
}
```

**Implementation Steps** (when ready):
1. Update UI to add Retry button and feedback dialog (4-5 hours)
2. Create RetryController and endpoint (3-4 hours)
3. Build prompt enhancement logic based on feedback (3-4 hours)
4. Integration and testing (4-5 hours)

**Estimated Effort** (when implemented): 14-18 hours

**Note**: This feature will be valuable regardless of which approach (1 or 2) we ultimately choose, as users may always need to refine AI responses.

---

### Task 1.6: Testing & Iteration

**Approach**:
1. Create test scenarios in `Gehtsoft.FourCDesigner.Tests/Logic/Plan/PromptFactoryTests.cs`
2. Test each field with different lesson topics
3. Manually review AI responses for focus and relevance
4. Adjust prompts based on results

**Test Cases** (examples):
- Topic: "Python Programming Basics" → Test `SuggestConceptsNeedToKnow`
- Topic: "Conflict Resolution in the Workplace" → Test `SuggestConceptsActivities`
- Topic: "Basic First Aid" → Test `SuggestPracticeOutput`

**Success Criteria**:
- 90% of responses stay within field scope
- No mentions of VARK/activities in non-activity fields
- Response length appropriate for field type

**Estimated Effort**: 12-16 hours

---

## Approach 1 Summary

| Task | Estimated Effort | Impact | Status |
|------|------------------|--------|--------|
| 1.1: Field-Level Scope Constraints | 4-6 hours | High | Ready to implement |
| 1.2: Fine-tune Context Per Field | 10-12 hours | High | Ready to implement |
| 1.3: Conditional Six Trumps/VARK | 3-4 hours | Medium | Ready to implement |
| 1.4: Few-Shot Examples | 6-8 hours | Medium-High | Ready to implement |
| 1.5: User-Engaged Retry | 14-18 hours | High | DEFERRED until 1.1-1.4 tested |
| 1.6: Testing & Iteration | 12-16 hours | Critical | Ready to implement |
| **Initial Phase (1.1-1.4, 1.6)** | **35-46 hours** | | |
| **With Retry Feature (1.5)** | **49-64 hours** | | |

---

# APPROACH 2: Accept Generalization - Redesign Forms

## Strategy

**Accept** that AI naturally thinks holistically and **redesign the forms** to match this behavior by:
- Reducing the number of fine-grained fields
- Creating 2-3 broader, more generic fields per phase
- Letting AI provide comprehensive responses that users can then break down themselves

---

## Plan for Approach 2

### Task 2.1: Redesign Concepts Phase Data Model

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/LessonPlanConcepts.cs`

**Current Model** (7 fields):
```csharp
- Timing (int)
- NeedToKnow (string)
- GoodToKnow (string)
- Theses (string)
- Structure (string)
- Activities (string)
- MaterialsToPrepare (string)
```

**Proposed New Model** (4 fields):
```csharp
public class LessonPlanConcepts
{
    public int Timing { get; set; }

    // Consolidate NeedToKnow + GoodToKnow + Theses
    public string ContentToDeliver { get; set; }  // "What to teach"

    // Consolidate Structure + Activities
    public string DeliveryApproach { get; set; }  // "How to teach it"

    // Keep Materials separate (clear dependency)
    public string MaterialsToPrepare { get; set; }
}
```

**Rationale**:
- **ContentToDeliver**: AI naturally wants to discuss what needs to be taught holistically
- **DeliveryApproach**: Structure and activities are intrinsically connected - hard to separate
- **MaterialsToPrepare**: Has clear dependency on delivery approach

**Estimated Effort**: 2 hours

---

### Task 2.2: Redesign Concrete Practice Phase Data Model

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/LessonPlanConcretePractice.cs`

**Current Model** (6 fields):
```csharp
- Timing (int)
- DesiredOutput (string)
- FocusArea (string)
- Activities (string)
- Details (string)
- MaterialsToPrepare (string)
```

**Proposed New Model** (4 fields):
```csharp
public class LessonPlanConcretePractice
{
    public int Timing { get; set; }

    // Consolidate DesiredOutput + FocusArea
    public string PracticeGoals { get; set; }  // "What learners should achieve and struggle points"

    // Consolidate Activities + Details
    public string PracticeDesign { get; set; }  // "Exercise design and execution plan"

    // Keep Materials separate
    public string MaterialsToPrepare { get; set; }
}
```

**Rationale**:
- **PracticeGoals**: Output and focus areas are connected - AI naturally discusses both together
- **PracticeDesign**: Activities and execution details are inseparable in practice
- **MaterialsToPrepare**: Clear dependency on practice design

**Estimated Effort**: 2 hours

---

### Task 2.3: Update HTML Forms

**File**: `Gehtsoft.FourCDesigner/wwwroot/plan.html`

**Changes to Concepts Section** (lines 102-160):

**Current**: 7 fields (Timing, NeedToKnow, GoodToKnow, Theses, Structure, Activities, Materials)

**New**: 4 fields
```html
<div class="phase-section" id="concepts-section">
    <h3>Concepts Phase</h3>

    <!-- Timing -->
    <div class="mb-3">
        <label for="concepts_timing">Time Allocated (minutes)</label>
        <input type="number" id="concepts_timing" class="form-control" />
    </div>

    <!-- Content to Deliver (replaces NeedToKnow, GoodToKnow, Theses) -->
    <div class="mb-3">
        <label for="concepts_content">What to Teach</label>
        <p class="field-help">Essential concepts learners must know, optional "good to know" information, and key theses to deliver</p>
        <textarea id="concepts_content" class="form-control" rows="8"></textarea>
        <div class="button-group">
            <button onclick="reviewConceptsContent()" class="btn btn-secondary">Review</button>
            <button onclick="suggestConceptsContent()" class="btn btn-primary">Suggest</button>
        </div>
    </div>

    <!-- Delivery Approach (replaces Structure, Activities) -->
    <div class="mb-3">
        <label for="concepts_delivery">How to Teach It</label>
        <p class="field-help">Delivery structure, multi-sensory activities (VARK), and application of six trumps</p>
        <textarea id="concepts_delivery" class="form-control" rows="8"></textarea>
        <div class="button-group">
            <button onclick="reviewConceptsDelivery()" class="btn btn-secondary">Review</button>
            <button onclick="suggestConceptsDelivery()" class="btn btn-primary">Suggest</button>
        </div>
    </div>

    <!-- Materials -->
    <div class="mb-3">
        <label for="concepts_materials">Materials to Prepare</label>
        <textarea id="concepts_materials" class="form-control" rows="4"></textarea>
        <div class="button-group">
            <button onclick="reviewConceptsMaterials()" class="btn btn-secondary">Review</button>
            <button onclick="suggestConceptsMaterials()" class="btn btn-primary">Suggest</button>
        </div>
    </div>
</div>
```

**Changes to Concrete Practice Section** (lines 161-211):

**Current**: 6 fields (Timing, DesiredOutput, FocusArea, Activities, Details, Materials)

**New**: 4 fields
```html
<div class="phase-section" id="practice-section">
    <h3>Concrete Practice Phase</h3>

    <!-- Timing -->
    <div class="mb-3">
        <label for="practice_timing">Time Allocated (minutes)</label>
        <input type="number" id="practice_timing" class="form-control" />
    </div>

    <!-- Practice Goals (replaces DesiredOutput, FocusArea) -->
    <div class="mb-3">
        <label for="practice_goals">Practice Goals</label>
        <p class="field-help">What learners should produce and where they're likely to struggle most</p>
        <textarea id="practice_goals" class="form-control" rows="6"></textarea>
        <div class="button-group">
            <button onclick="reviewPracticeGoals()" class="btn btn-secondary">Review</button>
            <button onclick="suggestPracticeGoals()" class="btn btn-primary">Suggest</button>
        </div>
    </div>

    <!-- Practice Design (replaces Activities, Details) -->
    <div class="mb-3">
        <label for="practice_design">Exercise Design</label>
        <p class="field-help">Practice activities and detailed step-by-step execution plan</p>
        <textarea id="practice_design" class="form-control" rows="8"></textarea>
        <div class="button-group">
            <button onclick="reviewPracticeDesign()" class="btn btn-secondary">Review</button>
            <button onclick="suggestPracticeDesign()" class="btn btn-primary">Suggest</button>
        </div>
    </div>

    <!-- Materials -->
    <div class="mb-3">
        <label for="practice_materials">Materials to Prepare</label>
        <textarea id="practice_materials" class="form-control" rows="4"></textarea>
        <div class="button-group">
            <button onclick="reviewPracticeMaterials()" class="btn btn-secondary">Review</button>
            <button onclick="suggestPracticeMaterials()" class="btn btn-primary">Suggest</button>
        </div>
    </div>
</div>
```

**Estimated Effort**: 3-4 hours

---

### Task 2.4: Update JavaScript Form Handling

**File**: `Gehtsoft.FourCDesigner/wwwroot/js/plan.js`

**Changes**:

1. **Update Field Mappings** (lines 14-48):
```javascript
const SECTION_FIELDS = {
  concepts: [
    'concepts.timing',
    'concepts.contentToDeliver',      // was: needToKnow, goodToKnow, theses
    'concepts.deliveryApproach',      // was: structure, activities
    'concepts.materialsToPrepare'
  ],
  concretePractice: [
    'concretePractice.timing',
    'concretePractice.practiceGoals',  // was: desiredOutput, focusArea
    'concretePractice.practiceDesign', // was: activities, details
    'concretePractice.materialsToPrepare'
  ]
};

const FIELD_TO_ID_MAP = {
  'concepts.timing': 'concepts_timing',
  'concepts.contentToDeliver': 'concepts_content',
  'concepts.deliveryApproach': 'concepts_delivery',
  'concepts.materialsToPrepare': 'concepts_materials',
  'concretePractice.timing': 'practice_timing',
  'concretePractice.practiceGoals': 'practice_goals',
  'concretePractice.practiceDesign': 'practice_design',
  'concretePractice.materialsToPrepare': 'practice_materials'
};
```

2. **Update Function Names** (remove old functions, add new):
```javascript
// Concepts - Remove 6 review functions, add 3
function reviewConceptsContent() { return callPlanApi('review_concepts_content'); }
function reviewConceptsDelivery() { return callPlanApi('review_concepts_delivery'); }
function reviewConceptsMaterials() { return callPlanApi('review_concepts_materials'); }

// Concepts - Remove 6 suggest functions, add 3
function suggestConceptsContent() { return callPlanApi('suggest_concepts_content'); }
function suggestConceptsDelivery() { return callPlanApi('suggest_concepts_delivery'); }
function suggestConceptsMaterials() { return callPlanApi('suggest_concepts_materials'); }

// Practice - Remove 5 review functions, add 3
function reviewPracticeGoals() { return callPlanApi('review_practice_goals'); }
function reviewPracticeDesign() { return callPlanApi('review_practice_design'); }
function reviewPracticeMaterials() { return callPlanApi('review_practice_materials'); }

// Practice - Remove 5 suggest functions, add 3
function suggestPracticeGoals() { return callPlanApi('suggest_practice_goals'); }
function suggestPracticeDesign() { return callPlanApi('suggest_practice_design'); }
function suggestPracticeMaterials() { return callPlanApi('suggest_practice_materials'); }
```

**Estimated Effort**: 2-3 hours

---

### Task 2.5: Update RequestId Enum

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/RequestId.cs`

**Changes**:
- Remove old RequestIds (12 for concepts, 10 for practice = 22 total)
- Add new RequestIds (6 for concepts, 6 for practice = 12 total)

**New Enum Values**:
```csharp
// Concepts Phase (6 operations, was 12)
ReviewConceptsContent,
SuggestConceptsContent,
ReviewConceptsDelivery,
SuggestConceptsDelivery,
ReviewConceptsMaterials,
SuggestConceptsMaterials,

// Concrete Practice Phase (6 operations, was 10)
ReviewPracticeGoals,
SuggestPracticeGoals,
ReviewPracticeDesign,
SuggestPracticeDesign,
ReviewPracticeMaterials,
SuggestPracticeMaterials
```

**Estimated Effort**: 1 hour

---

### Task 2.6: Update PromptFactory with Broader Prompts

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/PromptFactory.cs`

**Changes**:
- Remove 22 old prompts (12 concepts + 10 practice)
- Create 12 new prompts (6 concepts + 6 practice)

**New Prompt Examples**:

```csharp
case RequestId.SuggestConceptsContent:
    return aiRole + standardContext + contextNote +
           "\n\nBased on the topic, audience, and learning outcomes, suggest:\n" +
           "1. Essential concepts learners MUST understand (need to know)\n" +
           "2. Additional concepts that would enrich learning (good to know)\n" +
           "3. Key theses or main points to emphasize\n\n" +
           "Organize your response clearly with sections for each category.";

case RequestId.SuggestConceptsDelivery:
    return aiRole + standardContext + contextNote +
           "\n\nBased on the concepts to be taught, suggest:\n" +
           "1. A logical structure for delivering the content within the allocated time\n" +
           "2. Multi-sensory activities that engage VARK learning styles (Visual, Aural, Reading, Kinesthetic)\n" +
           "3. How to apply the six trumps principles in delivery\n\n" +
           "Provide a comprehensive delivery plan that integrates structure and activities.";

case RequestId.SuggestPracticeGoals:
    return aiRole + standardContext + contextNote +
           "\n\nBased on the learning outcomes and concepts taught, suggest:\n" +
           "1. What learners should be able to produce or demonstrate by the end of practice\n" +
           "2. Which concepts, skills, or nuances are most important to focus on\n" +
           "3. Where learners are likely to struggle most (common challenges)\n\n" +
           "Provide clear, actionable practice goals.";

case RequestId.SuggestPracticeDesign:
    return aiRole + standardContext + contextNote +
           "\n\nBased on the practice goals, suggest:\n" +
           "1. Specific practice activities that will help learners achieve the desired output\n" +
           "2. A detailed step-by-step plan for executing these activities\n" +
           "3. How to scaffold the activities appropriately\n\n" +
           "Provide a comprehensive exercise design that integrates activities and execution details.";
```

**Estimated Effort**: 4-5 hours

---

### Task 2.7: Update LessonPlanFormatter

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/LessonPlanFormatter.cs`

**Changes**:
- Remove 22 old case statements (12 concepts + 10 practice)
- Add 12 new case statements (6 concepts + 6 practice)

**New Formatter Examples**:

```csharp
case RequestId.ReviewConceptsContent:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Learning Outcomes", p => p.LearningOutcomes)
        .Add("Concepts Phase Timing", p => $"{p.Concepts.Timing} minutes")
        .Add("Content to Deliver (to review)", p => p.Concepts.ContentToDeliver)
        .Build();

case RequestId.SuggestConceptsDelivery:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Concepts Phase Timing", p => $"{p.Concepts.Timing} minutes")
        .Add("Content to Deliver", p => p.Concepts.ContentToDeliver)
        .Build();

case RequestId.ReviewPracticeGoals:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Learning Outcomes", p => p.LearningOutcomes)
        .Add("Practice Phase Timing", p => $"{p.ConcretePractice.Timing} minutes")
        .Add("Concepts Taught", p => p.Concepts.ContentToDeliver)
        .Add("Practice Goals (to review)", p => p.ConcretePractice.PracticeGoals)
        .Build();

case RequestId.SuggestPracticeDesign:
    return new FieldFormatterBuilder()
        .Add("Context", p => p.Context)
        .Add("Topic", p => p.Topic)
        .Add("Audience", p => p.Audience)
        .Add("Practice Phase Timing", p => $"{p.ConcretePractice.Timing} minutes")
        .Add("Practice Goals", p => p.ConcretePractice.PracticeGoals)
        .Build();
```

**Estimated Effort**: 3-4 hours

---

### Task 2.8: Update RequestIdConverter

**File**: `Gehtsoft.FourCDesigner/Logic/Plan/RequestIdConverter.cs`

**Changes**:
- Update string-to-enum mapping for new operation names
- Remove old mappings (22 items)
- Add new mappings (12 items)

**New Mappings**:
```csharp
private static readonly Dictionary<string, RequestId> sOperationMap = new()
{
    // ... existing mappings for overview, connections, conclusions ...

    // Concepts Phase
    ["review_concepts_content"] = RequestId.ReviewConceptsContent,
    ["suggest_concepts_content"] = RequestId.SuggestConceptsContent,
    ["review_concepts_delivery"] = RequestId.ReviewConceptsDelivery,
    ["suggest_concepts_delivery"] = RequestId.SuggestConceptsDelivery,
    ["review_concepts_materials"] = RequestId.ReviewConceptsMaterials,
    ["suggest_concepts_materials"] = RequestId.SuggestConceptsMaterials,

    // Concrete Practice Phase
    ["review_practice_goals"] = RequestId.ReviewPracticeGoals,
    ["suggest_practice_goals"] = RequestId.SuggestPracticeGoals,
    ["review_practice_design"] = RequestId.ReviewPracticeDesign,
    ["suggest_practice_design"] = RequestId.SuggestPracticeDesign,
    ["review_practice_materials"] = RequestId.ReviewPracticeMaterials,
    ["suggest_practice_materials"] = RequestId.SuggestPracticeMaterials
};
```

**Estimated Effort**: 1 hour

---

### Task 2.9: Client Storage Migration

**File**: `Gehtsoft.FourCDesigner/wwwroot/js/plan.js`

**Context**: According to DOMAIN.md, lessons are stored client-side in browser localStorage, not in database.

**Add Migration Logic**:
```javascript
function migrateLessonPlanToV2(plan) {
    if (plan.concepts) {
        // Migrate Concepts
        if (!plan.concepts.contentToDeliver && (plan.concepts.needToKnow || plan.concepts.goodToKnow || plan.concepts.theses)) {
            plan.concepts.contentToDeliver =
                `Need to Know:\n${plan.concepts.needToKnow || ''}\n\n` +
                `Good to Know:\n${plan.concepts.goodToKnow || ''}\n\n` +
                `Theses:\n${plan.concepts.theses || ''}`;
            delete plan.concepts.needToKnow;
            delete plan.concepts.goodToKnow;
            delete plan.concepts.theses;
        }

        if (!plan.concepts.deliveryApproach && (plan.concepts.structure || plan.concepts.activities)) {
            plan.concepts.deliveryApproach =
                `Structure:\n${plan.concepts.structure || ''}\n\n` +
                `Activities:\n${plan.concepts.activities || ''}`;
            delete plan.concepts.structure;
            delete plan.concepts.activities;
        }
    }

    if (plan.concretePractice) {
        // Migrate Concrete Practice
        if (!plan.concretePractice.practiceGoals && (plan.concretePractice.desiredOutput || plan.concretePractice.focusArea)) {
            plan.concretePractice.practiceGoals =
                `Desired Output:\n${plan.concretePractice.desiredOutput || ''}\n\n` +
                `Focus Areas:\n${plan.concretePractice.focusArea || ''}`;
            delete plan.concretePractice.desiredOutput;
            delete plan.concretePractice.focusArea;
        }

        if (!plan.concretePractice.practiceDesign && (plan.concretePractice.activities || plan.concretePractice.details)) {
            plan.concretePractice.practiceDesign =
                `Activities:\n${plan.concretePractice.activities || ''}\n\n` +
                `Execution Plan:\n${plan.concretePractice.details || ''}`;
            delete plan.concretePractice.activities;
            delete plan.concretePractice.details;
        }
    }

    return plan;
}

// Call during load
function loadPlanFromStorage() {
    let plan = JSON.parse(localStorage.getItem('lessonPlan'));
    if (plan) {
        plan = migrateLessonPlanToV2(plan);
        localStorage.setItem('lessonPlan', JSON.stringify(plan));
    }
    return plan;
}
```

**Estimated Effort**: 2-3 hours

---

### Task 2.10: Update Unit Tests

**File**: `Gehtsoft.FourCDesigner.Tests/Logic/Plan/`

**Changes**:
- Update all test cases for `LessonPlanFormatter` (remove 22, add 12)
- Update all test cases for `PromptFactory` (remove 22, add 12)
- Update all test cases for `RequestIdConverter` (remove 22, add 12)

**Estimated Effort**: 6-8 hours

---

### Task 2.11: Update API Tests

**File**: `Gehtsoft.FourCDesigner.ApiTests/`

**Changes**:
- Update integration tests that call plan assistance API
- Test new operation IDs
- Verify responses are appropriate for broader fields

**Estimated Effort**: 4-5 hours

---

### Task 2.12: Update Documentation

**Files**:
- `.claude/requirements/DOMAIN.md` (update data model definition)
- User-facing help text (if exists)
- API documentation (if exists)

**Changes to DOMAIN.md** (lines 103-133, 209-237):

Update Concepts structure:
```typescript
concepts : {
    timing : int,
    contentToDeliver : string,    // Essential concepts, good-to-know, and key theses
    deliveryApproach : string,    // Structure and activities
    materialsToPrepare : string
}
```

Update Concrete Practice structure:
```typescript
concretePractice : {
    timing : int,
    practiceGoals : string,      // Desired output and focus areas
    practiceDesign : string,     // Activities and execution details
    materialsToPrepare : string
}
```

**Estimated Effort**: 2-3 hours

---

## Approach 2 Summary

| Task | Estimated Effort | Impact |
|------|------------------|--------|
| 2.1: Redesign Concepts Model | 2 hours | High |
| 2.2: Redesign Practice Model | 2 hours | High |
| 2.3: Update HTML Forms | 3-4 hours | High |
| 2.4: Update JavaScript | 2-3 hours | High |
| 2.5: Update RequestId Enum | 1 hour | Medium |
| 2.6: Update PromptFactory | 4-5 hours | High |
| 2.7: Update LessonPlanFormatter | 3-4 hours | High |
| 2.8: Update RequestIdConverter | 1 hour | Medium |
| 2.9: Client Storage Migration | 2-3 hours | Medium |
| 2.10: Update Unit Tests | 6-8 hours | Critical |
| 2.11: Update API Tests | 4-5 hours | Medium |
| 2.12: Update Documentation | 2-3 hours | Low |
| **Total** | **32-42 hours** | |

---

# Comparison & Recommendations

## Side-by-Side Comparison

| Dimension | Approach 1: Prompt Refinement | Approach 2: Form Redesign |
|-----------|-------------------------------|---------------------------|
| **Effort** | 43-56 hours | 32-42 hours |
| **Complexity** | High (prompt engineering is iterative/uncertain) | Medium (structural refactoring) |
| **Risk** | High (may not fully solve the problem) | Low (aligns with AI behavior) |
| **User Experience** | Maintains fine-grained control | Simplified, but less granular |
| **Maintenance** | Ongoing tuning required | More stable |
| **Code Changes** | Mostly additive (new validators, constraints) | Significant refactoring (models, UI, tests) |
| **Testing Burden** | High (manual AI response evaluation) | Medium (standard testing) |
| **Reversibility** | High (can revert easily) | Low (breaking change) |
| **Long-term Stability** | Uncertain (depends on AI model behavior) | High (structure matches AI nature) |

---

## Detailed Analysis

### Approach 1 Strengths
1. **Preserves Granularity**: Teachers retain fine-grained control over each aspect
2. **Non-Breaking**: Existing forms, data models, and user workflows remain unchanged
3. **Iterative**: Can implement and test incrementally
4. **Educational Value**: Fine-grained fields guide teachers through instructional design process

### Approach 1 Weaknesses
1. **Fighting AI Nature**: LLMs are trained to think holistically - constraining them is difficult
2. **Ongoing Maintenance**: Prompts will need continuous refinement as AI models evolve
3. **Uncertain Success**: No guarantee that stricter prompts will fully solve the problem
4. **Validation Complexity**: Detecting overgeneralization programmatically is challenging
5. **User Frustration**: If AI still generalizes, users experience retry loops and delays

---

### Approach 2 Strengths
1. **Aligns with AI Strength**: Leverages what LLMs do naturally (holistic thinking)
2. **Reduced Complexity**: Fewer prompts (12 vs 34 for these phases)
3. **Lower Maintenance**: Prompts are more stable over time
4. **Faster Development**: Less time overall, more predictable outcomes
5. **Better AI Responses**: AI gives comprehensive, contextual answers
6. **Easier Testing**: Standard software testing, not manual AI evaluation

### Approach 2 Weaknesses
1. **Loss of Granularity**: Teachers lose some fine-grained guidance
2. **Breaking Change**: Requires data migration and retraining users
3. **Less Scaffolding**: Reduced structure may be harder for novice instructional designers
4. **Larger Textareas**: Users might get longer responses that need manual parsing

---

## Risk Assessment

### Approach 1 Risks
- **Technical Risk**: High - Prompt engineering is more art than science
- **Timeline Risk**: High - Testing requires extensive manual review of AI outputs
- **Effectiveness Risk**: High - May only partially solve the problem
- **Future Risk**: High - Changes to Claude/AI models could break prompts

### Approach 2 Risks
- **User Adoption Risk**: Medium - Users need to adapt to new form structure
- **Data Migration Risk**: Low - Client-side only, migration logic is straightforward
- **Functional Risk**: Low - Standard refactoring with clear requirements

---

## Recommendation: **Approach 2 (Form Redesign)**

### Reasoning

1. **"Don't Fight the River"**: AI models are fundamentally designed for holistic, contextual thinking. Trying to constrain them into narrow boxes is swimming upstream.

2. **Effort vs. Certainty**: Approach 2 takes 25% less time (32-42 vs 43-56 hours) with much higher certainty of success.

3. **Long-Term Maintainability**: Form structure is stable; prompt engineering requires continuous tuning.

4. **Better User Experience**: Users get comprehensive, thoughtful responses rather than potentially fragmented or retry-requiring answers.

5. **Cleaner Architecture**: Simpler codebase with fewer edge cases.

### Addressing the Granularity Concern

To mitigate the loss of fine-grained control:

**Add Inline Guidance in Field Help Text**:
```html
<label for="concepts_content">What to Teach</label>
<p class="field-help">
    Consider organizing your response as:
    <br>• <strong>Need to Know:</strong> Essential concepts
    <br>• <strong>Good to Know:</strong> Optional enrichment
    <br>• <strong>Key Theses:</strong> Main points to emphasize
</p>
```

**Use AI Prompts to Structure Responses**:
The prompts can guide AI to return structured responses:
```
Suggest:
1. Essential concepts learners MUST understand (need to know)
2. Additional concepts that would enrich learning (good to know)
3. Key theses or main points to emphasize

Organize your response clearly with sections for each category.
```

This gives users the best of both worlds:
- Holistic AI responses that consider full context
- Structured output that maintains logical separation

---

## Alternative: Hybrid Approach

If you want to **test Approach 1 first** before committing to Approach 2:

### Phase 1 (2-3 weeks): Quick Prompt Refinement
- Implement Task 1.1 (Scope Constraints) and Task 1.3 (Conditional VARK/Trumps)
- Test with real users
- Measure success: Do responses stay focused?

### Phase 2 (Decision Point):
- **If successful**: Continue with Approach 1 (Tasks 1.4-1.6)
- **If unsuccessful**: Pivot to Approach 2

This limits risk but adds timeline overhead.

---

## Summary

**Recommended**: **Approach 2 (Form Redesign)** - 32-42 hours
- Faster, more certain, easier to maintain
- Better alignment with AI capabilities
- Cleaner architecture

**Alternative**: **Hybrid Approach** - Test Approach 1 quickly first (Tasks 1.1 + 1.3 = ~7-10 hours), then decide whether to continue or pivot to Approach 2.
