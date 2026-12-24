namespace eQuantic.UI.Web;

/// <summary>
/// How a <see cref="Primitives.MergeSemantics"/> is written into the markup it lowered (TS twin:
/// <c>mergeReading</c>), so a reader hears the subtree as ONE stop, as Photon's semantics walk says it.
///
/// <para>
/// The subtree is read in order and cut into PARTS, the pieces a reader would have stopped on: an element
/// holding only text, an element named by a label, an element with a role of its own. A layout element
/// around them is walked into, so the parts of a row are named apart and a reader hears a word between
/// them, as Photon joins its stops. What a reader already passes over is no part. Each part with something
/// to say is named by an id and hidden, and the one stop names itself by those ids. When a control is in the
/// subtree, the first one is the stop: its <c>aria-labelledby</c> lists the parts and itself, in reading order,
/// so its role, its value and its states stay its own and its name is the whole row. With no control the host is
/// the stop, a <c>role="group"</c> named the same way. A later control is left as it is, a stop of its own, as on
/// Photon.
/// </para>
///
/// <para>
/// A CONTAINER (an element with a role that groups) is walked into, and the label its author gave it is a part said before
/// its contents, unless a part inside names it. When it holds no control it is hidden too, or a reader would land on it
/// after the merged stop and hear it again (#2905). When it holds one it stays, since hiding it would hide the control.
/// </para>
///
/// <para>
/// A PART that names or describes the control is read where it stands, and the control lists it no more, or a reader would
/// hear its words twice. What stands OVER THE PAGE, a dialog or a panel written inside the merge, is no part of it: a
/// reader meets it apart, as Photon lays it apart.
/// </para>
///
/// <para>
/// A merge that is a HEADING reads differently in one way: the host is the stop, whatever is inside, named
/// by the parts it hides, and a control inside is left as it is and is no part of the name, since a heading
/// is not pressed. The host's tag and role are written by the lowering, which knows what the child lowered to,
/// and only when a part says something: a heading with nothing to say is no stop, as on Photon.
/// </para>
///
/// <para>
/// THE NAME IS THE BROWSER'S TO COMPUTE, never a string written here. A part named by
/// <c>aria-labelledby</c> is read however hidden, so what it says reaches the name while it is no stop of
/// its own, and when its text changes the name changes with it: nothing here goes stale. Only the parts
/// themselves are found from the markup, which is why the browser's lowering marks every element it walks
/// as reached into, so a component inside is never lowered again without the merge around it.
/// </para>
///
/// <para>
/// The ids are the merge's path scope (<see cref="LoweringPath.Scope"/>) and an index in reading order,
/// the same on the server's first pass and after hydration. An element that has an id keeps it.
/// </para>
/// </summary>
internal static class MergedReading
{
    /// <summary>The roles that group what they hold, walked into like a layout element: a reader reads them
    /// and goes on into their contents, so their contents are the parts.</summary>
    private static readonly HashSet<string> ContainerRoles = new(StringComparer.Ordinal)
    {
        "group", "status", "log", "alert", "list", "listbox", "table", "grid", "row", "rowgroup", "cell", "columnheader",
        "rowheader", "tablist", "radiogroup", "dialog", "alertdialog", "tree", "region", "none", "presentation",
    };

    /// <summary>The ARIA roles of the controls a merge's stop becomes, Photon's
    /// <c>SemanticsVisitor.IsControl</c> written as the web writes them.</summary>
    private static readonly HashSet<string> ControlRoles = new(StringComparer.Ordinal)
    {
        "button", "link", "textbox", "searchbox", "slider", "checkbox", "switch", "gridcell", "radio", "tab",
        "menuitem", "menuitemcheckbox", "menuitemradio", "option", "combobox", "treeitem",
    };

