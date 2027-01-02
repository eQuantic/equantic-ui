using System.Globalization;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Email;

/// <summary>Both parts of a multipart message, generated from ONE tree so they cannot drift.</summary>
public sealed record EmailMessage(string Html, string PlainText);

/// <summary>
/// Renders a component as a complete email: the document shell every client tolerates around the
/// lowered tree, and the <c>text/plain</c> alternative walked from the same tree.
/// <para>
/// The shell is deliberately minimal — doctype, one centered 600px table, a solid page background,
/// and an invisible preheader when given. No <c>&lt;style&gt;</c> block, ever: one rule beats a
/// matrix of client exceptions. Sending is the app's job (MailKit, SES, whatever it already uses);
/// what leaves here is content.
/// </para>
/// </summary>
public static class EmailRenderer
{
    /// <summary>The conventional width every client tolerates.</summary>
    private const int BodyWidth = 600;

    /// <summary>The language a message names when it is given no culture, or the invariant one.</summary>
    private const string English = "en";

    /// <summary>
    /// The message for a tree — or for a COMPONENT, which is a tree with one expansion left in it.
    ///
    /// <para>
    /// There were two of these, and which one ran depended on the STATIC type of the argument: a
    /// component held in a <c>VisualNode</c> variable took this path while the same object passed
    /// directly took the other. That is the shape an overload resolution question is made of, so
    /// the two were measured against each other before one was kept — identical HTML, identical
    /// plain text, and identical at BOTH edges of the component bound, a chain of 64 rendering and
    /// one of 65 throwing either way.
    /// </para>
    ///
    /// <para>
    /// The reason they agreed is that the visitor enters the boundary for the root component just
    /// as it does for every component below it. The other overload opened that scope itself and
    /// then called <c>Build</c>, which is the same count reached by a second road: the root
    /// expansion counts itself here too, and <c>ComponentCycleTests</c> is what says so.
    /// </para>
    ///
    /// <para>
    /// <paramref name="culture"/> is the message's language (#942). The tree is rendered under it, as a
    /// page is rendered under its request's culture, so what its components write in Build (a number, a
    /// date, a text looked up by culture) is in it, and <c>&lt;html lang&gt;</c> names it by its IETF
    /// language tag, which screen readers and the clients that hyphenate or translate read. The markup
    /// does not change with it: every length and color is written invariant. Not given, the tree is
    /// rendered under the ambient culture and the message says English, as it always has, and so does
    /// the invariant culture, the one .NET associates with English. The ambient culture is the caller's
    /// again when the render returns or throws.
    /// </para>
    ///
    /// <para>
    /// <paramref name="title"/> is the document's title, which a screen reader says first and a client that opens the
    /// message in a tab, or prints it, names it by: the subject, as a rule. <paramref name="padding"/> is what the sheet keeps
    /// around the tree, 24 on every side when not given. With <see cref="EdgeInsets.Zero"/> a band reaches
    /// the sheet's edges, and what is under it brings its own.
    /// </para>
    /// </summary>
    public static EmailMessage Render(VisualNode tree, IAppTheme theme, string? preheader = null,
        CultureInfo? culture = null, string? title = null, EdgeInsets? padding = null)
    {
        if (culture is null) return Compose(tree, theme, preheader, English, title, padding);

        var (formatting, lookup) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        try
        {
            // The IETF tag, not the name: .NET still makes the legacy Chinese cultures, whose names
            // (zh-CHS, zh-CHT) are no language tag a client reads, and their tags are zh-Hans and
            // zh-Hant. The invariant culture has neither, and says English.
            var tag = culture.IetfLanguageTag;
            return Compose(tree, theme, preheader, tag.Length > 0 ? tag : English, title, padding);
        }
        finally
        {
            CultureInfo.CurrentCulture = formatting;
            CultureInfo.CurrentUICulture = lookup;
        }
    }

    /// <summary>Both parts, from the one tree, under whatever culture the caller put in force.</summary>
    private static EmailMessage Compose(VisualNode tree, IAppTheme theme, string? preheader, string language, string? title, EdgeInsets? padding)
    {
        var body = EmailRealizer.Lower(tree, theme);
        return new EmailMessage(Shell(body, theme, preheader, language, title, padding ?? EdgeInsets.All(24)), PlainText(tree, theme));
    }

    private static string Shell(string body, IAppTheme theme, string? preheader, string language, string? title, EdgeInsets padding)
    {
        var page = EmailRealizer.Hex(theme.Background.Resolve(ThemeMode.Light, ContrastLevel.Standard));
        var surface = EmailRealizer.Hex(theme.Surface.Resolve(ThemeMode.Light, ContrastLevel.Standard));

        var html = new StringBuilder();
        html.Append("<!DOCTYPE html>");
        html.Append("<html lang=\"").Append(EmailRealizer.EscapeAttribute(language))
            .Append("\" xmlns=\"http://www.w3.org/1999/xhtml\">");
        html.Append("<head>");
        html.Append("<meta charset=\"utf-8\">");
        html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        // Tell the clients that honour it that we render ONE scheme, so they do not invert the
        // literal colors we just committed to.
        html.Append("<meta name=\"color-scheme\" content=\"light\">");
        html.Append("<title>").Append(EmailRealizer.Escape(title ?? "")).Append("</title>");
        html.Append("</head>");
        html.Append($"<body style=\"margin: 0; padding: 0; background-color: {page}\">");

        if (!string.IsNullOrEmpty(preheader))
        {
            // The inbox preview line: read by the list view, never by the eye. Hidden every way the
            // clients respect, because any one of them alone leaks on some client.
            html.Append("<div style=\"display: none; max-height: 0; overflow: hidden; mso-hide: all\">")
                .Append(EmailRealizer.Escape(preheader))
                .Append("</div>");
        }

        // Fixed, so that the cell is as wide as the screen and the sheet's 100% is a width: a table laid out by its
        // content makes the cell as wide as the sheet, and the cap then caps nothing. Word's engine reads neither this nor
        // max-width, and keeps the sheet at the width it states.
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse; table-layout: fixed; width: 100%\">");
        html.Append("<tr><td align=\"center\" style=\"padding: 24px 12px\">");
        html.Append($"<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" width=\"{BodyWidth}\" style=\"border-collapse: collapse; width: {BodyWidth}px; max-width: 100%; background-color: {surface}\">");
        // A word longer than the sheet, an address above all, breaks rather than push it wider. Both, because a client
        // that strips one keeps the other: Gmail reads word-break and not overflow-wrap.
        html.Append($"<tr><td style=\"padding: {EmailVisitor.Sides(padding.Resolve(theme.Spacing))}; word-break: break-word; overflow-wrap: anywhere\">");
        html.Append(body);
        html.Append("</td></tr></table>");
        html.Append("</td></tr></table>");
        html.Append("</body></html>");
        return html.ToString();
    }

    /// <summary>
    /// The text alternative, from the SAME tree: one line per text, a blank line where a Column
    /// gap separated sections. Writing it by hand is how the two parts drift; walking the tree is
    /// how they cannot.
    /// </summary>
    private static string PlainText(VisualNode node, IAppTheme theme)
    {
        var text = new StringBuilder();
        node.Accept(new EmailTextVisitor(theme, text), default);
        return text.ToString().Trim();
    }
}
