using System.Globalization;
using Humans.Base.Controllers;
using Humans.Base.Extensions;
using Humans.Camps.Contracts;
using Humans.Events.Contracts;
using Humans.Events.Filters;
using Humans.Events.Services;
using Humans.Events.Services.Dtos;
using Humans.Settings.Contracts;
using Humans.Users.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using NodaTime;
using static Humans.Events.Helpers.EventsLookupHelpers;

namespace Humans.Events.Controllers;

/// <summary>
/// The admin import: the camp bulk-upload CSV, each row naming its host camp, imported approved. Manage only, since an
/// import approves.
/// </summary>
[Authorize(Policy = EventsPolicies.Manage)]
[Route("Events/Import")]
[ServiceFilter(typeof(EventsFeatureFilter))]
internal sealed class EventsImportController(
    IEventManagement guide,
    ICampService camps,
    ISettingsService settingsService,
    IClock clock,
    IUserService userService,
    IStringLocalizer<EventsResource> localizer,
    ILogger<EventsImportController> logger) : HumansControllerBase(userService)
{
    [HttpGet("")]
    public IActionResult Index() => View(new List<BulkImportRowError>());

    [HttpGet("Example")]
    public async Task<IActionResult> Example()
    {
        var burn = await LoadBurnSettingsAsync(settingsService, await guide.GetGuideSettingsAsync());
        var campNames = (await LoadCampsByIdAsync(camps, burn?.Id)).Values
            .Select(camp => ResolveCampName(camp, burn!.Id))
            .OfType<string>()
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var categories = await guide.GetActiveCategoriesAsync();

        var bytes = EventBulkUploadTemplateBuilder.BuildAdminImportExample(
            campNames, categories, burn?.TimeZone, burn?.GateOpeningDate, clock, HttpContext.Terms);
        return File(bytes, "text/csv", "import-example.csv");
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(1 * 1024 * 1024)]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        var burn = await LoadBurnSettingsAsync(settingsService, await guide.GetGuideSettingsAsync());
        if (burn is null)
        {
            SetError("Set up the guide settings before importing.");
            return RedirectToAction(nameof(Index));
        }

        if (file is null || file.Length == 0)
        {
            SetError(localizer["Events_UploadSelectCsv"].Value);
            return RedirectToAction(nameof(Index));
        }

        BulkCsvParseResult parsed;
        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            parsed = BulkEventCsvParser.Parse(await reader.ReadToEndAsync());
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Admin event import CSV parse failed");
            SetError(localizer["Events_Upload_ParseFailed"].Value);
            return RedirectToAction(nameof(Index));
        }

        if (parsed.Errors.Count > 0)
        {
            var detail = string.Join(' ', parsed.Errors.Select(parseError => localizer[parseError.Key, parseError.Args].Value));
            SetError(localizer["Events_Upload_ParseErrorDetail", detail].Value);
            return RedirectToAction(nameof(Index));
        }

        if (parsed.Rows.Count == 0)
        {
            SetError(localizer["Events_UploadNoRows"].Value);
            return RedirectToAction(nameof(Index));
        }

        var result = await guide.AdminImportAsync(parsed.Rows, burn);
        if (result.HasErrors)
            return View(nameof(Index), result.Errors.ToList());

        logger.LogInformation("Admin import: {Created} events created approved", result.CreatedCount);
        SetSuccess(HttpContext.Terms("{Term:guide-entry|other} imported and approved: ")
            + result.CreatedCount.ToString(CultureInfo.InvariantCulture));
        return RedirectToAction(nameof(EventsDashboardController.Index), "EventsDashboard");
    }
}
