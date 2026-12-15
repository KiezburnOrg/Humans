using Humans.Shifts.Models;
using Humans.Shifts.Services;
using Microsoft.AspNetCore.Mvc;

namespace Humans.Shifts.ViewComponents;

/// <summary>
/// <see cref="Section"/> gates it on AdminOnly, so every viewer may edit. No active event gets a blank form.
/// </summary>
internal sealed class ShiftsSettingsTabViewComponent(
    IBurnSettingsService burnSettings, IShiftManagement shiftMgmt) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var active = await burnSettings.GetActiveAsync();
        var model = active is null
            ? new EventSettingsViewModel()
            : EventSettingsFormMapper.ToViewModel(await shiftMgmt.GetKnobsAsync(active.Id), active);
        model.Tags = [.. (await shiftMgmt.GetTagsAsync()).OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)];
        return View(model);
    }
}
