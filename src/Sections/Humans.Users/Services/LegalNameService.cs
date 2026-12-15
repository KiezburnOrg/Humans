using Humans.Audit.Contracts;
using Humans.Base.Interfaces;
using Humans.Users.Contracts;

namespace Humans.Users.Services;

/// <summary>
/// Kiez Burn fork: the audited way to a member's legal name. The profile card shows it outright to the member and the
/// Board; any other Users reader gets it only through <see cref="RevealAsync"/>, which records who looked.
/// </summary>
internal sealed class LegalNameService(
    IUserService userService, IAuditLogService auditLogService, UsersCaller usersCaller) : IApplicationService
{
    /// <summary>For a Users reader. Null when the member is unknown or has no legal name; then nothing is audited.</summary>
    public async Task<string?> RevealAsync(Guid subjectUserId, CancellationToken ct = default)
    {
        var actorUserId = await usersCaller.RequireReaderAsync(ct);
        // A merged-away id resolves to the survivor, whose id is what the member's own page lists.
        var subject = await userService.GetUserInfoAsync(subjectUserId, ct);
        if (subject is null || subject.FullName.Length == 0) return null;

        await auditLogService.LogAsync(
            KiezBurnAuditActions.LegalNameRevealed, AuditSubjectTypes.User, subject.Id,
            $"Legal name revealed for user {subject.Id}", actorUserId);
        return subject.FullName;
    }
}