    /// <summary>Writes the merged reading into <paramref name="child"/>, and answers the ids that name the host
    /// around it, or null when the host is no stop: a control inside is the stop, or nothing in the subtree says
    /// anything. A <paramref name="heading"/> is named by its parts and names itself, never a control inside
    /// it.</summary>
    public static string? Merge(IComponent child, string idPrefix, bool heading = false)
    {
        var control = heading ? null : FirstControl(child, heard: true);
        var ids = new List<string>();
        var walked = new List<RealizedElement>();
        // The parts read whole, and where among the ids the control says its own.
        var whole = new List<RealizedElement>();
        var own = 0;
        var next = 0;
        Collect(child);
        // What a part inside named is named by the words this hid from it.
        foreach (var element in walked) NamingParts.Merged(element);
        if (control is not null)
        {
            // What the merge says before or after the control, the control says no more: of the ids it is listed by, a part's
            // or an inner merge's, the ones left are those of words read nowhere else.
            var said = new HashSet<string>(ids);
            foreach (var element in whole) IdsSaid(element, said);
            var listed = Ids(Attribute(control, "aria-labelledby") ?? control.AriaLabelledBy ?? "");
            var left = listed.SelectMany(ReadNowhereElse).Where(id => !said.Contains(id) && Speaks(id)).ToArray();
            // With no part that says something to name it, it says itself.
            ids.InsertRange(own, left.Length > 0 ? left : listed.Any(Speaks) ? [] : Own(control, $"{idPrefix}-c"));
            NamingParts.List(control, "aria-describedby",
                described => string.Join(" ", Ids(described ?? "").Where(id => !said.Contains(id))));
            // Only its own name: nothing to join, so the control is read as it was.
            if (ids.Any(id => id != Attribute(control, "id"))) Set(control, "aria-labelledby", string.Join(" ", ids));
            if (child is RealizedElement read && FirstControl(child, heard: true) is not null) read.MergedIntoAControl = true;
            return null;

            // A part that holds a container the merge read into, which keeps its role: only its controls are read nowhere
            // else.
            IEnumerable<string> ReadNowhereElse(string id) =>
                !said.Contains(id) && ElementOf(child, id) is { } part && walked.Contains(part)
                    && said.Any(its => ElementOf(part, its) is not null)
                    ? ControlsIn(part).SelectMany(inner => Own(inner, $"{idPrefix}-{next++}")).ToArray()
                    : [id];

            bool Speaks(string id) =>
                ElementOf(child, id) is not { } word || (!Hidden(word) && SaysSomething(word)) || word.ReadByMerge is not null;
        }
        return ids.Count > 0 ? string.Join(" ", ids) : null;

        // Again: inside a heading an inner merge made, which holds a control, what that merge read and hid is read again, so
        // the control says its own among those words.
        void Collect(IComponent node, bool again = false)
        {
            if (node is not RealizedElement element) return;
            if (again && element.ReadByMerge is { } read)
            {
                if (read is not MergeRead.Into) ids.Add(IdOf(element, $"{idPrefix}-{next++}"));
                if (read is MergeRead.Whole) whole.Add(element);
                else foreach (var inner in element.Children) Collect(inner, again: true);
                return;
            }
            if (Hidden(element)) return;
            walked.Add(element);
            if (ReferenceEquals(element, control))
            {
                own = ids.Count;
                return;
            }
            if (IsControl(element)) return;
            // An inner merge made one control of all of this. Unless that control is this merge's too, there is no part to take
            // from it, as Photon's outer merge hears the control alone.
            if (element.MergedIntoAControl && !Contains(element, control)) return;
            if (Attribute(element, "aria-labelledby") is { Length: > 0 } merged)
            {
                // An inner merge's group: its parts are hidden already and become this merge's, and the group
                // is no stop of its own any more, as Photon's outer merge consumes the inner one's stop. A container a part
                // names is none: its ids are on the element's own member, and it is read into as any other (#2856).
                if (FirstControl(element) is null) ids.AddRange(Ids(merged));
                else foreach (var inner in element.Children) Collect(inner, again: true);
                element.RawAttributes?.Remove("aria-labelledby");
                // An inner merge that was a heading is no heading any more: the outer one is the stop.
                if (Attribute(element, "role") == "heading") element.RawAttributes?.Remove("aria-level");
                element.RawAttributes?.Remove("role");
                if (element.Tag is ['h', >= '1' and <= '6']) Set(element, "role", "none");
                return;
            }
            if (heading && IsLinkedText(element))
            {
                // The words of a link inside a text are the text's, as Photon announces the paragraph whole and then its
                // links: the text names the heading and is not hidden, since hiding it would hide the link with it.
                if (SaysSomething(element)) ids.Add(IdOf(element, $"{idPrefix}-{next++}"));
                return;
            }
            if (IsLinkedText(element))
            {
                // The same words beside a control: the runs that link are said among them, and each is still a stop of its
                // own.
                foreach (var run in element.Children.OfType<RealizedElement>())
                {
                    if (ReferenceEquals(run, control) || !IsControl(run)) Collect(run, again);
                    else if (SaysSomething(run)) ids.Add(IdOf(run, $"{idPrefix}-{next++}"));
                }
                return;
            }
            if (!ReadsAsOne(element))
            {
                // A container its author named says its name and is then read into, unless a part inside it names it: then its
                // name is among the words it holds, as Photon announces each.
                var named = NamedByAuthor(element) && !NamedByItsParts(element);
                if (named) ids.Add(IdOf(element, $"{idPrefix}-{next++}"));
                foreach (var inner in element.Children) Collect(inner, again && !element.MergedIntoAControl);
                // One that holds no control is hidden with its words, or a reader would land on it and hear its name again. One
                // that holds a control keeps its role: hiding it would hide the control with it.
                if (Groups(element) && !HoldsStop(element, child)) Hide(element, named ? MergeRead.Named : MergeRead.Into);
                return;
            }
            if (NamedByAuthor(element) && Holds(element, control, namedByAuthor: true))
            {
                // A part named over a control (a logo that is a link) says its name alone, as Photon announces it, and is not
                // hidden, for the same reason.
                ids.Add(IdOf(element, $"{idPrefix}-{next++}"));
                return;
            }
            if (!NamedByAuthor(element) && Holds(element, control))
            {
                foreach (var inner in element.Children) Collect(inner, again && !element.MergedIntoAControl);
                return;
            }
            if (SaysSomething(element)) ids.Add(IdOf(element, $"{idPrefix}-{next++}"));
            // A picture named with spaces gives no name, and a reader would still land on it: Photon's merge consumes it.
            else if (Attribute(element, "aria-label") is not { Length: > 0 }
                && Attribute(element, "alt") is not { Length: > 0 }) return;
            Hide(element);
            whole.Add(element);
        }
    }

