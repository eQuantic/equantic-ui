using System.Text;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Email.EmailRealizer;

namespace eQuantic.UI.Email;

/// <summary>
/// The HTML alternative: the seven words this medium carries, written as the nested tables and
/// inline styles an email client will actually render. What it does NOT carry is
/// <see cref="EmailWalk"/>'s to refuse, shared with the plain-text alternative so the two parts of
/// one message cannot disagree about the tree.
/// <para>
/// One instance per message — the context and the builder are fixed for the pass, so they live on
/// the visitor and the walk carries <see cref="Nothing"/> down.
/// </para>
/// </summary>
internal sealed class EmailVisitor(ComponentContext context, StringBuilder html) : EmailWalk
{
    /// <summary>The look the boxes above the node being written state, each laid over the one around it
    /// (<see cref="BoxStyle.Content"/>, <see cref="ContentStyle.Merge"/>, #1577): what a <see cref="Text"/>
    /// that names no role, no line limit or no alignment is written in. Set around a box's child and
    /// restored after it, and handed to the walk a subtree in another theme is written by.</summary>
    private ContentStyle? _content;

    /// <summary>The ink a text with none of its own takes: the nearest box above it that states one.</summary>
    private ColorToken? _foreground;

    /// <summary>Whether what is being written stands in a cell of a <see cref="Row"/>, which is as wide as its content asks.</summary>
    private bool _inRow;

    /// <summary>Whether what is being written stands in a link drawn as a box, which is as wide as what it holds.</summary>
    private bool _inLink;

    /// <summary>
    /// What a table of the whole width adds to its style: laid out by that width and not by its content, as the one around
    /// the sheet is, or the cell grows with a wide box and the box's <c>max-width: 100%</c> is a share of itself. In a row
    /// or a link the width is the content's own, and there is nothing to lay it out by.
    /// </summary>
    private string Held => _inRow || _inLink ? "" : "; table-layout: fixed";

    /// <summary>
    /// The dp a distance is in the theme this message is written in (#2448), which a spacer row, a cell's padding and every
    /// other length of the message is written as: a literal is itself, a step the rung of the scale of the theme in effect
    /// (<see cref="Under"/> hands a <see cref="Theme"/>'s to the walk of its subtree). Resolved here and written as px,
    /// where the web writes a variable: a mail client drops custom properties, so a step has nowhere to be read later.
    /// </summary>
    internal float Resolve(Space space) => context.Theme.Spacing.Resolve(space);

    /// <summary>The insets in dp, each side as <see cref="Resolve(Space)"/> answers it.</summary>
    private ResolvedInsets Resolve(EdgeInsets insets) => insets.Resolve(context.Theme.Spacing);

    /// <inheritdoc/>
    public override Nothing Visit(UiComponent node, Nothing state)
    {
        using var _ = ComponentBoundary.Enter(node);
        return node.Build(context).Accept(this, state);
    }

    /// <inheritdoc/>
    private protected override EmailWalk Under(IAppTheme theme) =>
        new EmailVisitor(new ComponentContext(theme, context.TypeScale, context.Density,
            route: context.Route, inFlow: context.InFlow, reducedMotion: context.ReducedMotion, appMode: context.AppMode), html) { _content = _content, _foreground = _foreground, _inRow = _inRow, _inLink = _inLink };

