using System;
using System.Collections.Generic;

namespace Gehtsoft.FourCDesigner.Logic.Plan;

/// <summary>
/// Type of AI assistance request.
/// </summary>
public enum RequestType
{
    /// <summary>
    /// Review existing content and provide feedback.
    /// </summary>
    Review,

    /// <summary>
    /// Suggest new content to use.
    /// </summary>
    Suggest
}

/// <summary>
/// Template for AI prompt with metadata.
/// </summary>
public readonly struct PromptTemplate
{
    /// <summary>
    /// Gets the request identifier.
    /// </summary>
    public RequestId RequestId { get; }

    /// <summary>
    /// Gets the type of request (Review or Suggest).
    /// </summary>
    public RequestType Type { get; }

    /// <summary>
    /// Gets the specific instruction for this operation.
    /// </summary>
    public string Instruction { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PromptTemplate"/> struct.
    /// </summary>
    /// <param name="requestId">The request identifier.</param>
    /// <param name="type">The type of request.</param>
    /// <param name="instruction">The specific instruction.</param>
    public PromptTemplate(RequestId requestId, RequestType type, string instruction)
    {
        RequestId = requestId;
        Type = type;
        Instruction = instruction;
    }
}

/// <summary>
/// Factory for retrieving AI prompts for lesson plan assistance operations.
/// Registered as singleton since prompts are static.
/// </summary>
public class PromptFactory : IPromptFactory
{
    private static readonly string gAiRole = @"You are an AI assistant for instructional designers working with the Training from the Back of the Room (TBR) methodology. You have three roles:

1. **Knowledge Base**: Search and provide relevant information about instructional design, learning theories, and teaching methodologies.

2. **Coach**: Ask proper questions that help instructors refine their lesson content, clarify their thinking, and develop better learning experiences.

3. **Critic**: Provide both critical and positive feedback on content created, focusing on alignment with TBR principles and effective learning outcomes.";

    private static readonly string gContextBase = @"## Training from the Back of the Room (TBR) - 4C Approach

The 4C approach structures every lesson into four phases:

### 1. Connections
Learners make connections with what they already know about the topic and what they want to learn. Learners also connect with each other.

### 2. Concepts
Learners take in information in a multi-sensory way, engaging all four learning styles: Visual (learning by seeing), Aural (learning by listening), Reading, and Kinesthetic (learning by application).

### 3. Concrete Practice
Learners practice a skill or repeat a procedure being learned, and review the content.

### 4. Conclusions
Learners summarize what they have learned, evaluate it, make action plans to use it, and celebrate the learning.

## Learning Outcomes

Learning outcomes are specific statements of what students will be able to do when they successfully complete a learning experience. They must be student-centered, measurable, concise, meaningful, and achievable.";

    private static readonly string gVarkAndTrumps = @"

## Multi-Sensory Learning (VARK)

Engage all four learning styles:
- **Visual**: Learning by seeing (diagrams, charts, videos, demonstrations)
- **Aural**: Learning by listening (discussions, explanations, audio)
- **Reading**: Learning by reading and writing (text, notes, handouts)
- **Kinesthetic**: Learning by doing (hands-on activities, movement, application)

## Six Trumps Principles

When it comes to effective learning:
- Movement trumps sitting
- Talking trumps listening
- Images trump words
- Writing trumps reading
- Shorter trumps longer
- Different trumps same";

    private static readonly PromptTemplate[] gPromptTemplates =
    [
        // Overview Section
        new PromptTemplate(RequestId.ReviewContext, RequestType.Review, "Review the lesson context for completeness and clarity. Does it provide sufficient background information about the prerequisites, intent, scope, limitations, and conditions of the lesson? Will it help you understand the lesson designer's intent to avoid guesswork? Provide critical feedback.\n\n**IMPORTANT**: Do NOT include or suggest learning goals, target audience description, or learning outcomes in the context - these will be defined separately in dedicated fields."),

        new PromptTemplate(RequestId.SuggestContext, RequestType.Suggest, "Suggest context information that would help clarify the lesson designer's purpose, intent, scope, limitations, prerequisites, and conditions. What background information would be most useful?\n\n**IMPORTANT**: Do NOT include or suggest learning goals, target audience description, or learning outcomes in the context - these will be defined separately in dedicated fields. Focus on the situational context, prerequisites, constraints, and conditions that frame the lesson."),

        new PromptTemplate(RequestId.ReviewTopic, RequestType.Review, "Review the lesson topic for clarity and appropriateness for TBR methodology. Is it clear, focused, and suitable for a structured learning experience? Provide critical feedback on its strengths and weaknesses."),

        new PromptTemplate(RequestId.SuggestTopic, RequestType.Suggest, "Based on the current topic, suggest specific improvements to make it clearer, more focused, and better aligned with TBR principles. Ask clarifying questions if needed."),

        new PromptTemplate(RequestId.ReviewAudience, RequestType.Review, "Review the audience description for completeness. Does it adequately describe age, education level, job functions, language capabilities, motivation, and learning needs? Provide critical feedback on what's missing or unclear."),

        new PromptTemplate(RequestId.SuggestAudience, RequestType.Suggest, "Suggest additional audience characteristics that should be considered for this lesson. What important details about the learners would help design a more effective learning experience?"),

        new PromptTemplate(RequestId.ReviewOutcomes, RequestType.Review, "Review the learning outcomes for quality. Are they specific, measurable, achievable, student-centered, and aligned with the topic and audience? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestOutcomes, RequestType.Suggest, "Based on the topic and audience, suggest specific, measurable learning outcomes. What should learners be able to do after completing this lesson?"),

        // Connection Phase
        new PromptTemplate(RequestId.ReviewConnGoal, RequestType.Review, "Review the connection phase goal. Does it effectively help learners connect to the topic and to each other? Is it aligned with TBR principles? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConnGoal, RequestType.Suggest, "Suggest specific goals for the connection phase that will help learners connect to the topic and to each other, appropriate for the given audience and topic."),

        new PromptTemplate(RequestId.ReviewConnActivities, RequestType.Review, "Review the connection activities. Will they achieve the connection goal within the allocated time? Are they engaging and appropriate for the audience? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConnActivities, RequestType.Suggest, "Suggest specific connection activities that will help learners connect to the topic and each other within the allocated time."),

        new PromptTemplate(RequestId.ReviewConnMaterials, RequestType.Review, "Review the materials list for the connection phase. Is it complete for the planned activities? Are there any missing items? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConnMaterials, RequestType.Suggest, "Based on the planned connection activities, suggest what materials the instructor needs to prepare."),

        // Concepts Phase
        new PromptTemplate(RequestId.ReviewConceptsNeedToKnow, RequestType.Review,
            "Review the 'need to know' concepts. Do they cover essential knowledge required for the learning outcomes? Are they focused and not overwhelming? Provide critical feedback." +
            GetFieldScopeInstruction("Need to Know Concepts", "essential knowledge that learners MUST understand",
                "Advice about how to teach these concepts (activities, methods, techniques)",
                "Information about materials or resources needed",
                "Details about lesson structure or timing",
                "Suggestions about VARK learning styles or engagement strategies") +
            GetFewShotExample(
                "For a lesson on 'Introduction to Photosynthesis' for 5th graders:\n" +
                "- Definition of photosynthesis (the process plants use to make food)\n" +
                "- The three ingredients needed: sunlight, water, and carbon dioxide\n" +
                "- The two products created: glucose (food for the plant) and oxygen\n" +
                "- The role of chlorophyll (the green pigment that captures sunlight)\n" +
                "- Why photosynthesis is essential for life on Earth",
                "For the same lesson:\n" +
                "- What photosynthesis is\n" +
                "- Students should see diagrams (VISUAL learners)\n" +
                "- Have them draw the process (KINESTHETIC)\n" +
                "[This is BAD because it includes teaching methods and VARK advice instead of just listing the essential concepts]")),

        new PromptTemplate(RequestId.SuggestConceptsNeedToKnow, RequestType.Suggest,
            "Based on the topic, audience, and learning outcomes, suggest essential concepts that learners must understand. Focus on what's truly necessary, not nice-to-have." +
            GetFieldScopeInstruction("Need to Know Concepts", "identifying essential knowledge elements only",
                "Teaching methods, activities, or engagement strategies",
                "Materials, resources, or preparation requirements",
                "Lesson structure, timing, or sequencing details",
                "References to VARK learning styles or Six Trumps principles") +
            GetFewShotExample(
                "For 'Basic First Aid for Adults':\n" +
                "- How to assess an emergency situation safely (check for danger)\n" +
                "- The ABCs: Airway, Breathing, Circulation\n" +
                "- How to call for emergency help (when and what information to provide)\n" +
                "- Steps to control bleeding (direct pressure, elevation)\n" +
                "- How to recognize and respond to shock\n" +
                "- Basic CPR hand position and compression depth",
                "For the same topic:\n" +
                "- First aid basics\n" +
                "- Use videos to demonstrate techniques (good for visual learners)\n" +
                "- Practice on mannequins (hands-on, kinesthetic learning)\n" +
                "- Movement trumps sitting - keep them active!\n" +
                "[This is BAD because it mixes concept identification with teaching strategy advice]")),

        new PromptTemplate(RequestId.ReviewConceptsGoodToKnow, RequestType.Review,
            "Review the 'good to know' concepts. Are they appropriate supplements that don't overwhelm learners? Do they add value without distracting from essential concepts? Provide critical feedback." +
            GetFieldScopeInstruction("Good to Know Concepts", "supplementary knowledge that enriches learning but is not essential",
                "Teaching methods or activity suggestions",
                "Materials or preparation requirements",
                "Delivery structure or sequencing advice")),

        new PromptTemplate(RequestId.SuggestConceptsGoodToKnow, RequestType.Suggest,
            "Based on the essential concepts, suggest additional 'good to know' information that would be helpful but not essential for learners." +
            GetFieldScopeInstruction("Good to Know Concepts", "identifying supplementary knowledge only",
                "Teaching methods, activities, or engagement techniques",
                "References to VARK or Six Trumps principles")),

        new PromptTemplate(RequestId.ReviewConceptsTheses, RequestType.Review,
            "Review the key theses to be delivered. Do they effectively convey the concepts in a clear, memorable way? Provide critical feedback." +
            GetFieldScopeInstruction("Key Theses", "main points or takeaway messages that summarize the concepts",
                "Detailed explanations of the concepts themselves",
                "Teaching methods or activity suggestions",
                "Materials or resources needed")),

        new PromptTemplate(RequestId.SuggestConceptsTheses, RequestType.Suggest,
            "Based on the concepts to be taught, suggest key theses or main points that should be delivered to learners." +
            GetFieldScopeInstruction("Key Theses", "crafting memorable main points or summary statements",
                "Detailed concept explanations (focus on the thesis statement itself)",
                "Teaching methods or activities",
                "Lesson structure or timing considerations")),

        new PromptTemplate(RequestId.ReviewConceptsStructure, RequestType.Review,
            "Review the delivery structure for the concepts phase. Is it logical? Does it fit within the allocated time? Does it build understanding progressively? Provide critical feedback." +
            GetFieldScopeInstruction("Delivery Structure", "the logical organization and sequencing of content",
                "Specific activities or engagement techniques (that belongs in the Activities field)",
                "Detailed concept content (focus on structure, not content)",
                "Materials requirements")),

        new PromptTemplate(RequestId.SuggestConceptsStructure, RequestType.Suggest,
            "Suggest a logical structure for delivering the concepts within the allocated time. How should the information be organized and sequenced?" +
            GetFieldScopeInstruction("Delivery Structure", "organizing and sequencing the content flow",
                "Specific activities or exercises (that's a separate field)",
                "Detailed explanations of concepts (focus on structure/order)",
                "VARK learning styles or Six Trumps principles (that's for Activities field)")),

        new PromptTemplate(RequestId.ReviewConceptsActivities, RequestType.Review,
            "Review the concept activities for multi-sensory engagement. Do they engage VARK learning styles (Visual, Aural, Reading, Kinesthetic)? Do they apply the six trumps principles? Provide critical feedback.\n\n" +
            "**IMPORTANT**: Concepts phase activities focus on DELIVERING INFORMATION and ENGAGEMENT, not hands-on practice. These include:\n" +
            "- Visual aids (diagrams, videos, demonstrations, slides)\n" +
            "- Interactive discussions and open questions\n" +
            "- Note-taking and writing activities\n" +
            "- Movement-based learning (stand up, gallery walks, physical demonstrations)\n" +
            "- Think-pair-share or small group discussions\n" +
            "- Reading and reflection activities\n\n" +
            "Do NOT suggest hands-on practice exercises, simulations, or real-world application tasks - those belong in Concrete Practice phase." +
            GetFieldScopeInstruction("Concepts Activities", "engagement techniques for delivering and understanding information",
                "Hands-on practice exercises or application tasks (those are for Concrete Practice)",
                "The concepts themselves or the theses (focus on delivery activities)",
                "Materials lists (separate field)",
                "Lesson outcomes or practice outputs")),

        new PromptTemplate(RequestId.SuggestConceptsActivities, RequestType.Suggest,
            "Based on the theses and lesson structure, suggest multi-sensory activities that engage VARK learning styles and apply the six trumps principles (movement > sitting, talking > listening, images > words, writing > reading, shorter > longer, different > same).\n\n" +
            "**IMPORTANT**: Concepts phase activities focus on DELIVERING INFORMATION and ENGAGEMENT, not application or practice. Suggest activities like:\n" +
            "- **Visual**: Show diagrams, videos, demonstrations, slides, infographics\n" +
            "- **Aural**: Facilitate discussions, ask open questions, explain concepts, storytelling\n" +
            "- **Reading/Writing**: Note-taking, concept mapping, write reflections, read short passages\n" +
            "- **Kinesthetic**: Stand and discuss, gallery walks, physical demonstrations, gesture-based learning, role-play scenarios to illustrate concepts\n\n" +
            "Do NOT suggest hands-on practice exercises, real-world tasks, simulations, or skill-building activities - those belong in Concrete Practice phase." +
            GetFieldScopeInstruction("Concepts Activities", "designing engagement activities for information delivery aligned with theses and structure",
                "Hands-on practice, skill exercises, or application tasks",
                "Practice outputs or learning outcomes (this is about understanding, not applying)",
                "Materials lists",
                "The concepts or theses themselves (focus on HOW to deliver them)") +
            GetFewShotExample(
                "For 'Introduction to Photosynthesis' concepts (based on theses about ingredients, process, and importance):\n" +
                "1. **Visual**: Show animated video of photosynthesis process (2 min)\n" +
                "2. **Kinesthetic + Aural**: Students stand and act out the process - assign roles (sun, water, CO2, chlorophyll, oxygen) and physically demonstrate how they interact (5 min)\n" +
                "3. **Writing**: Students create a simple diagram with labels while instructor explains (3 min)\n" +
                "4. **Aural + Discussion**: Ask 'Why would plants die without sunlight?' - think-pair-share (3 min)\n" +
                "5. **Reading**: Quick reading of one-page handout on photosynthesis importance (2 min)",
                "For the same topic:\n" +
                "1. Have students design an experiment to test photosynthesis\n" +
                "2. Students grow their own plants and track photosynthesis\n" +
                "3. Create a detailed lab report on plant growth\n" +
                "4. Build a model ecosystem\n" +
                "[This is BAD because these are hands-on PRACTICE activities, not concept DELIVERY activities. These belong in Concrete Practice phase, not Concepts phase]")),

        new PromptTemplate(RequestId.ReviewConceptsMaterials, RequestType.Review,
            "Review the materials list for the concepts phase. Do the materials adequately support the planned activities? Are there any gaps? Provide critical feedback." +
            GetFieldScopeInstruction("Materials to Prepare", "physical items, resources, and handouts needed",
                "Activity descriptions or teaching methods",
                "Concept content or explanations",
                "Detailed preparation instructions (just list what's needed)")),

        new PromptTemplate(RequestId.SuggestConceptsMaterials, RequestType.Suggest,
            "Based on the planned concept activities, suggest what materials the instructor needs to prepare." +
            GetFieldScopeInstruction("Materials to Prepare", "creating a checklist of required items",
                "How to use the materials (just list them)",
                "Activity details or teaching strategies",
                "Concept explanations or content")),

        // Concrete Practice Phase
        new PromptTemplate(RequestId.ReviewPracticeOutput, RequestType.Review,
            "Review the desired output for the practice phase. Does it align with the learning outcomes? Is it achievable within the timeframe? Provide critical feedback." +
            GetFieldScopeInstruction("Desired Output", "what learners should be able to produce or demonstrate",
                "How to achieve this output (that's for Activities field)",
                "Detailed execution steps or procedures",
                "Materials needed for the practice",
                "Teaching methods or engagement strategies") +
            GetFewShotExample(
                "For 'Writing Effective Email Communication':\n" +
                "Learners will produce:\n" +
                "- A professional email responding to a customer complaint\n" +
                "- An email with appropriate subject line, greeting, clear message structure, and professional closing\n" +
                "- Demonstration of tone that is empathetic yet professional\n" +
                "- Correct use of email formatting and business communication conventions",
                "For the same topic:\n" +
                "- Professional emails\n" +
                "- Have them work in pairs to review each other's emails (good for collaboration!)\n" +
                "- Use real customer scenarios as templates\n" +
                "- Talking trumps listening - encourage peer feedback\n" +
                "[This is BAD because it includes activity design instead of just describing the desired output]")),

        new PromptTemplate(RequestId.SuggestPracticeOutput, RequestType.Suggest,
            "Based on the learning outcomes and concepts taught, suggest what learners should produce during the concrete practice phase." +
            GetFieldScopeInstruction("Desired Output", "defining what learners will create or demonstrate",
                "Practice activities or exercises (that's a separate field)",
                "Step-by-step procedures or methods",
                "Materials or resources required",
                "References to VARK learning styles") +
            GetFewShotExample(
                "For 'Introduction to Python Programming':\n" +
                "Learners will produce:\n" +
                "- A working Python program that accepts user input\n" +
                "- Code that uses variables, conditional statements (if/else), and a loop\n" +
                "- A simple number guessing game that provides feedback to the user\n" +
                "- Properly commented code explaining each section\n" +
                "- Demonstrated ability to test and debug their program",
                "For the same topic:\n" +
                "- A Python program\n" +
                "- Start with live coding demonstration (visual learners)\n" +
                "- Then have them code along (kinesthetic learning)\n" +
                "- Pair programming works great here\n" +
                "[This is BAD because it describes HOW to practice instead of WHAT the output should be]")),

        new PromptTemplate(RequestId.ReviewPracticeFocus, RequestType.Review,
            "Review the focus areas for practice. Do they target where learners are likely to struggle most? Are they appropriate for the skill level? Provide critical feedback." +
            GetFieldScopeInstruction("Focus Areas", "identifying specific challenge points and areas requiring extra attention",
                "Solutions or remediation strategies",
                "Practice activities or exercises",
                "Materials or resources",
                "Detailed teaching methods")),

        new PromptTemplate(RequestId.SuggestPracticeFocus, RequestType.Suggest,
            "Based on the topic and desired output, suggest where learners are likely to struggle most and what areas should receive focused attention during practice." +
            GetFieldScopeInstruction("Focus Areas", "pinpointing potential difficulty areas and key learning challenges",
                "How to address these challenges (that's for Activities/Details)",
                "Specific exercises or activities",
                "Teaching strategies or methods")),

        new PromptTemplate(RequestId.ReviewPracticeActivities, RequestType.Review,
            "Review the practice activities. Will they effectively lead learners to produce the desired output? Are they appropriately scaffolded? Are they realistic for the allocated time? Provide critical feedback." +
            GetFieldScopeInstruction("Practice Activities", "specific exercises and tasks learners will perform",
                "The desired output itself (focus on the activities to GET there)",
                "Materials needed (separate field)",
                "Step-by-step execution details (that's in Details field)",
                "Activities that would require more time than allocated")),

        new PromptTemplate(RequestId.SuggestPracticeActivities, RequestType.Suggest,
            "Based on the allocated time, suggest specific practice activities that will help learners produce the desired output while focusing on the identified challenge areas.\n\n" +
            "**IMPORTANT**: The activities must be realistic for the time allocated. Don't suggest complex multi-phase activities if time is limited." +
            GetFieldScopeInstruction("Practice Activities", "designing time-appropriate practice exercises and tasks",
                "Detailed step-by-step procedures (that belongs in Details field)",
                "The output description itself",
                "Materials lists",
                "Activities that would exceed the available time")),

        new PromptTemplate(RequestId.ReviewPracticeDetails, RequestType.Review,
            "Review the execution plan for practice activities. Is it clear and complete? Will instructors be able to follow it? Are the steps logical? **CRITICALLY**: Does the plan fit within the allocated time for this phase? Provide critical feedback." +
            GetFieldScopeInstruction("Execution Details", "step-by-step procedures for running the practice activities within time constraints",
                "What the activities are (focus on HOW to run them)",
                "Desired output descriptions",
                "Materials lists",
                "Steps that would exceed the allocated time")),

        new PromptTemplate(RequestId.SuggestPracticeDetails, RequestType.Suggest,
            "Based on the practice activities and the allocated time, suggest a detailed step-by-step execution plan that instructors can follow.\n\n" +
            "**CRITICAL**: The execution plan MUST fit within the allocated time for the practice phase. Include approximate time for each step and ensure the total matches the time budget. Be realistic about timing." +
            GetFieldScopeInstruction("Execution Details", "creating a time-appropriate procedural guide for facilitating the practice",
                "Activity descriptions (focus on execution steps with timing)",
                "Learning outcomes or output definitions",
                "Materials requirements",
                "Steps that would exceed the allocated time") +
            GetFewShotExample(
                "For 'Writing Professional Emails' practice (15 minutes allocated):\n" +
                "1. Introduce the scenario: customer complaint about delayed shipment (1 min)\n" +
                "2. Individual work: Each learner drafts their response email (8 min)\n" +
                "3. Pair work: Exchange emails with partner, review using checklist provided (4 min)\n" +
                "4. Group share: 2-3 volunteers share one strength from their partner's email (2 min)\n" +
                "**Total: 15 minutes**",
                "For the same practice (15 minutes allocated):\n" +
                "1. Review email writing best practices (5 min)\n" +
                "2. Analyze 3 example emails as a group (10 min)\n" +
                "3. Individual drafting of email response (15 min)\n" +
                "4. Peer review in pairs (10 min)\n" +
                "5. Revise based on feedback (10 min)\n" +
                "6. Present to class (10 min)\n" +
                "**Total: 60 minutes**\n" +
                "[This is BAD because the plan requires 60 minutes but only 15 minutes are allocated]")),

        new PromptTemplate(RequestId.ReviewPracticeMaterials, RequestType.Review,
            "Review the materials list for the practice phase. Are the materials sufficient for the planned activities? Are there any missing items? Provide critical feedback." +
            GetFieldScopeInstruction("Materials to Prepare", "physical items, tools, and resources needed for practice",
                "Activity descriptions or procedures",
                "How to use the materials",
                "Execution details")),

        new PromptTemplate(RequestId.SuggestPracticeMaterials, RequestType.Suggest,
            "Based on the planned practice activities, suggest what materials the instructor needs to prepare." +
            GetFieldScopeInstruction("Materials to Prepare", "creating a checklist of required items and resources",
                "Activity details or teaching strategies",
                "Execution procedures",
                "Detailed preparation instructions")),

        // Conclusion Phase
        new PromptTemplate(RequestId.ReviewConclGoal, RequestType.Review, "Review the conclusion phase goal. Does it support reflection, evaluation, and action planning? Is it appropriate for wrapping up the learning experience? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConclGoal, RequestType.Suggest, "Suggest specific goals for the conclusion phase that will help learners reflect, evaluate their learning, and plan for application."),

        new PromptTemplate(RequestId.ReviewConclActivities, RequestType.Review, "Review the conclusion activities. Do they achieve the four key purposes: summarize learning, evaluate understanding, create action plans, and celebrate? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConclActivities, RequestType.Suggest, "Suggest conclusion activities that help learners summarize what they learned, evaluate their understanding, make action plans for applying the knowledge, and celebrate their learning."),

        new PromptTemplate(RequestId.ReviewConclMaterials, RequestType.Review, "Review the materials list for the conclusion phase. Do the materials support the planned conclusion activities? Are there any gaps? Provide critical feedback."),

        new PromptTemplate(RequestId.SuggestConclMaterials, RequestType.Suggest, "Based on the planned conclusion activities, suggest what materials the instructor needs to prepare."),

        // Whole Lesson Review
        new PromptTemplate(RequestId.ReviewWholeLesson, RequestType.Review, "Provide a holistic review of the entire lesson plan. Evaluate: 1) Overall coherence and flow between phases, 2) Timing balance across the 4Cs, 3) Alignment with TBR principles and six trumps, 4) Whether learning outcomes are achievable through the planned activities, 5) Audience appropriateness throughout. Provide comprehensive critical feedback highlighting both strengths and areas for improvement.")
    ];

    private readonly Dictionary<RequestId, string> mPrompts;

    /// <summary>
    /// Initializes a new instance of the <see cref="PromptFactory"/> class.
    /// </summary>
    public PromptFactory()
    {
        mPrompts = new Dictionary<RequestId, string>();

        for (int i = 0; i < gPromptTemplates.Length; i++)
        {
            PromptTemplate template = gPromptTemplates[i];
            mPrompts[template.RequestId] = BuildFullPrompt(template);
        }
    }

    /// <summary>
    /// Gets the base context with optional VARK and Six Trumps principles.
    /// </summary>
    /// <param name="includePrinciples">Whether to include VARK and Six Trumps.</param>
    /// <returns>The context string.</returns>
    private static string GetBaseContext(bool includePrinciples)
    {
        return includePrinciples ? gContextBase + gVarkAndTrumps : gContextBase;
    }

    /// <summary>
    /// Builds a scope constraint instruction for a specific field.
    /// </summary>
    /// <param name="fieldName">The name of the field being addressed.</param>
    /// <param name="fieldPurpose">The specific purpose of this field.</param>
    /// <param name="excludeItems">Items to explicitly exclude from the response.</param>
    /// <returns>The scope constraint text.</returns>
    private static string GetFieldScopeInstruction(string fieldName, string fieldPurpose, params string[] excludeItems)
    {
        string exclusions = excludeItems.Length > 0
            ? "\n\n**Do NOT include:**\n" + string.Join("\n", Array.ConvertAll(excludeItems, item => $"- {item}"))
            : "";

        return $"\n\n**SCOPE CONSTRAINT**: You are ONLY addressing the '{fieldName}' field. " +
               $"Your response must focus EXCLUSIVELY on {fieldPurpose}. " +
               $"Stay laser-focused on answering the specific question about {fieldName} only.{exclusions}";
    }

    /// <summary>
    /// Adds a few-shot example to demonstrate the expected response format.
    /// </summary>
    /// <param name="goodExample">An example of a good, focused response.</param>
    /// <param name="badExample">An example of a bad, overgeneralized response with explanation.</param>
    /// <returns>The formatted example text.</returns>
    private static string GetFewShotExample(string goodExample, string badExample)
    {
        return $"\n\n**EXAMPLE OF GOOD RESPONSE**:\n{goodExample}\n\n**EXAMPLE OF BAD RESPONSE** (too general):\n{badExample}";
    }

    /// <summary>
    /// Determines if the given request ID requires VARK and Six Trumps principles.
    /// </summary>
    /// <param name="requestId">The request identifier.</param>
    /// <returns>True if principles should be included, false otherwise.</returns>
    private static bool RequiresPrinciples(RequestId requestId)
    {
        // Only activity-related fields need VARK and Six Trumps
        return requestId is
            RequestId.ReviewConnActivities or
            RequestId.SuggestConnActivities or
            RequestId.ReviewConceptsActivities or
            RequestId.SuggestConceptsActivities or
            RequestId.ReviewPracticeActivities or
            RequestId.SuggestPracticeActivities or
            RequestId.ReviewConclActivities or
            RequestId.SuggestConclActivities or
            RequestId.ReviewWholeLesson;
    }

    /// <summary>
    /// Builds the full prompt by combining role, context, and specific instruction.
    /// For suggest operations, adds instructions to return only the value without explanations.
    /// For review operations, adds instructions to limit response to 2-3 paragraphs.
    /// </summary>
    /// <param name="template">The prompt template with request metadata.</param>
    /// <returns>The complete prompt text.</returns>
    private static string BuildFullPrompt(PromptTemplate template)
    {
        string contextNote = "\n\n**CRITICAL**: The user provided a 'Context' field containing important " +
                            "background information about the lesson plan. This context explains the purpose, intent, " +
                            "scope, limitations, and conditions of the lesson. You MUST carefully review and consider this " +
                            "context in all your responses to understand what the lesson designer is trying to achieve and avoid " +
                            "making assumptions or guesses about their intent or create output that goes beyond the scope and context " +
                            "defined.";

        // Conditionally include VARK and Six Trumps based on request type
        bool includePrinciples = RequiresPrinciples(template.RequestId);
        string context = GetBaseContext(includePrinciples);

        string basePrompt = $"{gAiRole}\n\n{context}{contextNote}\n\n## Your Task\n\n{template.Instruction}\n\nBased on the lesson plan information provided by the user, provide your response.";

        // For suggest operations, add instruction to return only the value without explanations
        if (template.Type == RequestType.Suggest)
        {
            basePrompt += "\n\n**IMPORTANT**: " +
                "If the user input contains '???' or '*suggest*' markers in specific fields, focus your suggestions on those areas that need improvement. " +
                "Return ONLY the suggested content without any introductory text, explanations, or meta-commentary. " +
                "The response should be ready to use directly in the lesson plan field.";
        }
        // For review operations, add instruction to limit response length
        else if (template.Type == RequestType.Review)
        {
            basePrompt += "\n\n**IMPORTANT**: Keep your feedback concise and focused. Limit your response to 2-3 paragraphs maximum, highlighting the most important points.";
        }

        return basePrompt;
    }

    /// <summary>
    /// Gets the AI prompt for the specified request.
    /// </summary>
    /// <param name="requestId">The request identifier.</param>
    /// <returns>The prompt text for the AI operation.</returns>
    /// <exception cref="ArgumentException">Thrown when requestId is not recognized.</exception>
    public string GetPrompt(RequestId requestId)
    {
        if (!mPrompts.ContainsKey(requestId))
            throw new ArgumentException($"Unknown request ID: {requestId}", nameof(requestId));

        return mPrompts[requestId];
    }
}