    /// <summary>A merge read this element and hides it, since its words are the merged stop's now.</summary>
    private static void Hide(RealizedElement element, MergeRead read = MergeRead.Whole)
    {
        Set(element, "aria-hidden", "true");
        element.ReadByMerge = read;
    }

    /// <summary>The ids of what is said with an element read whole (TS twin: <c>idsSaid</c>): what stands in it, unless its
    /// author named the element that holds it, which then says that name alone, or left it out of the reading.</summary>
    private static void IdsSaid(RealizedElement element, HashSet<string> said)
    {
        if (Attribute(element, "id") is { Length: > 0 } id) said.Add(id);
        if (NamedByAuthor(element)) return;
        foreach (var inner in element.Children.OfType<RealizedElement>())
            if (!Hidden(inner) || inner.ReadByMerge is not null) IdsSaid(inner, said);
    }

    /// <summary>
    /// Whether hiding an element would hide a stop the merge leaves where it is (TS twin: <c>holdsStop</c>): a control in it,
    /// or in what it owns, as a table's row owns the cells that stand in its columns, or a layer over the page.
    /// <paramref name="root"/> is what the merge reads, where what the element owns stands.
    /// </summary>
    private static bool HoldsStop(RealizedElement element, IComponent root) =>
        FirstControl(element) is not null
        || element.Children.OfType<RealizedElement>().Any(inner => OverThePage(inner) || HoldsStop(inner, root))
        || Ids(Attribute(element, "aria-owns") ?? "")
            .Any(id => ElementOf(root, id) is { } owned && FirstControl(owned) is not null);

    private static bool Contains(RealizedElement element, RealizedElement? control) =>
        element.Children.OfType<RealizedElement>().Any(inner => ReferenceEquals(inner, control) || Contains(inner, control));

