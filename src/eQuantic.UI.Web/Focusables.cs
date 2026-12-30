using System.Globalization;

namespace eQuantic.UI.Web;

/// <summary>
/// What in a lowered tree takes the keyboard, read where the lowering decides around it (TS twin: <c>focusables.ts</c>):
/// a button, a field, a link that goes somewhere, a frame, a summary, a player with its controls, an element given a place
/// in the Tab order, or one a person types into.
/// </summary>
internal static class Focusables
{
    /// <summary>Whether anything inside <paramref name="element"/>, or the element itself, is a Tab stop (#2433).</summary>
    public static bool Holds(HtmlElement element, bool disabledAround = false)
    {
        if (TakesFocus(element, disabledAround)) return true;
        // A disabled fieldset, which only an escape hatch writes, disables the controls in it, but for the ones in its
        // first legend.
        var disables = element is DynamicElement { TagName: "fieldset" } fieldset
            && (fieldset.Disabled == true || fieldset.CustomAttributes?.ContainsKey("disabled") == true);
        var legend = disables ? element.Children.FirstOrDefault(child => child is DynamicElement { TagName: "legend" }) : null;
        foreach (var child in element.Children)
            if (child is HtmlElement inner && Holds(inner, disabledAround || (disables && child != legend))) return true;
        return false;
    }

    /// <summary>
    /// Takes every Tab stop inside <paramref name="element"/> out of the Tab order, leaving each a target for a pointer
    /// (#2434): what a reader is told is not there is no stop either.
    /// </summary>
    public static void Untabbable(HtmlElement element)
    {
        foreach (var child in element.Children)
        {
            if (child is not HtmlElement inner) continue;
            if (TakesFocus(inner))
            {
                // The verbatim attribute is written after the property, so the one that is there is the one set.
                var verbatim = inner switch
                {
                    RealizedElement realized => realized.RawAttributes,
                    DynamicElement dynamic => dynamic.CustomAttributes,
                    _ => null,
                };
                if (verbatim is not null && verbatim.ContainsKey("tabindex")) verbatim["tabindex"] = "-1";
                else inner.TabIndex = -1;
            }
            Untabbable(inner);
        }
    }

    /// <summary>
    /// Writes <c>autofocus</c> on the first Tab stop inside <paramref name="element"/>, or on the element itself, when it is
    /// a field a person types into (#1900). Any other first stop is left alone, and so is what follows it: the focus is the
    /// first stop's, and the client gives it there.
    /// </summary>
    public static void AutofocusText(HtmlElement element)
    {
        if (FirstStop(element) is RealizedElement { RawAttributes: { } written } field && IsText(field.Tag, written.GetValueOrDefault("type")))
            written["autofocus"] = "";
    }

    /// <summary>The first Tab stop inside <paramref name="element"/>, or the element itself, in document order.</summary>
    private static HtmlElement? FirstStop(HtmlElement element)
    {
        if (TakesFocus(element)) return element;
        foreach (var child in element.Children)
            if (child is HtmlElement inner && FirstStop(inner) is { } stop) return stop;
        return null;
    }

    /// <summary>Whether what the lowering wrote as <paramref name="tag"/> of <paramref name="type"/> is a text field.</summary>
    private static bool IsText(string tag, string? type) => tag == "textarea" || (tag == "input" && type is "text" or "tel" or "password");

    /// <summary>Whether <paramref name="element"/> itself is a Tab stop.</summary>
    private static bool TakesFocus(HtmlElement element, bool disabledAround = false)
    {
        // What the element writes verbatim is written last, so it is the attribute the browser reads.
        var (tag, verbatim) = element switch
        {
            RealizedElement realized => (realized.Tag, realized.RawAttributes),
            DynamicElement dynamic => (dynamic.TagName, dynamic.CustomAttributes),
            _ => (null, null),
        };
        return IsTabStop(tag, (element, verbatim), static (from, name) =>
            from.verbatim is { } written && written.TryGetValue(name, out var value) ? value : name switch
            {
                "tabindex" => from.element.TabIndex?.ToString(CultureInfo.InvariantCulture),
                "disabled" => from.element.Disabled == true ? "" : null,
                "href" => from.element.Href,
                "contenteditable" => from.element.ContentEditable,
                _ => null,
            }, disabledAround);
    }

