using System.Text;
using Humans.Agent.Contracts;
using Humans.Base.Interfaces;
using Humans.Base.Models;

namespace Humans.Agent.Services.Preload;

internal sealed class AgentPreloadAugmentor(
    IEnumerable<ISectionAccessMatrix> accessMatrices,
    IEnumerable<ISectionHelp> helpContributions) : IAgentPreloadAugmentor
{
    /// <summary>Contributions whose section is on: a switched-off section's pages answer 404.</summary>
    private static IEnumerable<T> SwitchedOn<T>(IEnumerable<T> contributions, IReadOnlySet<string> switchedOff)
        where T : class =>
        contributions.Where(c => !switchedOff.IsSwitchedOff(SectionSwitchboard.SwitchNameOf(c.GetType())));

    public string BuildAccessMatrixMarkdown(IReadOnlySet<string> switchedOff)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Access Matrix");
        sb.AppendLine();
        sb.AppendLine("Per section: the roles that can use each feature; \"(limited)\" marks partial/restricted access. Roles not listed for a feature do not have access.");
        // Each section contributes its own pages' rows; the flat order is theirs to declare,
        // not DI's — see AccessMatrixData.Order.
        foreach (var section in SwitchedOn(accessMatrices, switchedOff).SelectMany(c => c.AccessMatrices).OrderBy(m => m.Order))
        {
            sb.AppendLine();
            sb.AppendLine(FormattableString.Invariant($"## {section.SectionName}"));
            var rolesByFeature = section.Features
                .Select(f => (f.Name, Roles: f.RoleAccess
                    .Where(kv => kv.Value != AccessLevel.Denied)
                    .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                    .Select(kv => kv.Value == AccessLevel.Limited ? kv.Key + " (limited)" : kv.Key)
                    .ToList()))
                .Where(f => f.Roles.Count > 0);
            foreach (var group in rolesByFeature.GroupBy(f => string.Join(", ", f.Roles), StringComparer.Ordinal))
            {
                sb.AppendLine(FormattableString.Invariant(
                    $"- **{group.Key}** — {string.Join("; ", group.Select(f => f.Name))}"));
            }
        }
        return sb.ToString();
    }

    public string BuildGlossariesMarkdown(IReadOnlySet<string> switchedOff)
    {
        // Glossary keys name help-widget pages, but the model uses a heading as a fetch_section_doc argument, so
        // each block goes under the section key the tool accepts. Pages sharing a key keep their own tables: several
        // define the same term differently, so folding them would duplicate or drop a definition.
        var glossaries = SwitchedOn(helpContributions, switchedOff)
            .SelectMany(c => c.HelpEntries)
            .OrderBy(e => e.Order)
            .Where(e => e.Glossary is not null)
            .Select(g => (Section: AgentSectionKeys.TryResolve(g.Key, out var key) ? key : g.Key,
                Page: PageTitle(g.Glossary!, g.Key),
                Rows: g.Glossary!.Split('\n').Select(l => l.TrimEnd())
                    .Where(l => l.StartsWith("| **", StringComparison.Ordinal)).ToList()))
            .GroupBy(g => g.Section, StringComparer.Ordinal)
            .ToList();

        // A term row that appears verbatim on more than one page is shared: emitted once up
        // front and omitted from the per-page tables.
        var sharedRows = glossaries
            .SelectMany(g => g.SelectMany(p => p.Rows))
            .GroupBy(l => l, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.Ordinal);

        var sb = new StringBuilder();
        sb.AppendLine("# Section Glossaries");
        sb.AppendLine();
        sb.AppendLine("Each \"## <key> Glossary\" heading below is a section key you can pass to `fetch_section_doc`.");
        sb.AppendLine();
        sb.AppendLine("## Shared Terms");
        sb.AppendLine();
        sb.AppendLine("Terms used with the same meaning across sections — defined once here, omitted from the per-section tables.");
        sb.AppendLine();
        AppendTermTable(sb, glossaries.SelectMany(g => g.SelectMany(p => p.Rows))
            .Where(sharedRows.Contains).Distinct(StringComparer.Ordinal));

        foreach (var section in glossaries)
        {
            var pages = section
                .Select(p => (p.Page, Rows: p.Rows.Where(r => !sharedRows.Contains(r)).ToList()))
                .Where(p => p.Rows.Count > 0)
                .ToList();
            if (pages.Count == 0)
            {
                continue;
            }

            sb.AppendLine();
            sb.AppendLine(FormattableString.Invariant($"## {section.Key} Glossary"));
            foreach (var (page, rows) in pages)
            {
                sb.AppendLine();
                // Only worth naming the page when the key covers more than one — otherwise the
                // heading already says it.
                if (pages.Count > 1)
                {
                    sb.AppendLine(FormattableString.Invariant($"*{page}:*"));
                    sb.AppendLine();
                }
                AppendTermTable(sb, rows);
            }
        }
        return sb.ToString();
    }

    private static readonly (string Section, string Line)[] Routes =
    [
        ("Users", "- /Profile/Me — your profile"),
        ("Users", "- /Profile/Me/Emails — manage linked emails"),
        ("Consent", "- /Consent/MyData — delete account / download data (GDPR)"),
        ("Teams", "- /Teams — team directory and join requests"),
        ("Shifts", "- /Shifts — shift dashboard (if you have signup access)"),
        ("Consent", "- /Legal — required legal documents + consent status"),
        ("Issues", "- /Issues — report a bug, request a feature, or ask a question"),
        ("Agent", "- /Agent/Conversations — conversational helper (this tool's own history page)"),
    ];

    public string BuildRouteMapMarkdown(IReadOnlySet<string> switchedOff) =>
        "# Route Map\n\nCommon user-facing routes:\n" + string.Join('\n',
            Routes.Where(r => !switchedOff.IsSwitchedOff(r.Section)).Select(r => r.Line));

    /// <summary>The section each FAQ heading answers for; a heading not listed is never dropped.</summary>
    private static readonly Dictionary<string, string> FaqSections = new(StringComparer.Ordinal)
    {
        ["Tickets"] = "Tickets",
        ["Shifts"] = "Shifts",
        ["Travel"] = "Rideshare",
    };

    public string BuildFaqMarkdown(IReadOnlySet<string> switchedOff) =>
        "# Frequently Asked Questions" + Environment.NewLine + Environment.NewLine +
        "Distilled from real user questions. Prefer these answers; they are verified against the live app." +
        Environment.NewLine + Environment.NewLine + string.Join("\n\n",
            SectionHelpContent.Faq.Split("\n\n## ")
                .Select((block, i) => i == 0 ? block : "## " + block)
                .Where(block => !FaqSections.TryGetValue(block.Split('\n')[0]["## ".Length..].Trim(), out var section)
                    || !switchedOff.IsSwitchedOff(section)));

    /// <summary>Read off the "## &lt;title&gt; Glossary" heading; falls back to the glossary key.</summary>
    private static string PageTitle(string body, string glossaryKey)
    {
        var heading = body.Split('\n')
            .Select(l => l.Trim())
            .FirstOrDefault(l => l.StartsWith("## ", StringComparison.Ordinal));
        if (heading is null)
        {
            return glossaryKey;
        }
        var title = heading["## ".Length..].Trim();
        return title.EndsWith(" Glossary", StringComparison.Ordinal)
            ? title[..^" Glossary".Length]
            : title;
    }

    private static void AppendTermTable(StringBuilder sb, IEnumerable<string> rows)
    {
        sb.AppendLine("| Term | Definition |");
        sb.AppendLine("|------|-----------|");
        foreach (var row in rows)
        {
            sb.AppendLine(row);
        }
    }
}
