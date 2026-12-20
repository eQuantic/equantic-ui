namespace eQuantic.UI.Web;

/// <summary>
/// What in a lowered tree takes the keyboard, read where the lowering decides around it (TS twin: <c>focusables.ts</c>):
/// a button, a field, a link that goes somewhere, an element given a place in the Tab order, or one a person types into.
/// </summary>
internal static class Focusables
{
    /// <summary>Whether anything inside <paramref name="element"/>, or the element itself, is a Tab stop (#2433).</summary>
    public static bool Holds(HtmlElement element)
    {
        if (TakesFocus(element)) return true;
        foreach (var child in element.Children)
            if (child is HtmlElement inner && Holds(inner)) return true;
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

    /// <summary>Whether <paramref name="element"/> itself is a Tab stop.</summary>
    private static bool TakesFocus(HtmlElement element)
    {
        // What the element writes verbatim is written last, so it is the attribute the browser reads.
        var verbatim = element switch
        {
            RealizedElement realized => realized.RawAttributes,
            DynamicElement dynamic => dynamic.CustomAttributes,
            _ => null,
        };
        var tag = element switch
        {
            RealizedElement realized => realized.Tag,
            DynamicElement dynamic => dynamic.TagName,
            _ => null,
        };
        var control = tag is "button" or "input" or "select" or "textarea";
        // A disabled control takes no focus in a browser, whatever its tabindex says, so a scroll view of them needs a
        // stop of its own (#2433).
        if (control && (element.Disabled == true || verbatim?.ContainsKey("disabled") == true)) return false;
        if (verbatim is not null && verbatim.TryGetValue("tabindex", out var written))
            return int.TryParse(written, out var index) && index >= 0;
        if (element.TabIndex is { } property) return property >= 0;
        var goes = element.Href is not null || verbatim?.ContainsKey("href") == true;
        return control || (tag == "a" && goes) || element.ContentEditable == "true";
    }
}