    /// <summary>Whether anything inside <paramref name="node"/>, or the node itself, is a Tab stop, in a tree already
    /// rendered.</summary>
    public static bool Holds(HtmlNode node, bool disabledAround = false)
    {
        static string? Read(HtmlNode from, string name) => from.Attributes.TryGetValue(name, out var value) ? value : null;

        if (IsTabStop(node.Tag, node, Read, disabledAround)) return true;
        // A disabled fieldset disables the controls in it, but for the ones in its first legend.
        var disables = node.Tag == "fieldset" && Read(node, "disabled") is not null;
        var legend = disables ? node.Children.FirstOrDefault(child => child.Tag == "legend") : null;
        foreach (var child in node.Children)
            if (Holds(child, disabledAround || (disables && child != legend))) return true;
        return false;
    }

    /// <summary>
    /// Whether anything inside <paramref name="node"/>, or the node itself, is a control nobody can use now (#1900): one the
    /// browser disables, or one that says it is, where its element cannot be disabled (a tree's row).
    /// </summary>
    public static bool HoldsDisabled(HtmlNode node) =>
        node.Attributes.ContainsKey("disabled") || node.Attributes.GetValueOrDefault("aria-disabled") == "true"
        || node.Children.Any(HoldsDisabled);

    /// <summary>
    /// Whether Tab stops at an element of <paramref name="tag"/> whose attributes <paramref name="read"/> answers from
    /// <paramref name="from"/>, read ONE way (#2124, TS twin: <c>tab-stops.ts</c>, <c>reachOf</c>) as the browsers do:
    /// each case, with what Chromium and Firefox answer, is in <c>tab-stops.fixture.json</c>, which both twins read.
    /// <paramref name="disabledAround"/> says it stands in a disabled fieldset, which disables the controls in it and
    /// nothing else.
    /// </summary>
    private static bool IsTabStop<T>(string? tag, T from, Func<T, string, string?> read, bool disabledAround)
    {
        // A disabled control takes no focus in a browser, whatever its tabindex says, so a scroll view of them needs a
        // stop of its own (#2433).
        var control = tag is "button" or "input" or "select" or "textarea";
        if (control && (disabledAround || read(from, "disabled") is not null)) return false;
        if (tag == "input" && string.Equals(read(from, "type"), "hidden", StringComparison.OrdinalIgnoreCase)) return false;
        // A tabindex that holds no value is no tabindex: the element is what it is without one.
        if (HtmlInteger(read(from, "tabindex") ?? "") is { } index) return index >= 0;
        if (read(from, "contenteditable")?.ToLowerInvariant() is "" or "true" or "plaintext-only") return true;
        return tag switch
        {
            "a" or "area" => read(from, "href") is not null,
            "audio" or "video" => read(from, "controls") is not null,
            "iframe" or "summary" => true,
            _ => control,
        };
    }

    /// <summary>
    /// The integer an attribute's value holds, read by the HTML standard's rules for parsing integers, as the browser
    /// reads a <c>tabindex</c>: ASCII whitespace skipped, an optional sign, the digits, and whatever follows them ignored
    /// (<c>"-1x"</c> is -1). Null when no digit begins it, or when it is out of an integer's range, where the browsers
    /// read no value either.
    /// </summary>
    internal static int? HtmlInteger(string value)
    {
        var at = 0;
        while (at < value.Length && value[at] is ' ' or '\t' or '\n' or '\f' or '\r') at++;
        var start = at;
        if (at < value.Length && value[at] is '-' or '+') at++;
        var digits = at;
        while (at < value.Length && char.IsAsciiDigit(value[at])) at++;
        return at > digits && int.TryParse(value.AsSpan(start, at - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var index)
            ? index
            : null;
    }
}
