using System.Security.Claims;
using System.Text.Encodings.Web;
using AwesomeAssertions;
using Humans.Base.Privacy;
using Humans.Base.TagHelpers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Humans.Base.Tests.TagHelpers;

/// <summary>Kiez Burn fork: someone else's private value never reaches the page, only a token sealed for the viewer.</summary>
public sealed class PrivateValueTagHelperTests : IDisposable
{
    private const string Secret = "secret@example.com";

    private readonly ServiceProvider _services = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
    private readonly EphemeralDataProtectionProvider _protection = new();

    public void Dispose() => _services.Dispose();

    private (TagHelperOutput Output, string Html) Run(Guid? viewer, Guid subject, bool asFrame = false)
    {
        var http = new DefaultHttpContext
        {
            User = viewer is null
                ? new ClaimsPrincipal(new ClaimsIdentity())
                : new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, viewer.Value.ToString())], "test")),
        };
        var viewContext = new ViewContext { HttpContext = http, RouteData = new RouteData(), ActionDescriptor = new ActionDescriptor() };
        var output = new TagHelperOutput("private-value", [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        new PrivateValueTagHelper(_protection, new UrlHelperFactory(),
            _services.GetRequiredService<IStringLocalizer<SharedResource>>())
        {
            Value = Secret,
            SubjectId = subject,
            Field = "email",
            AsFrame = asFrame,
            ViewContext = viewContext,
        }.Process(new TagHelperContext([], new Dictionary<object, object>(), "id"), output);

        using var writer = new StringWriter();
        output.Content.WriteTo(writer, HtmlEncoder.Default);
        return (output, writer.ToString());
    }

    private string TokenIn(string html)
    {
        const string marker = "data-private-reveal=\"";
        var start = html.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        return System.Net.WebUtility.HtmlDecode(html[start..html.IndexOf('"', start)]);
    }

    [HumansFact]
    public void Process_OtherViewer_RendersTokenNotValue()
    {
        var viewer = Guid.NewGuid();
        var subject = Guid.NewGuid();

        var (_, html) = Run(viewer, subject);

        html.Should().NotContain(Secret).And.Contain("data-private-reveal");
        PrivateRevealToken.Open(_protection, TokenIn(html)).Should()
            .Be(new PrivateRevealPayload(Secret, "User", subject, "email", viewer));
    }

    [HumansFact]
    public void Process_OwnValue_RendersItOutright()
    {
        var member = Guid.NewGuid();

        var (_, html) = Run(member, member);

        html.Should().Be(Secret);
    }

    [HumansFact]
    public void Process_SignedOut_RendersNothing()
    {
        var (_, html) = Run(null, Guid.NewGuid());

        html.Should().BeEmpty();
    }

    [HumansFact]
    public void Process_OwnFrame_RendersSandboxedFrame()
    {
        var member = Guid.NewGuid();

        var (output, html) = Run(member, member, asFrame: true);

        output.TagName.Should().Be("div");
        html.Should().StartWith("<iframe").And.Contain("sandbox=\"\"").And.NotContain("<b>");
    }
}
