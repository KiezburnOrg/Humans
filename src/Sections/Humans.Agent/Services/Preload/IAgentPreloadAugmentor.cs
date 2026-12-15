namespace Humans.Agent.Services.Preload;

/// <summary>Produces the non-section chunks (access matrix, section-help glossaries, route map,
/// FAQ) that round out the cacheable preload, rendered from <c>Humans.Base</c>'s shared help
/// registries. Each leaves out what belongs to a switched-off section (<c>ISectionSwitches</c>).</summary>
internal interface IAgentPreloadAugmentor
{
    string BuildAccessMatrixMarkdown(IReadOnlySet<string> switchedOff);
    string BuildGlossariesMarkdown(IReadOnlySet<string> switchedOff);
    string BuildRouteMapMarkdown(IReadOnlySet<string> switchedOff);
    string BuildFaqMarkdown(IReadOnlySet<string> switchedOff);
}
