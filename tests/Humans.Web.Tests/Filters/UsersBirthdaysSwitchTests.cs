using System.Reflection;
using AwesomeAssertions;
using Humans.Base.Hosting;
using Humans.Base.Interfaces;
using Humans.Web.Extensions;
using Humans.Web.Filters;
using Humans.Web.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Humans.Web.Tests.Filters;

/// <summary>
/// Kiez Burn fork: switching off <c>Users/Birthdays</c> takes the birthday calendar away (its directory card drops
/// with its link) and leaves the rest of the humans directory answering.
/// </summary>
public sealed class UsersBirthdaysSwitchTests(NoDatabaseFactory factory) : IClassFixture<NoDatabaseFactory>
{
    private const string Birthdays = "Users/Birthdays";

    private static readonly Type UsersController =
        typeof(Humans.Users.Section).Assembly.GetTypes().Single(t => string.Equals(t.Name, "UsersController", StringComparison.Ordinal));

    private sealed class FixedSwitches(params string[] switchedOff) : ISectionSwitches
    {
        public ValueTask<IReadOnlySet<string>> GetSwitchedOffAsync(CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<IReadOnlySet<string>>(new HashSet<string>(switchedOff, StringComparer.OrdinalIgnoreCase));
    }

    private static async Task<bool> RunsAsync(string action, params string[] switchedOff)
    {
        var context = new ResourceExecutingContext(
            new ActionContext(
                new DefaultHttpContext(), new RouteData(),
                new ControllerActionDescriptor
                {
                    ControllerTypeInfo = UsersController.GetTypeInfo(),
                    MethodInfo = UsersController.GetMethods().First(m => string.Equals(m.Name, action, StringComparison.Ordinal)),
                }),
            [], []);
        var ran = false;

        await new SectionSwitchFilter(new FixedSwitches(switchedOff)).OnResourceExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult(new ResourceExecutedContext(context, []));
        });

        return ran && context.Result is null;
    }

    [HumansFact]
    public async Task OnResourceExecution_BirthdaysOff_CalendarAnswersNotFound()
    {
        (await RunsAsync("Birthdays", Birthdays)).Should().BeFalse();
        (await RunsAsync("Birthdays")).Should().BeTrue();
    }

    [HumansFact]
    public async Task OnResourceExecution_BirthdaysOff_MapStillRuns() =>
        (await RunsAsync("Map", Birthdays)).Should().BeTrue();

    /// <summary>The directory card links by URL, so <c>hide-with-links</c> drops it with the part.</summary>
    [HumansFact]
    public void SectionOfUrl_BirthdaysPage_MapsToThePart()
    {
        using var client = factory.CreateClient();
        factory.Services.GetRequiredService<SectionRoutes>().SectionOfUrl("/Users/Birthdays").Should().Be(Birthdays);
    }

    [HumansFact]
    public void Build_UsersSection_ListsBirthdaysPart() =>
        SectionCatalogBuilder.Build(SectionDiscoveryExtensions.ShippedSections(), [],
                new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal))
            .Sections.Single(s => string.Equals(s.Name, "Users", StringComparison.Ordinal))
            .SwitchableParts.Should().Contain(Birthdays);
}