    /// <summary>The element <paramref name="id"/> names in a lowered tree, or null.</summary>
    internal static RealizedElement? ElementOf(IComponent node, string id)
    {
        if (node is not RealizedElement element) return null;
        if (Attribute(element, "id") == id) return element;
        foreach (var child in element.Children)
            if (ElementOf(child, id) is { } found) return found;
        return null;
    }

    /// <summary>Whether an element is a <see cref="Primitives.Text"/> with a run that links: runs and nothing else, one of them an
    /// <c>a</c>. A <see cref="Primitives.Link"/> is a control of its own, never a run, and it holds what it wraps.</summary>
    private static bool IsLinkedText(RealizedElement element) =>
        element.Children.Count > 0
        && element.Children.All(child => child is RealizedElement { Tag: "span" or "a", Children.Count: 0 })
        && element.Children.Any(child => child is RealizedElement run && IsControl(run));

    /// <summary>Whether an element must be walked into rather than be a part: it holds a control, the merge's
    /// or another, which a hidden part would hide with it, or something a reader already passes over, which a
    /// name read through a hidden part would take in. An element <paramref name="namedByAuthor"/> is read by that
    /// name and never by what it holds, so what it holds hidden cannot reach the name, and only a control inside it
    /// makes it walked into: a part named by its author over a decorative glyph is one part (#1935).</summary>
    private static bool Holds(RealizedElement element, RealizedElement? control, bool namedByAuthor = false)
    {
        foreach (var child in element.Children)
        {
            if (child is not RealizedElement inner) continue;
            if (ReferenceEquals(inner, control) || IsControl(inner) || (!namedByAuthor && Hidden(inner))
                || Holds(inner, control, namedByAuthor))
                return true;
        }
        return false;
    }

    /// <summary>Whether an element is named by its author, an <c>aria-label</c> or an <c>alt</c>, rather than by
    /// what it holds. A name of spaces names nothing, for a browser and on Photon.</summary>
    internal static bool NamedByAuthor(RealizedElement element) =>
        !string.IsNullOrWhiteSpace(Attribute(element, "aria-label")) || !string.IsNullOrWhiteSpace(Attribute(element, "alt"));

    /// <summary>Whether what an element holds names it, a part its <c>aria-labelledby</c> lists, and says something: that
    /// name is over the one its author gave it. A part that is a control alone does not count, since a merge reads no control
    /// but its stop.</summary>
    private static bool NamedByItsParts(RealizedElement element)
    {
        var listed = Ids(element.AriaLabelledBy ?? "");
        return listed.Length > 0 && element.Children.Any(Speaks);

        bool Speaks(IComponent node) => node is RealizedElement inner && !IsControl(inner)
            && ((listed.Contains(Attribute(inner, "id")) && (inner.ReadByMerge is not null || Reads(inner)))
                || inner.Children.Any(Speaks));
    }

    /// <summary>The ids a control says its own name by: its own, unless a merge inside it hid its words, which are then listed
    /// (TS twin: <c>ownWords</c>).</summary>
    private static string[] Own(RealizedElement control, string fresh)
    {
        var id = IdOf(control, fresh);
        return NamedByAuthor(control) ? [id] : Ids(NamingParts.WordsOf(control, id));
    }

    /// <summary>The controls in an element, but for those in what its author named (TS twin: <c>controlsIn</c>).</summary>
    private static IEnumerable<RealizedElement> ControlsIn(RealizedElement element) =>
        IsControl(element) ? [element]
        : Hidden(element) || NamedByAuthor(element) ? []
        : element.Children.OfType<RealizedElement>().SelectMany(ControlsIn);

    /// <summary>Whether a merge finds a word in an element: text, or a name its author gave, of anything but a control (TS
    /// twin: <c>reads</c>).</summary>
    private static bool Reads(RealizedElement element) =>
        !IsControl(element) && (!Hidden(element) || element.ReadByMerge is not null)
        && (!string.IsNullOrWhiteSpace(element.InnerHtml) || NamedByAuthor(element) || IsLinkedText(element)
            || element.Children.OfType<RealizedElement>().Any(Reads));

