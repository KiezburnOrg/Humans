using Humans.Base.Extensions;
using Humans.Base.Privacy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Localization;

namespace Humans.Base.TagHelpers;

/// <summary>
/// Kiez Burn fork: a member's private detail (an email, a phone number, a birthday) behind a Show button. The page
/// holds only a sealed token; Show posts it to <c>/Audit/Reveal</c>, which records who looked and answers the text.
/// The member themselves sees their own value outright. A blank value renders nothing.
///
/// Usage:
///   <private-value value="@email" subject-id="@userId" field="email" />
///   <private-value value="@order.BuyerEmail" subject-type="TicketOrder" subject-id="@order.Id" field="buyer email" />
///   <private-value value="@account.RecoveryEmail" subject-id="@account.MatchedUserId" subject-label="@account.PrimaryEmail" field="recovery email" />
/// </summary>
[HtmlTargetElement("private-value", Attributes = "value,field", TagStructure = TagStructure.WithoutEndTag)]
public sealed class PrivateValueTagHelper(
    IDataProtectionProvider dataProtection,
    IUrlHelperFactory urlHelperFactory,
    IStringLocalizer<SharedResource> localizer) : TagHelper
{
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>The audit subject; <c>User</c> unless the value belongs to another record.</summary>
    [HtmlAttributeName("subject-type")]
    public string SubjectType { get; set; } = "User";

    /// <summary>The member (or record) the value belongs to; null when no member is linked.</summary>
    [HtmlAttributeName("subject-id")]
    public Guid? SubjectId { get; set; }

    /// <summary>Names the record in the audit entry when there is no member to point at.</summary>
    [HtmlAttributeName("subject-label")]
    public string? SubjectLabel { get; set; }

    /// <summary>What the value is, as the audit entry names it ("email", "phone").</summary>
    [HtmlAttributeName("field")]
    public string Field { get; set; } = string.Empty;

    /// <summary>The value is an email body: shown in a sandboxed frame instead of as text.</summary>
    [HtmlAttributeName("as-frame")]
    public bool AsFrame { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (string.IsNullOrWhiteSpace(Value))
        {
            output.SuppressOutput();
            return;
        }

        output.TagName = AsFrame ? "div" : "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        var extra = output.Attributes.TryGetAttribute("class", out var attr) ? attr.Value?.ToString() : null;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(extra) ? "private-value" : $"private-value {extra.Trim()}");

        var viewer = ViewContext.HttpContext.User.GetUserId();
        if (viewer is null || (viewer == SubjectId && string.Equals(SubjectType, "User", StringComparison.Ordinal)))
        {
            // Signed out never reaches a member page; the member's own value needs no audit.
            if (viewer is null)
                output.Content.Clear();
            else if (AsFrame)
                output.Content.SetHtmlContent(Frame(Value));
            else
                output.Content.SetContent(Value);
            return;
        }

        var token = PrivateRevealToken.Seal(dataProtection,
            new PrivateRevealPayload(Value, SubjectType, SubjectId ?? Guid.Empty, Field, viewer.Value, SubjectLabel));
        var url = urlHelperFactory.GetUrlHelper(ViewContext).Content("~/Audit/Reveal");

        if (AsFrame)
            output.Attributes.SetAttribute("data-reveal-frame", "outbox-message-frame");
        output.Content.SetHtmlContent(
            $"""<span class="text-muted" aria-hidden="true">••••••</span> <button type="button" class="btn btn-link btn-sm p-0 align-baseline" data-private-reveal="{Encode(token)}" data-reveal-url="{Encode(url)}" title="{Encode(localizer["Privacy_RevealTitle"].Value)}"><i class="fa-solid fa-eye me-1" aria-hidden="true"></i>{Encode(localizer["Privacy_Show"].Value)}</button>""");
    }

    // Same frame site.js builds after a reveal: sandboxed, so a body's markup never runs in the page.
    private static string Frame(string html) =>
        $"""<iframe class="outbox-message-frame" sandbox="" srcdoc="{Encode(html)}"></iframe>""";

    private static string Encode(string text) => System.Net.WebUtility.HtmlEncode(text);
}
