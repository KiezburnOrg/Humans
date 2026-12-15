using Humans.LLMs.Contracts;

namespace Humans.Agent.Models;

/// <summary>
/// Regenerated on demand, never stored: it shows the current corpus, prompt and user snapshot, not what any past turn
/// sent. <see cref="RecordedRequestTokens"/> is what the provider reported for the conversation's latest turn that kept
/// it; without one, <see cref="SystemPromptTokens"/> is an estimate of the system prompt alone.
/// </summary>
internal sealed record AgentPromptPreview(
    string Model,
    string SystemPrompt,
    string UserContextTail,
    IReadOnlyList<LLMToolDefinition> Tools,
    IReadOnlyList<AgentPromptHistoryTurn> ReplayedHistory,
    int? SystemPromptTokens,
    int? RecordedRequestTokens = null,
    NodaTime.Instant? RecordedAt = null);

internal sealed record AgentPromptHistoryTurn(string Role, string Text);
