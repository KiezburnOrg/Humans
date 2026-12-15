using Microsoft.AspNetCore.Mvc;

namespace Humans.Tickets.Contracts;

/// <summary>Public because Scanner's ticket card renders it, and a section's views reach only assemblies it references.</summary>
public sealed class TicketStubViewComponent : ViewComponent
{
    /// <summary>Renders one ticket stub.</summary>
    /// <param name="stub">The ticket.</param>
    /// <param name="ownerId">Kiez Burn fork: the member whose holdings show the stub; they see its email outright,
    /// anyone else (the gate's scanner included) through an audited reveal.</param>
    public IViewComponentResult Invoke(TicketStubInfo stub, Guid? ownerId = null)
    {
        ViewData["StubOwnerId"] = ownerId;
        return View("Default", stub);
    }
}