    /// <summary>
    /// A Column is a table with one row per child. Its gap — which no email engine implements as a
    /// property — is a SPACER ROW with an explicit height, between children and never after the
    /// last, which is exactly what <c>gap</c> means.
    /// <para>
    /// MainAlign is VACUOUS here, on both axes, and that is documented rather than fenced: an email
    /// table sizes to its content, so there is no free space for Start/Center/End to distribute and
    /// no gap for SpaceBetween to widen — every value renders identically, which is faithful, not
    /// divergent. Cross is real (a narrower child sits somewhere in a full-width column) and maps
    /// to the cell's align; padding wraps the table in the one-cell shell email understands.
    /// </para>
    /// </summary>
    public override Nothing Visit(Column node, Nothing state)
    {
        var padding = Resolve(node.Padding);
        var gap = Resolve(node.Gap);
        OpenPadding(padding);
        html.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse{Held}\">");
        var first = true;
        foreach (var child in node.Children)
        {
            if (!first && gap > 0)
                html.Append($"<tr><td style=\"height: {Px(gap)}; line-height: {Px(gap)}; font-size: 0\">&nbsp;</td></tr>");
            first = false;

            // Per CHILD, because AlignSelf overrides the column's cross for that child alone —
            // each child owns a cell here, so the medium expresses it for free.
            var align = (child.AlignSelf ?? node.Cross) switch
            {
                CrossAlign.Center => " align=\"center\"",
                CrossAlign.End => " align=\"right\"",
                _ => "",
            };
            html.Append($"<tr><td{align} style=\"vertical-align: top\">");
            child.Accept(this, state);
            html.Append("</td></tr>");
        }
        html.Append("</table>");
        ClosePadding(padding);
        return state;
    }

    /// <summary>A Row is exactly one table row; its gap is a spacer CELL with an explicit width.</summary>
    public override Nothing Visit(Row node, Nothing state)
    {
        var padding = Resolve(node.Padding);
        var gap = Resolve(node.Gap);
        OpenPadding(padding);
        html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse\"><tr>");
        var first = true;
        var words = WordsStayWhole(node, padding, gap) ? "; word-break: normal; overflow-wrap: normal" : "";
        var around = _inRow;
        _inRow = true;
        foreach (var child in node.Children)
        {
            if (!first && gap > 0)
                html.Append($"<td style=\"width: {Px(gap)}; font-size: 0\">&nbsp;</td>");
            first = false;

            html.Append($"<td style=\"vertical-align: {CrossOf(child.AlignSelf ?? node.Cross)}{words}\">");
            child.Accept(this, state);
            html.Append("</td>");
        }
        _inRow = around;
        html.Append("</tr></table>");
        ClosePadding(padding);
        return state;
    }

    /// <summary>
    /// A Text carries the theme's ramp INLINE — size, line-height, weight, tracking, slant and
    /// face — and its ink as one literal color. Runs render as nested inline elements so a bold
    /// word, a colored fragment or a LINKED run survives into the mail; flattening them was a
    /// silent loss, and a linked run in particular became text the reader could not act on.
    /// </summary>
    public override Nothing Visit(Text node, Nothing state)
    {
        // The two Text options this medium cannot express, fenced rather than approximated:
        // gradient ink (background-clip: text is not email CSS — a solid stand-in would be a
        // different ink nobody chose) and MaxLines (no client clamps lines, and showing MORE text
        // than the author bounded is a content divergence, not a style one).
        if (node.Gradient is not null)
            throw new NotSupportedException(
                "Gradient text cannot be realized in an email — no client paints it. Give the "
                + "email's text a solid color.");
        // What it names, else what the boxes above it state (#1577): a line limit a box states is
        // as unrealizable here as one the text names.
        var look = node.Under(_content);
        if (look.MaxLines > 0)
            throw new NotSupportedException(
                "MaxLines cannot be realized in an email — no client clamps lines, so the whole "
                + "text would show. Shorten the content for this medium instead.");

        var theme = context.Theme;
        var style = node.Resolve(theme, theme, _content);
        var ink = Literal(node.Color ?? _foreground ?? theme.TextPrimary, theme);

        // text-align applies to blocks, so an aligned paragraph gets a block wrapper; a start-
        // aligned one (the default) stays inline and composes inside Rows and Links unchanged.
        var aligned = look.Align != TextAlignment.Start;
        if (aligned)
            html.Append($"<div style=\"text-align: {(look.Align == TextAlignment.Center ? "center" : "right")}\">");

        // A heading level keeps its ELEMENT — outline navigation in the clients and screen readers
        // that offer it — with margin zeroed so the tag is semantics, not layout.
        var tag = node.HeadingLevel is >= 1 and <= 6 ? $"h{node.HeadingLevel}" : "span";
        html.Append($"<{tag} style=\"");
        if (tag != "span") html.Append("margin: 0; display: inline; ");
        html.Append($"font-size: {Px(style.Size)}; ")
            .Append($"line-height: {Px(style.LineHeight)}; ")
            .Append($"font-weight: {(int)style.Weight}; ");
        if (style.Tracking != 0)
            html.Append($"letter-spacing: {Px(style.Tracking)}; ");
        if (style.Italic)
            html.Append("font-style: italic; ");
        if (node.Tabular)
            html.Append("font-variant-numeric: tabular-nums; ");
        html.Append($"font-family: {Family(style.Family?.Name, style.Mono)}; ")
            .Append($"color: {ink}\">");

        if (node.Spans is { Count: > 0 } spans)
            foreach (var run in spans) WriteRun(run, theme);
        else
            html.Append(EmailRealizer.Text(node.PlainContent));

        html.Append($"</{tag}>");
        if (aligned) html.Append("</div>");
        return state;
    }

    /// <summary>A Box paints a background and padding on its cell — the two things a Box means here.</summary>
    public override Nothing Visit(Box node, Nothing state)
    {
        var cell = new StringBuilder("vertical-align: top");

        if (node.Style.Background is { } fill)
        {
            var (color, image) = fill.Accept(new EmailFill(context.Theme), default(Nothing));
            if (color is not null) cell.Append($"; background-color: {color}");
            if (image is not null) cell.Append($"; background-image: {image}");
        }
        // Start/End resolve as left/right: an email body is LTR unless the document says otherwise,
        // and direction-aware layout is beyond what this medium can promise.
        cell.Append("; padding: ").Append(Sides(Resolve(node.Style.Padding)));
        // A radius is honoured by the clients that can (Apple Mail, Gmail) and squarely ignored by
        // Word's engine — a degradation, not a divergence: the box is the same box with corners.
        // Per-corner, because CornerRadii is per-corner and collapsing to TopLeft changed shapes.
        if (node.Style.CornerRadius is { } radius && radius != CornerRadii.Zero)
            cell.Append("; border-radius: ").Append(Radius(radius));

        // The border, side by side where the sides differ, in the forms CSS can say inline. Start/End resolve as
        // left/right, the same LTR promise the padding makes. An alignment and an overlay have no inline form a mail
        // client can be trusted with, so the border is written inside (#2556).
        if (node.Style.Border is { IsNone: false } border)
        {
            string Line(BorderSide side) => $"{Px(side.Width)} {LineStyle(side.Line)} {Literal(side.Color, context.Theme)}";
            if (border.IsUniform)
                cell.Append($"; border: {Line(border.Start)}");
            else
            {
                if (!border.Top.IsNone) cell.Append($"; border-top: {Line(border.Top)}");
                if (!border.End.IsNone) cell.Append($"; border-right: {Line(border.End)}");
                if (!border.Bottom.IsNone) cell.Append($"; border-bottom: {Line(border.Bottom)}");
                if (!border.Start.IsNone) cell.Append($"; border-left: {Line(border.Start)}");
            }
        }

        var (table, floor) = SizeOf(node);
        html.Append($"<table role=\"presentation\" {table}\"><tr><td ");
        if (floor > 0)
        {
            html.Append($"height=\"{Whole(floor)}\" ");
            cell.Append($"; height: {Px(floor)}");
        }
        // A cell with nothing in it is as tall as a line of text, whatever height is stated around it.
        if (node.Child is null) cell.Append("; line-height: 0; font-size: 0");
        html.Append($"style=\"{cell}\">");
        if (node.Child is { } child)
        {
            // Its look over the look around it, for its child only (#1577).
            var (around, ink) = (_content, _foreground);
            _content = ContentStyle.Merge(around, node.Style.Content);
            _foreground = node.Style.Foreground ?? ink;
            try
            {
                child.Accept(this, state);
            }
            finally
            {
                (_content, _foreground) = (around, ink);
            }
        }
        else html.Append("&nbsp;");
        html.Append("</td></tr></table>");
        return state;
    }

    /// <summary>
    /// The attributes of the box's table, its style left open, and the height its cell may not go under (0 = none).
    /// A stated side is the whole box, padding and border included, as on every target, which is what a table's own
    /// width and height are. A cell's height is its content's alone, so what surrounds the content comes out of the
    /// minimum it carries. Whatever a table states, it is never shorter than what is in it, so a maximum height
    /// holds a stated height and never the content. Word's engine reads the attributes and none of the bounds.
    /// </summary>
    private (string Table, float Floor) SizeOf(Box box)
    {
        var (width, height) = (Fixed(box.Style.Width), Fixed(box.Style.Height));
        if (box.Style.AspectRatio is > 0 and var aspect)
        {
            if (width > 0 && box.Style.Height.Kind == SizeKind.Hug) height = width / aspect;
            else if (height > 0 && box.Style.Width.Kind == SizeKind.Hug) width = height * aspect;
        }
        var widest = Fixed(box.Style.MaxWidth);
        if (Fixed(box.Style.MaxHeight) is > 0 and var tallest) height = MathF.Min(height, tallest);
        if (width > 0 && widest > 0) width = MathF.Min(width, widest);

        var table = new StringBuilder(width > 0 ? $"width=\"{Whole(width)}\" " : "width=\"100%\" ");
        if (height > 0) table.Append($"height=\"{Whole(height)}\" ");
        table.Append("cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse");
        table.Append(width > 0 ? $"; width: {Px(width)}" : Held);
        if (box.Style.MinWidth > 0) table.Append($"; min-width: {Px(box.Style.MinWidth)}");
        // A box wider than the phone takes the phone's width, as an image does, and not in a row, for the same reason.
        if (width > 0 && !_inRow) table.Append("; max-width: 100%");
        else if (width <= 0 && widest > 0) table.Append($"; max-width: {Px(widest)}");
        if (height > 0) table.Append($"; height: {Px(height)}");

        var padding = Resolve(box.Style.Padding);
        var around = padding.Top + padding.Bottom;
        if (box.Style.Border is { IsNone: false } border) around += border.Top.Width + border.Bottom.Width;
        return (table.ToString(), MathF.Max(0, box.Style.MinHeight - around));
    }

    /// <summary>A size as an attribute takes it, a whole number, and never the 0 that would be no box at all.</summary>
    private static int Whole(float size) => (int)MathF.Max(1, MathF.Round(size));

    private static float Fixed(SizeValue value) => value.Kind == SizeKind.Fixed ? value.Value : 0;

    /// <summary>What a sheet holds on a phone of 320, the narrowest there is: its margins and its own padding of 24 are out.</summary>
    private const float NarrowestRoom = 320 - 2 * 12 - 2 * 24;

    /// <summary>The room a cell needs for its words to break and still be read: about ten letters.</summary>
    private const float ReadableRoom = 80;

    /// <summary>
    /// Whether the words of a row stay whole. The sheet lets a word longer than it break anywhere, and a cell whose words
    /// may break anywhere can be made one letter wide. Two of them would share the row by their content, a short word
    /// broken to fit a long sentence. One of them takes what the sized children leave, which has to be room enough on
    /// the narrowest phone.
    /// </summary>
    private static bool WordsStayWhole(Row row, ResolvedInsets padding, float gap)
    {
        var sized = row.Children.Select(StatedWidth).Where(width => width > 0).ToList();
        if (row.Children.Count - sized.Count > 1) return true;
        var left = NarrowestRoom - padding.Start - padding.End - gap * (row.Children.Count - 1) - sized.Sum();
        return left < ReadableRoom;
    }

    /// <summary>The width a child states for itself, so that what is inside it cannot make its cell narrower, or 0.</summary>
    private static float StatedWidth(VisualNode child) => child switch
    {
        Image image => EmailBox(image).Width,
        Box box => Fixed(box.Style.Width),
        _ => 0,
    };

    private static string LineStyle(BorderLine line) =>
        line switch { BorderLine.Dashed => "dashed", BorderLine.Dotted => "dotted", _ => "solid" };

    /// <summary>
    /// An image by ABSOLUTE http(s) address, sized by ATTRIBUTES. The reader's client opens the
    /// message with no origin to resolve a relative URL against, and Gmail strips <c>data:</c>
    /// URIs — so either one is an error here, not a broken picture in someone's inbox. Word's
    /// engine sizes images from the width/height attributes, and <c>display: block</c> kills the
    /// baseline gap every client adds under an inline image.
    /// <para>
    /// FIT, in a medium with no <c>object-fit</c> and no cropping: <see cref="ImageFit.Contain"/>
    /// scales by width with the height left auto (whole source visible, the box's height follows
    /// the image); <see cref="ImageFit.Cover"/> and <see cref="ImageFit.Stretch"/> pin both
    /// dimensions — identical output, and for Cover that carries a CONTRACT: email cannot crop, so
    /// the asset must be served at the box's aspect ratio, or it will distort exactly as Stretch
    /// promises to.
    /// </para>
    /// <para>A size the image leaves out is derived and written; a fill or the window is refused (<see cref="EmailBox"/>).</para>
    /// </summary>
    public override Nothing Visit(Image node, Nothing state)
    {
        if (!IsCarried(node.Source.Location)) RequireAbsolute(node.Source.Location, "An image in an email", allowMailto: false);
        var (width, height) = EmailBox(node);

        // One mode, decided once: colors take the theme's light leg, artwork takes the light source.
        html.Append($"<img src=\"{EscapeAttribute(node.Source.Location)}\" width=\"{(int)width}\" ");
        if (node.Fit != ImageFit.Contain)
            html.Append($"height=\"{(int)height}\" ");
        html.Append($"alt=\"{EscapeAttribute(node.Label)}\" ")
            .Append($"style=\"display: block; border: 0; width: {Px(width)}; ");
        // An image wider than the phone it is read on takes the phone's width, and the height follows by the file's own
        // shape, so only one drawn in that shape can. In a row it keeps its width: a cell would rather make the image
        // smaller than break the words beside it.
        var keepsShape = node.Fit == ImageFit.Contain
            || (node.Source.Aspect > 0 && MathF.Abs(width / node.Source.Aspect - height) <= 1);
        if (keepsShape && !_inRow) html.Append("max-width: 100%; height: auto");
        else html.Append(node.Fit == ImageFit.Contain ? "height: auto" : $"height: {Px(height)}");
        if (node.CornerRadius != CornerRadii.Zero)
            html.Append("; border-radius: ").Append(Radius(node.CornerRadius));
        html.Append("\">");
        return state;
    }

    /// <summary>
    /// The box of an image in pixels (#682): the sizes it gives, and a size it leaves out derived from the other and its
    /// aspect by the vocabulary's rule, rounded to a whole pixel, which Word's engine reads from the attributes. A fill
    /// or the window has no pixel to write: a percentage on an image is measured against the file in Outlook on Windows,
    /// and no client's engine is asked for an aspect.
    /// </summary>
    private static (float Width, float Height) EmailBox(Image image)
    {
        if (image.Width.Kind is SizeKind.Fill or SizeKind.WindowMinus
            || image.Height.Kind is SizeKind.Fill or SizeKind.WindowMinus)
            throw new NotSupportedException(
                $"The image \"{image.Source.Location}\" takes its size from the room around it, and an email sizes an "
                + "image in pixels: a percentage is measured against the file in Outlook on Windows. Give it a width in dp.");
        return (image.Width.Kind, image.Height.Kind) switch
        {
            (SizeKind.Fixed, SizeKind.Fixed) => (image.Width.Value, image.Height.Value),
            (SizeKind.Fixed, _) => (image.Width.Value, MathF.Round(image.HeightAt(image.Width.Value))),
            (_, SizeKind.Fixed) => (MathF.Round(image.WidthAt(image.Height.Value)), image.Height.Value),
            _ => (MathF.Round(image.Source.Width), MathF.Round(image.HeightAt(image.Source.Width))),
        };
    }

    /// <summary>
    /// A Link is a destination and a child; the child says what it looks like. A TEXT child is
    /// underlined — there is no hover in this medium to reveal a link, so it must look like one. A
    /// painted child (the bulletproof-button pattern: a Box around a label) is not — the box is the
    /// affordance — and the anchor is inline-block so it takes the box's size.
    /// </summary>
    public override Nothing Visit(Link node, Nothing state)
    {
        RequireAbsolute(node.Destination, "A link in an email", allowMailto: true);

        // Nested anchors are invalid HTML with an ambiguous destination — and both were said by the
        // AUTHOR, so neither can silently win.
        if (node.Child is Text { Spans: { Count: > 0 } } inner
            && inner.Spans.Any(run => run.Destination is not null))
            throw new NotSupportedException(
                "A Link around a Text that contains linked runs would nest anchors, which no HTML "
                + "allows. Link the runs, or the paragraph — one of them.");

        var textual = node.Child is Text;
        html.Append($"<a href=\"{EscapeAttribute(node.Destination)}\" ");
        if (!string.IsNullOrEmpty(node.Label))
            html.Append($"aria-label=\"{EscapeAttribute(node.Label)}\" ");
        html.Append("")
            .Append(textual
                ? "style=\"text-decoration: underline; color: inherit\">"
                : "style=\"text-decoration: none; color: inherit; display: inline-block" + (_inRow ? "\">" : "; max-width: 100%\">"));
        var around = _inLink;
        _inLink = true;
        node.Child.Accept(this, state);
        _inLink = around;
        html.Append("</a>");
        return state;
    }

    // ---- what the arms are written with -------------------------------------------------------

    /// <summary>Container padding, in the one form every client honours: a one-cell wrapper table.</summary>
    private void OpenPadding(ResolvedInsets padding)
    {
        if (padding == default) return;
        html.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse{Held}\"><tr><td style=\"padding: {Sides(padding)}\">");
    }

    private void ClosePadding(ResolvedInsets padding)
    {
        if (padding != default) html.Append("</td></tr></table>");
    }

    /// <summary>A padding's value as CSS writes it inline: one length when the four sides agree, else the four, Start and
    /// End as left and right.</summary>
    internal static string Sides(ResolvedInsets padding) =>
        padding.Top == padding.End && padding.End == padding.Bottom && padding.Bottom == padding.Start
            ? Px(padding.Top)
            : $"{Px(padding.Top)} {Px(padding.End)} {Px(padding.Bottom)} {Px(padding.Start)}";

    private static string CrossOf(CrossAlign cross) => cross switch
    {
        CrossAlign.Start => "top",
        CrossAlign.End => "bottom",
        // vertical-align cannot stretch; top is the least surprising reading of "fill the row".
        CrossAlign.Stretch => "top",
        _ => "middle",
    };

    /// <summary>One run: only what it OVERRIDES is declared, and a destination makes it an anchor.</summary>
    private void WriteRun(TextRun run, IAppTheme theme)
    {
        var overrides = new StringBuilder();
        if (run.Color is { } color) overrides.Append($"color: {Literal(color, theme)}; ");
        if (run.Weight is { } weight) overrides.Append($"font-weight: {(int)weight}; ");
        if (run.Italic) overrides.Append("font-style: italic; ");
        // A mono RUN takes the THEME's code face, not the paragraph's. Those are two different
        // things and the first version conflated them: not inheriting the paragraph's proportional
        // family is right, and it does not follow that the run gets no family at all. The web picks
        // this up for free because its mono stack is `var(--eq-font-mono, …)` and the sheet declares
        // that from the theme; email has no variable to read, so it asks.
        if (run.Mono) overrides.Append($"font-family: {Family(theme.MonoFamily?.Name, mono: true)}; ");
        // The run-level escape hatch — inline code at 13.5 inside a 16 paragraph — carries its own
        // size and line, exactly as Text.StyleOverride does at paragraph level.
        if (run.StyleOverride is { } runStyle)
            overrides.Append($"font-size: {Px(runStyle.Size)}; line-height: {Px(runStyle.LineHeight)}; ");

        var tag = run.Destination is not null ? "a" : overrides.Length > 0 ? "span" : null;
        if (tag is null)
        {
            html.Append(EmailRealizer.Text(run.Content));
            return;
        }

        html.Append('<').Append(tag);
        if (run.Destination is { } destination)
        {
            RequireAbsolute(destination, "A linked run in an email", allowMailto: true);
            // A linked run is body text: it must look like a link (underline — no hover exists
            // here) but keep the paragraph's ink unless the run says otherwise.
            html.Append($" href=\"{EscapeAttribute(destination)}\"");
            overrides.Append("text-decoration: underline; ");
            if (run.Color is null) overrides.Append("color: inherit; ");
        }
        if (overrides.Length > 0)
            html.Append($" style=\"{overrides.ToString().TrimEnd(' ', ';')}\"");
        html.Append('>').Append(EmailRealizer.Text(run.Content)).Append($"</{tag}>");
    }

    /// <summary>Whether the message carries the image itself, as a part of it named by its Content-ID (RFC 2392).</summary>
    private static bool IsCarried(string address) =>
        address.StartsWith("cid:", StringComparison.OrdinalIgnoreCase) && address.Length > "cid:".Length;

    /// <summary>
    /// Absolute http(s) — the only address that means anything in an inbox — plus <c>mailto:</c>
    /// where a LINK is being validated: a mailto image source would be a guaranteed broken picture.
    /// </summary>
    private static void RequireAbsolute(string address, string what, bool allowMailto)
    {
        if (address.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException(
                $"{what} cannot use a data: URI — Gmail strips them. Serve the asset from an "
                + "absolute https URL.");
        if (allowMailto && address.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
        {
            if (address.Length <= "mailto:".Length)
                throw new NotSupportedException($"{what} has a mailto: with nobody in it.");
            return;
        }
        // A real parse, not a prefix check: "https://" alone, or a host-less address, passed the
        // prefix and became a guaranteed-broken src/href — the exact thing this fence exists for.
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || uri.Host.Length == 0)
            throw new NotSupportedException(
                $"{what} needs an absolute http(s) address ('{address}' is not): the reader's "
                + "client opens the message with no origin to resolve it against.");
    }

    /// <summary>
    /// The face a theme named, quoted in front of the stack this target falls back to.
    ///
    /// <para>
    /// Email has stacks of ITS OWN rather than the web's, and deliberately: there is no
    /// <c>var()</c> to read here — custom properties are unsupported across most clients — so the
    /// fallbacks are spelled out and chosen for what mail clients actually have. The NAMED face
    /// goes in front for the same reason it does on the web: a recipient whose machine has the
    /// brand renders the design, and everyone else lands on a stack that was chosen rather than
    /// whatever the client felt like. No registration is possible here and none is implied.
    /// </para>
    ///
    /// <para>
    /// The effective style is already merged upstream (<c>text.StyleOverride ?? theme.Type(role)</c>),
    /// so unlike the web there is no role-versus-node split to keep: email renders once and is never
    /// hydrated, which is exactly why the role's face can be written inline here and must not be
    /// there.
    /// </para>
    /// </summary>
    private static string Family(string? family, bool mono)
    {
        var stack = mono
            ? "ui-monospace, 'Cascadia Mono', 'Segoe UI Mono', Menlo, Consolas, monospace"
            : "-apple-system, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif";
        return FaceName.Usable(family) is { } face ? $"\"{face}\", {stack}" : stack;
    }

    /// <summary>Four corners in CSS order, one value when uniform.</summary>
    private static string Radius(CornerRadii radius) =>
        radius.TopLeft == radius.TopRight && radius.TopRight == radius.BottomRight
            && radius.BottomRight == radius.BottomLeft
            ? Px(radius.TopLeft)
            : $"{Px(radius.TopLeft)} {Px(radius.TopRight)} {Px(radius.BottomRight)} {Px(radius.BottomLeft)}";
}
