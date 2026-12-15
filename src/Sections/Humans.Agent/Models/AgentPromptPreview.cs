using Humans.LLMs.Contracts;

namespace Humans.Agent.Models;

/// <summary>
/// Regenerated on demand, never stored: it shows the current corpus, prompt and user snapshot, not what any past turn
/// sent. <see cref="Recorded"/> is what the provider reported for the conversation's latest turn that kept it; without
/// one, <see cref="SystemPromptTokens"/> is an estimate of the system prompt alone.
/// </summary>
internal sealed record AgentPromptPreview(
    string Model,
    string SystemPrompt,
    string UserContextTail,
    IReadOnlyList<LLMToolDefinition> Tools,
    IReadOnlyList<AgentPromptHistoryTurn> ReplayedHistory,
    int? SystemPromptTokens,
    AgentRecordedRequest? Recorded = null);

/// <summary>A turn's first provider request as reported. Input counts cache writes; cached is cache reads.</summary>
internal sealed record AgentRecordedRequest(int InputTokens, int CachedTokens, int OutputTokens, NodaTime.Instant At);

internal sealed record AgentPromptHistoryTurn(string Role, string Text);
