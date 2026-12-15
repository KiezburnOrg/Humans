using Humans.Base.Authorization;
using Humans.Base.Controllers;
using Humans.Settings.Services;
using Humans.Users.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Humans.Settings.Controllers;

/// <summary>
/// Kiez Burn fork: the app-wide link forms on the event tab (wiki, privacy policy). Beside
/// <see cref="SettingsAdminController"/> under the same <c>/Settings/Admin</c> prefix, so upstream edits to it
/// merge cleanly.
/// </summary>
[Authorize(Policy = PolicyNames.AdminOnly)]
[Route("Settings/Admin")]
internal sealed class SettingsLinksController(
    ISettingsWriteService settingsService,
    IUserService userService) : HumansControllerBase(userService)
{
    [HttpPost("Wiki")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Wiki(string? wikiUrl) =>
        SaveAsync(() => settingsService.SaveWikiUrlAsync(wikiUrl), "Wiki link saved.");

    [HttpPost("PrivacyPolicy")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PrivacyPolicy(string? privacyPolicyUrl) =>
        SaveAsync(() => settingsService.SavePrivacyPolicyUrlAsync(privacyPolicyUrl), "Privacy policy link saved.");

    private async Task<IActionResult> SaveAsync(Func<Task<EventSettingsSaveResult>> save, string saved)
    {
        if (GetCurrentUserId() is null) return Challenge();

        var result = await save();
        if (result.Succeeded)
            SetSuccess(saved);
        else
            SetError(result.ErrorMessage!);
        return Redirect("/Settings#event");
    }
}