    /// <summary>Whether a reader stops on an element that is read into: it has a role that groups.</summary>
    private static bool Groups(RealizedElement element) =>
        Attribute(element, "role") is { } role
        && role.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [not ("none" or "presentation"), ..];

    private static string[] Ids(string list) => list.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Whether an element is one part: it holds only text, it is named by a label, it is an image, or
    /// it has a role of its own that does not group what it holds.</summary>
    private static bool ReadsAsOne(RealizedElement element)
    {
        if (Attribute(element, "role") is { } role)
            return !(role.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var first, ..] && ContainerRoles.Contains(first));
        if (NamedByAuthor(element)) return true;
        return element.Tag == "img" || (element.Children.Count == 0 && !string.IsNullOrEmpty(element.InnerHtml));
    }

    /// <summary>Whether a part has a word for a reader: text, or an element named by a label.</summary>
    private static bool SaysSomething(RealizedElement element)
    {
        if (!string.IsNullOrWhiteSpace(element.InnerHtml)) return true;
        if (NamedByAuthor(element)) return true;
        foreach (var child in element.Children)
            if (child is RealizedElement inner && !Hidden(inner) && SaysSomething(inner)) return true;
        return false;
    }

    /// <summary>The first control in reading order, or, when only one <paramref name="heard"/> counts, the first that
    /// is not inside a part its author named: Photon announces such a part whole and never reaches what it holds.</summary>
    private static RealizedElement? FirstControl(IComponent node, bool heard = false)
    {
        if (node is not RealizedElement element || Hidden(element)) return null;
        if (IsControl(element)) return element;
        if (heard && NamedByAuthor(element) && ReadsAsOne(element)) return null;
        foreach (var child in element.Children)
            if (FirstControl(child, heard) is { } found) return found;
        return null;
    }

    /// <summary>An element a person operates: its written role is a control's, or, with none, its tag is
    /// one (<c>button</c>, <c>a</c> with <c>href</c>, a visible <c>input</c>, <c>textarea</c>,
    /// <c>select</c>).</summary>
    internal static bool IsControl(RealizedElement element)
    {
        if (Attribute(element, "role") is { } role)
            return role.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var first, ..] && ControlRoles.Contains(first);
        return element.Tag switch
        {
            "button" or "textarea" or "select" => true,
            "a" => Attribute(element, "href") is not null,
            "input" => Attribute(element, "type") != "hidden",
            _ => false,
        };
    }

    /// <summary>Whether a reader of what holds an element passes over it: it is hidden, or it stands over the page.</summary>
    internal static bool Hidden(RealizedElement element) =>
        Attribute(element, "aria-hidden") == "true" || Attribute(element, "hidden") is not null || OverThePage(element);

    /// <summary>Whether an element is a layer over the page, a panel or its scrim, which nothing around it on the page reads:
    /// a reader meets it apart (TS twin: <c>overThePage</c>).</summary>
    private static bool OverThePage(RealizedElement element) =>
        element.ClassName is { } classes
        && classes.Split(' ').Any(name => name is "eq-overlay" or "eq-anchor-panel" or "eq-anchor-scrim");

    /// <summary>The id an element has, or the one it is given.</summary>
    internal static string IdOf(RealizedElement element, string fresh)
    {
        if (Attribute(element, "id") is { Length: > 0 } id) return id;
        Set(element, "id", fresh);
        return fresh;
    }

    /// <summary>What the element will render for <paramref name="name"/>: the verbatim attribute, which
    /// rendering lays over the typed one, or the typed one.</summary>
    internal static string? Attribute(RealizedElement element, string name)
    {
        if (element.RawAttributes?.TryGetValue(name, out var raw) == true) return raw;
        return name switch
        {
            "id" => element.Id,
            "role" => element.Role,
            "aria-hidden" => element.AriaHidden is { } hidden ? (hidden ? "true" : "false") : null,
            "hidden" => element.Hidden == true ? "true" : null,
            "aria-label" => element.AriaLabel,
            "aria-owns" => element.AriaOwns,
            _ => null,
        };
    }

    private static void Set(RealizedElement element, string name, string value)
    {
        element.RawAttributes ??= new Dictionary<string, string>();
        element.RawAttributes[name] = value;
    }
}
