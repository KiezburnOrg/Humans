using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Humans.Audit.Controllers;

/// <summary>Kiez Burn fork: the one way a sealed private value reaches a page (<c>&lt;private-value&gt;</c>).</summary>
[Route("Audit/Reveal")]
[Authorize]
internal sealed class RevealController(PrivateRevealService reveals) : Controller
{
    internal sealed record RevealRequest(string Token);

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reveal([FromBody] RevealRequest request) =>
        await reveals.RevealAsync(request.Token) is { } text ? Json(new { text }) : NotFound();
}
