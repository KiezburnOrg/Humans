using AwesomeAssertions;
using Humans.Audit.Contracts;
using Humans.Base.Constants;
using Humans.Base.Enums;
using Humans.Base.Interfaces;
using Humans.Teams.Data;
using Humans.Teams.Services;
using Humans.Teams.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Humans.Teams.Tests.Contributions;

/// <summary>
/// Kiez Burn: the Asociados team moves to /Teams/members once, audited, and its old slug keeps resolving.
/// </summary>
public sealed class MembersSlugMigrationTests : TeamsTestHarness
{
    private sealed class RecordingAudit : IAuditLogService
    {
        public List<(string Action, Guid Subject, Guid Actor)> Entries { get; } = [];

        public Task LogAsync(AuditActionDefinition action, string subjectType, Guid subjectId, string description) =>
            throw new NotSupportedException();

        public Task LogAsync(AuditActionDefinition action, string subjectType, Guid subjectId, string description,
            Guid? targetId, string? targetType) =>
            throw new NotSupportedException();

        public Task LogAsync(AuditActionDefinition action, string subjectType, Guid subjectId, string description,
            string jobName, Guid? targetId = null, string? targetType = null) =>
            throw new NotSupportedException();

        public Task LogAsync(AuditActionDefinition action, string subjectType, Guid subjectId, string description,
            Guid actorUserId, Guid? targetId = null, string? targetType = null)
        {
            Entries.Add((action.Name, subjectId, actorUserId));
            return Task.CompletedTask;
        }
    }

    private readonly RecordingAudit _audit = new();
    private readonly Guid _actorId = Guid.NewGuid();

    private static CancellationToken Ct => Xunit.TestContext.Current.CancellationToken;

    private static DataMigration Migration() =>
        ((ISectionDataMigrations)new KiezBurnContributions()).Migrations()
            .Single(m => string.Equals(m.Key, KiezBurnContributions.MembersSlugKey, StringComparison.Ordinal));

    private ServiceProvider Services()
    {
        var services = new ServiceCollection()
            .AddSingleton<ITeamRepository>(new TeamRepository(TeamsDbFactory))
            .AddSingleton<IAuditLogService>(_audit);
        var localizer = new StringLocalizer<TeamsResource>(new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance));
        services.AddSingleton(sp => new CachingTeamService(
            sp.GetRequiredService<IServiceScopeFactory>(), NullLogger<CachingTeamService>.Instance, localizer));
        return services.BuildServiceProvider();
    }

    [HumansFact]
    public async Task Apply_MovesAsociadosToMembersOnceKeepingOldSlug()
    {
        SeedTeam("Asociados", SystemTeamType.Asociados, SystemTeamIds.Asociados);
        await SaveAllAsync(Ct);
        await using var services = Services();

        (await Migration().Status(services, Ct)).PendingRows.Should().ContainSingle()
            .Which.Should().Equal("Asociados", "asociados", "members");

        (await Migration().Apply(services, _actorId, Ct)).Should().Be(1);
        (await Migration().Apply(services, _actorId, Ct)).Should().Be(0);

        await using var db = await TeamsDbFactory.CreateDbContextAsync(Ct);
        var team = await db.Teams.SingleAsync(t => t.Id == SystemTeamIds.Asociados, Ct);
        team.Slug.Should().Be("members");
        team.CustomSlug.Should().Be("asociados");
        (await Migration().Status(services, Ct)).Done.Should().BeTrue();
        _audit.Entries.Should().ContainSingle().Which.Should().Be(("TeamSlugChanged", SystemTeamIds.Asociados, _actorId));
    }
}
