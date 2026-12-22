using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The consent question a site under GDPR or LGPD has to ask before a non-essential cookie is set —
/// drawn only while the answer is <see cref="ConsentState.Unknown"/>, and gone the moment the
/// visitor gives one, on this visit and every visit after (the answer lives in the shared
/// <c>eq-consent</c> cookie, which the server reads too, so a returning visitor's first paint has
/// no banner in it).
/// <para>
/// A CARD, not a layer: the app decides where it sits — a <c>Pinned</c> at the bottom of the page
/// is the usual home — because a consent surface that pins itself would fight every shell that
/// already owns the bottom edge. It asks for <see cref="IConsent"/> through the context like any
/// capability; where none is registered (a native host with no tag manager to gate) it draws
/// nothing, because there is nothing to consent to.
/// </para>
/// <para>
/// The copy is the SDK's localized default (title, content, both buttons, the policy link) and every
/// piece can be overridden with a node of the developer's own (#1613); the policy link appears only when the app names a destination, since a
/// consent card without a policy behind it is a promise the site cannot keep.
/// </para>
/// </summary>
public sealed class CookieConsent : StatefulComponent
{
    /// <summary>The configuration of the latest build. This instance is kept across the parent's
    /// rebuilds, so the copy is read from the fresh instance a parent hands rather than copied onto this
    /// one setting by setting.</summary>
    private CookieConsent _config;

    public CookieConsent(string? policyHref = null, VisualNode? title = null, VisualNode? content = null,
        VisualNode? accept = null, VisualNode? reject = null, VisualNode? policy = null, NoticeTheme? style = null)
    {
        PolicyHref = policyHref;
        Title = title;
        Content = content;
        Accept = accept;
        Reject = reject;
        Policy = policy;
        Style = style;
        _config = this;
    }

    /// <summary>Where the privacy policy lives (an absolute or root-relative URL). Null = no link.</summary>
    public string? PolicyHref { get; init; }

    /// <summary>The card's heading: a node of the developer's own or its words (#1613), drawn in
    /// <see cref="TypeRole.Label"/> on up to two lines. Null is the SDK's localized title.</summary>
    public VisualNode? Title { get; init; }

    /// <summary>What the card says: a node of the developer's own or its words, drawn in
    /// <see cref="TypeRole.BodyM"/> on up to six lines, in the secondary colour. A <see cref="Link"/> inside it keeps
    /// its own look. Null is the SDK's localized text.</summary>
    public VisualNode? Content { get; init; }

    /// <summary>What the accept button shows; null is the SDK's localized word.</summary>
    public VisualNode? Accept { get; init; }

    /// <summary>What the reject button shows; null is the SDK's localized word.</summary>
    public VisualNode? Reject { get; init; }

    /// <summary>What the policy link shows, drawn in <see cref="TypeRole.LabelSmall"/> in the primary colour; null is
    /// the SDK's localized words. The link is drawn only when <see cref="PolicyHref"/> names a destination.</summary>
    public VisualNode? Policy { get; init; }

    /// <summary>
    /// This card's own style, member by member ahead of the theme's <see cref="IAppTheme.Notice"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public NoticeTheme? Style { get; init; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is CookieConsent fresh) _config = fresh;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var consent = context.GetService<IConsent>();
        if (consent is null || consent.State != ConsentState.Unknown)
            return Spacer.Fixed(0);

        var theme = context.Theme;
        var config = _config;
        // The card's own style over the notices' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either
        // names, or today's.
        var slot = NoticeTheme.Merge(theme.Notice, config.Style);
        var actions = new Row(gap: Space.S2) { Cross = CrossAlign.Center, Wrap = true, RunGap = Space.S2 };
        actions.Add(new Button(config.Accept ?? SdkStrings.AcceptCookies, Variant.Primary, SizeVariant.Small,
            () => Answer(consent.Grant)));
        actions.Add(new Button(config.Reject ?? SdkStrings.RejectCookies, Variant.Secondary, SizeVariant.Small,
            () => Answer(consent.Deny)));
        if (config.PolicyHref is { Length: > 0 } href)
        {
            // The link states its look for whatever the developer handed, and is named by those words (#1613).
            actions.Add(new Link(href, new Box(new BoxStyle
            {
                Foreground = theme.Colors(Variant.Primary).Base,
                Content = new ContentStyle { Role = TypeRole.LabelSmall, MaxLines = 1 },
            }, config.Policy ?? SdkStrings.PrivacyPolicy)));
        }

        // The title and the content state the look they were always drawn in on the box around them, for whatever the
        // developer handed (#1613): a string or a bare Text is drawn exactly as before, and a Link inside the content
        // keeps its own.
        var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        column.Add(new Box(new BoxStyle
        {
            Foreground = theme.TextPrimary,
            Content = new ContentStyle { Role = TypeRole.Label, MaxLines = 2 },
        }, config.Title ?? SdkStrings.CookieConsentTitle));
        column.Add(new Box(new BoxStyle
        {
            Foreground = theme.TextSecondary,
            Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 6 },
        }, config.Content ?? SdkStrings.CookieConsentBody));
        column.Add(actions);

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = slot?.ConsentPadding ?? EdgeInsets.All(Space.S4),
            Background = theme.Surface,
            BorderWidth = slot?.ConsentBorderWidth ?? 1,
            BorderColor = theme.Border,
            CornerRadius = new CornerRadii(theme.Shape(slot?.ConsentShape ?? ShapeScale.Large)),
            Elevation = slot?.ConsentElevation ?? 2,
        }, column);
    }

    // The answer is stored by the capability; the rebuild that follows reads it back and draws
    // nothing — the component keeps no copy of the state, so two tabs cannot disagree.
    private void Answer(Action reply) => SetState(reply);
}
