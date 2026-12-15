using AwesomeAssertions;
using Humans.Audit.Data;
using Humans.Audit.Services;
using Humans.AuditLog.Data;
using Humans.Base.Privacy;
using Humans.Users.Contracts;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NodaTime;
using NodaTime.Testing;

namespace Humans.Audit.Tests;

/// <summary>Kiez Burn fork: a private value reaches a page only through an audited reveal, and only for its viewer.</summary>
public sealed class PrivateRevealServiceTests : IDisposable
{
    private readonly AuditLogDbContext _db;
    private readonly FakeCurrentUserContext _caller = new();
    private readonly EphemeralDataProtectionProvider _protection = new();
    private readonly PrivateRevealService _sut;

    public PrivateRevealServiceTests()
    {
        var options = TestDbOptions.InMemory<AuditLogDbContext>();
        _db = new AuditLogDbContext(options);
        var auditLog = new AuditLogService(
            new AuditLogRepository(new TestDbContextFactory<AuditLogDbContext>(options)),
            new NoUsers(),
            new AuditActionRegistry([new KiezBurnAuditAuditActions()]),
            _caller,
            new FakeClock(Instant.FromUtc(2026, 12, 15, 12, 0)),
            NullLogger<AuditLogService>.Instance);
        _sut = new PrivateRevealService(_protection, _caller, auditLog);
    }

    public void Dispose() => _db.Dispose();

    private string Seal(Guid viewer, Guid subject, string? label = null) =>
        PrivateRevealToken.Seal(_protection,
            new PrivateRevealPayload("a@example.com", "User", subject, "email", viewer, label));

    [HumansFact]
    public async Task RevealAsync_OwnToken_AuditsTheLook()
    {
        var viewer = Guid.NewGuid();
        var subject = Guid.NewGuid();
        _caller.AsUser(viewer);

        var text = await _sut.RevealAsync(Seal(viewer, subject));

        text.Should().Be("a@example.com");
        var entry = await _db.AuditLogEntries.AsNoTracking().SingleAsync();
        entry.Action.Should().Be("PrivateDataRevealed");
        entry.ActorUserId.Should().Be(viewer);
        entry.SubjectId.Should().Be(subject);
        entry.Description.Should().Be("Revealed email").And.NotContain("a@example.com");
    }

    [HumansFact]
    public async Task RevealAsync_UnlinkedSubject_NamesItsLabel()
    {
        var viewer = Guid.NewGuid();
        _caller.AsUser(viewer);

        await _sut.RevealAsync(Seal(viewer, Guid.Empty, "order 42"));

        (await _db.AuditLogEntries.AsNoTracking().SingleAsync()).Description.Should().Be("Revealed email of order 42");
    }

    [HumansFact]
    public async Task RevealAsync_SomeoneElsesToken_ReturnsNullUnaudited()
    {
        _caller.AsUser(Guid.NewGuid());

        var text = await _sut.RevealAsync(Seal(Guid.NewGuid(), Guid.NewGuid()));

        text.Should().BeNull();
        (await _db.AuditLogEntries.AnyAsync()).Should().BeFalse();
    }

    [HumansFact]
    public async Task RevealAsync_ForgedToken_ReturnsNullUnaudited()
    {
        _caller.AsUser(Guid.NewGuid());

        var text = await _sut.RevealAsync("not-a-token");

        text.Should().BeNull();
        (await _db.AuditLogEntries.AnyAsync()).Should().BeFalse();
    }

    /// <summary>The audit append path never looks a member up; reads are not exercised here.</summary>
    private sealed class NoUsers : IUserService
    {
        public ValueTask<UserInfo?> GetUserInfoAsync(Guid userId, CancellationToken ct = default) =>
            ValueTask.FromResult<UserInfo?>(null);

        public Task<IReadOnlyCollection<UserInfo>> GetAllUserInfosAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyCollection<UserInfo>>([]);

        public ValueTask<IReadOnlyDictionary<Guid, UserInfo>> GetUserInfosAsync(IEnumerable<Guid> userIds, CancellationToken ct = default) =>
            ValueTask.FromResult<IReadOnlyDictionary<Guid, UserInfo>>(new Dictionary<Guid, UserInfo>());

        public Task<IReadOnlyList<HumanSearchResult>> SearchUsersAsync(string query, PersonSearchFields fields, int limit = 10, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HumanSearchResult>>([]);

        public ValueTask<UserInfo?> GetRawUserInfoAsync(Guid userId, CancellationToken ct = default) =>
            ValueTask.FromResult<UserInfo?>(null);

        public Task<IReadOnlyCollection<UserInfo>> GetAllRawUserInfosAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyCollection<UserInfo>>([]);

        public Task<UserInfo?> GetByEmailOrAlternateAsync(string email, CancellationToken ct = default) =>
            Task.FromResult<UserInfo?>(null);
    }
}
