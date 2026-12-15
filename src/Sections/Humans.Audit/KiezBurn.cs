using Humans.Audit.Contracts;
using Humans.Base.Authorization;
using Humans.Base.Interfaces;
using Humans.Base.Privacy;
using Microsoft.AspNetCore.DataProtection;

namespace Humans.Audit;

internal sealed class KiezBurnAuditAuditActions : AuditActionContributor
{
    public static readonly AuditActionDefinition PrivateDataRevealed =
        new("PrivateDataRevealed", AuditKept.Forever, Verb: "looked at a private detail of");
}

/// <summary>
/// Kiez Burn fork: opens a <see cref="PrivateRevealToken"/> for the viewer it was sealed for and records the look.
/// Whoever can see the page the token is on may open it, so the page's own authorization is the gate.
/// </summary>
internal sealed class PrivateRevealService(
    IDataProtectionProvider dataProtection, ICurrentUserContext caller, IAuditLogService auditLogService)
    : IApplicationService
{
    /// <summary>Null when the token is forged, expired or sealed for someone else; then nothing is audited.</summary>
    public async Task<string?> RevealAsync(string token)
    {
        var viewer = caller.RequireUserId();
        if (PrivateRevealToken.Open(dataProtection, token) is not { } payload || payload.ViewerId != viewer)
            return null;

        await auditLogService.LogAsync(
            KiezBurnAuditAuditActions.PrivateDataRevealed, payload.SubjectType, payload.SubjectId,
            payload.SubjectLabel is null ? $"Revealed {payload.Field}" : $"Revealed {payload.Field} of {payload.SubjectLabel}",
            viewer);
        return payload.Value;
    }
}
