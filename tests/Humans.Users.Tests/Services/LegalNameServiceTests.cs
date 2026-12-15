using System.Reflection;
using AwesomeAssertions;
using Humans.Base.Authorization;
using Humans.Users.Contracts;
using Humans.Users.Controllers;
using Humans.Users.Services;
using Humans.Users.Tests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Humans.Users.Tests.Services;

/// <summary>Kiez Burn fork: a Users reader outside the Board reveals a legal name, audited.</summary>
public sealed class LegalNameServiceTests
{
    private readonly FakeUserDirectory _users = new();
    private readonly FakeRoles _roles = new();
    private readonly RecordingAuditLog _audit = new();
    private readonly FakeCurrentUserContext _caller = new();
    private readonly LegalNameService _sut;
    private readonly Guid _usersAdmin;

    public LegalNameServiceTests()
    {
        _usersAdmin = _users.Add();
        _roles.UsersAdmins.Add(_usersAdmin);
        _caller.AsUser(_usersAdmin);
        _sut = new LegalNameService(_users, _audit, new UsersCaller(_caller, _users, _roles));
    }

    private static CancellationToken Ct => Xunit.TestContext.Current.CancellationToken;

    [HumansFact]
    public async Task Reveal_UsersAdmin_ReturnsLegalName()
    {
        var subject = _users.Add("Ada", "Lovelace");

        (await _sut.RevealAsync(subject, Ct)).Should().Be("Ada Lovelace");
    }

    [HumansFact]
    public async Task Reveal_PlainMember_IsRefused()
    {
        var subject = _users.Add("Ada", "Lovelace");
        _caller.AsUser(_users.Add());

        await _sut.Invoking(s => s.RevealAsync(subject, Ct)).Should().ThrowAsync<AccessDeniedException>();
        _audit.Entries.Should().BeEmpty();
    }

    // The entry names subject and actor but never the name itself: the audit log has a wider audience.
    [HumansFact]
    public async Task Reveal_NameOnFile_AuditsWithoutName()
    {
        var subject = _users.Add("Ada", "Lovelace");

        await _sut.RevealAsync(subject, Ct);

        _audit.Entries.Should().ContainSingle().Which.Should().Match<(string Action, Guid Subject, string Description, Guid Actor)>(e =>
            e.Action == "LegalNameRevealed" && e.Subject == subject && e.Actor == _usersAdmin
            && !e.Description.Contains("Lovelace", StringComparison.Ordinal));
    }

    [HumansFact]
    public async Task Reveal_MergedAwayId_AuditsSurvivor()
    {
        var survivor = _users.Add("Ada", "Lovelace");
        var merged = Guid.NewGuid();
        _users.Alias(merged, survivor);

        await _sut.RevealAsync(merged, Ct);

        _audit.Entries.Should().ContainSingle().Which.Subject.Should().Be(survivor);
    }

    [HumansFact]
    public async Task Reveal_NothingOnFile_AuditsNothing()
    {
        var blank = _users.Add();

        (await _sut.RevealAsync(blank, Ct)).Should().BeNull();
        (await _sut.RevealAsync(Guid.NewGuid(), Ct)).Should().BeNull();
        _audit.Entries.Should().BeEmpty();
    }

    [HumansFact]
    public void RevealEndpoint_Routed_IsAntiforgeryPostUnderUsersRead()
    {
        var action = typeof(ProfileViewController).GetMethod(nameof(ProfileViewController.RevealLegalName))!;

        action.GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be(UsersPolicies.Read);
        action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>().Should().NotBeNull();
        action.GetCustomAttribute<HttpPostAttribute>().Should().NotBeNull();
    }
}
