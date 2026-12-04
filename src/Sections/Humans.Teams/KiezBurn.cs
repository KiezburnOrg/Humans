using Humans.AuditLog.Contracts;
using Humans.Base.Constants;
using Humans.Base.Interfaces;
using Humans.Teams.Data;
using Humans.Teams.Domain;
using Humans.Teams.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Humans.Teams;

internal sealed class KiezBurnTeamsAuditActions : AuditActionContributor
{
    public static readonly AuditActionDefinition TeamSlugChanged =
        new("TeamSlugChanged", AuditKept.Forever, Verb: "changed the link of");
}

/// <summary>
/// Kiez Burn fork: the Asociados team is the Verein members, so its page lives at /Teams/members. The old slug stays
/// as the custom slug so existing links keep working. Kept out of <see cref="Section"/> so upstream edits merge cleanly.
/// </summary>
internal sealed class KiezBurnContributions : ISectionDataMigrations
{
    internal const string MembersSlugKey = "teams.members-slug";
    internal const string MembersSlug = "members";

    IEnumerable<DataMigration> ISectionDataMigrations.Migrations() =>
    [
        new(MembersSlugKey, "Teams",
            $"Move the Asociados team to /Teams/{MembersSlug}, keeping its old slug as the custom slug",
            "This entry",
            StatusAsync,
            (sp, actorUserId, ct) => MoveToMembersSlugAsync(
                sp.GetRequiredService<ITeamRepository>(), sp.GetRequiredService<IAuditLogService>(),
                sp.GetRequiredService<CachingTeamService>(), actorUserId, ct)),
    ];

    private static async Task<DataMigrationStatus> StatusAsync(IServiceProvider sp, CancellationToken ct)
    {
        var team = await sp.GetRequiredService<ITeamRepository>().GetByIdAsync(SystemTeamIds.Asociados, ct);
        return new(["Team", "Slug", "New slug"],
            team is null || string.Equals(team.Slug, MembersSlug, StringComparison.Ordinal) ? []: [[team.Name, team.Slug, MembersSlug]]);
    }

    internal static async Task<int> MoveToMembersSlugAsync(
        ITeamRepository repo, IAuditLogService auditLogService, CachingTeamService cache, Guid actorUserId,
        CancellationToken ct)
    {
        if (await repo.FindForMutationAsync(SystemTeamIds.Asociados, ct) is not { } team
            || string.Equals(team.Slug, MembersSlug, StringComparison.Ordinal))
            return 0;

        var oldSlug = team.Slug;
        team.CustomSlug = oldSlug;
        team.Slug = MembersSlug;
        var conflict = await repo.UpdateTeamAsync(team, ct);
        if (conflict != TeamUpdateConflict.None)
            throw new InvalidOperationException($"Cannot move {team.Name} to /Teams/{MembersSlug}: {conflict}");

        cache.Clear();
        await auditLogService.LogAsync(
            KiezBurnTeamsAuditActions.TeamSlugChanged, nameof(Team), team.Id,
            $"Moved {team.Name} from /Teams/{oldSlug} to /Teams/{MembersSlug}; /Teams/{oldSlug} still works",
            actorUserId);
        return 1;
    }
}
