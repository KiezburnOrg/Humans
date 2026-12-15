using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Humans.Base.Interfaces;

/// <summary>
/// The Shell discovers sections by assembly and constructs them with a parameterless constructor.
/// Contributions share a singleton instance, so keep request state out of the section.
/// </summary>
public interface ISection
{
    /// <summary>
    /// The Shell skips an inactive section's contributions. It logs unmet dependencies at startup.
    /// A request that reaches a missing service can still fail.
    /// </summary>
    bool IsActive => true;

    /// <summary>
    /// Whether an admin may switch this section off for an event (<see cref="ISectionSwitches"/>). A section the app
    /// cannot be used without (sign-in, a member's own account, consent, Settings itself) overrides this to false.
    /// </summary>
    bool CanBeSwitchedOff => true;

    /// <summary>
    /// Names the section shipped under before a rename. Stored data that names a section (an event's switched-off
    /// list) still resolves to it through <see cref="ISectionCatalog.TryResolve"/>.
    /// </summary>
    IReadOnlyList<string> FormerNames => [];

    /// <summary>
    /// Registers the section's repositories, services, jobs, options and authorization handlers. Its authorization
    /// <em>policies</em> register through <see cref="ISectionPolicies"/>; only cross-section policies stay in Shell.
    /// </summary>
    void Register(IServiceCollection services, IConfiguration configuration);
}
