using Humans.Audit.Contracts;
using Humans.Auth.Contracts;
using Humans.Users.Contracts;
using NodaTime;

namespace Humans.Users.Tests.Infrastructure;

/// <summary>Members by id; an extra id may point at a survivor, as a merged-away account does.</summary>
internal sealed class FakeUserDirectory : IUserService
{
    private readonly Dictionary<Guid, UserInfo> _byId = [];

    public Guid Add(string firstName = "", string lastName = "")
    {
        var id = Guid.NewGuid();
        _byId[id] = UserInfoFixtures.FromUser(new User
        {
            Id = id,
            FirstName = firstName,
            LastName = lastName,
            PreferredLanguage = "en",
        });
        return id;
    }

    public void Add(UserInfo user) => _byId[user.Id] = user;

    public void Alias(Guid mergedId, Guid survivorId) => _byId[mergedId] = _byId[survivorId];

    public ValueTask<UserInfo?> GetUserInfoAsync(Guid userId, CancellationToken ct = default) =>
        ValueTask.FromResult(_byId.GetValueOrDefault(userId));

    public Task<IReadOnlyCollection<UserInfo>> GetAllUserInfosAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyCollection<UserInfo>>(_byId.Values);

    public ValueTask<IReadOnlyDictionary<Guid, UserInfo>> GetUserInfosAsync(IEnumerable<Guid> userIds, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<HumanSearchResult>> SearchUsersAsync(string query, PersonSearchFields fields, int limit = 10, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public ValueTask<UserInfo?> GetRawUserInfoAsync(Guid userId, CancellationToken ct = default) =>
        ValueTask.FromResult(_byId.GetValueOrDefault(userId));

    public Task<IReadOnlyCollection<UserInfo>> GetAllRawUserInfosAsync(CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<UserInfo?> GetByEmailOrAlternateAsync(string email, CancellationToken ct = default) =>
        throw new NotSupportedException();
}

/// <summary>Users Admins from a set; nobody is Admin or Board.</summary>
internal sealed class FakeRoles : ISystemRoleService
{
    public HashSet<Guid> UsersAdmins { get; } = [];

    public Task<bool> IsUserBoardMemberAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> IsUserAdminAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> HasActiveRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default) =>
        Task.FromResult(string.Equals(roleName, UsersRoles.UsersAdmin, StringComparison.Ordinal) && UsersAdmins.Contains(userId));

    public Task<(IReadOnlyList<SystemRoleSummarySnapshot> Items, int TotalCount)> GetFilteredAsync(
        string? roleFilter, bool activeOnly, int page, int pageSize, Instant now, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<SystemRoleSummarySnapshot>> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<bool> IsUserTeamsAdminAsync(Guid userId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<bool> HasAnyActiveAssignmentAsync(Guid userId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<Guid>> GetUserIdsWithActiveAssignmentsAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<Guid>> GetActiveUserIdsInRoleAsync(string roleName, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<SystemRoleSnapshot>> GetActiveForUserAsync(Guid userId, CancellationToken ct = default) =>
        throw new NotSupportedException();
}

/// <summary>Keeps every actor-attributed entry; job-attributed ones are out of scope.</summary>
internal sealed class RecordingAuditLog : IAuditLogService
{
    public List<(string Action, Guid Subject, string Description, Guid Actor)> Entries { get; } = [];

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
        Entries.Add((action.Name, subjectId, description, actorUserId));
        return Task.CompletedTask;
    }
}
