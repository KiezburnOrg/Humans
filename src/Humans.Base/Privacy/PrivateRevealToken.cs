using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Humans.Base.Privacy;

/// <summary>
/// One private value sealed for one viewer: who it belongs to, which detail it is, and who may open it. A value with no
/// member behind it (an unlinked Workspace account) has an empty <paramref name="SubjectId"/> and names its record in
/// <paramref name="SubjectLabel"/>.
/// </summary>
public sealed record PrivateRevealPayload(
    string Value, string SubjectType, Guid SubjectId, string Field, Guid ViewerId, string? SubjectLabel = null);

/// <summary>
/// Kiez Burn fork: a page carries a sealed token instead of the private value, so the value reaches the viewer only
/// through <c>POST /Audit/Reveal</c>, which records who looked. A token is bound to its viewer and expires.
/// </summary>
public static class PrivateRevealToken
{
    private const string Purpose = "Humans.PrivateReveal";

    // Long enough for a page left open over a shift; a stale page just reloads.
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public static string Seal(IDataProtectionProvider dataProtection, PrivateRevealPayload payload) =>
        Protector(dataProtection).Protect(JsonSerializer.Serialize(payload), Lifetime);

    /// <summary>Null when the token is forged, expired or unreadable.</summary>
    public static PrivateRevealPayload? Open(IDataProtectionProvider dataProtection, string token)
    {
        try
        {
            return JsonSerializer.Deserialize<PrivateRevealPayload>(Protector(dataProtection).Unprotect(token));
        }
        catch (Exception e) when (e is CryptographicException or JsonException)
        {
            return null;
        }
    }

    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider dataProtection) =>
        dataProtection.CreateProtector(Purpose).ToTimeLimitedDataProtector();
}
