using System.Linq;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Text and the editable surfaces. <c>Text</c> is the single largest arm here — the type ramp, the
/// runs, the clamp and the gradient ink all resolve in it — and the two surfaces are the pair whose
/// SSR shape was settled one at a time: <c>SheetSurface</c> first, and <c>CodeSurface</c> once the
/// client could draw again what the server could not measure.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>The class of a field's shell, which <c>ThemeStylesheet</c> makes as tall as its container.</summary>
    private const string FieldShell = "eq-field";

    /// <summary>
    /// Spec B9/B10 primitive: a REAL chrome-less &lt;input&gt; — the browser owns caret/selection/
    /// IME. The type role rides the generated .eq-type-* class; color/reset styles are inline;
    /// outline and ::placeholder mechanics live in the generated stylesheet (.eq-entry). The
    /// composing component owns the container chrome. Handlers attach on the client (lowering/text.ts —
    /// SSR emits no events; hydration wires them). The entry lowers inside a STABLE
    /// .eq-field shell that always carries the hidden description twin (.eq-desc) — presence
    /// flipping with the description would REPLACE the input and drop focus mid-edit.
    /// </summary>
    private HtmlElement LowerTextEntry(TextEntry entry)
    {
        // A multi-line entry IS a textarea — its value is CONTENT, not an attribute, so SSR carries
        // it the way the parser expects; `rows` is the authored line count.
        var multiline = entry.Lines > 1;
        // What it names, else what the boxes above it hand down, as a text's is (#3010). Under a box whose states change
        // the type, it inherits it.
        var look = entry.Under(_content);
        var inherits = _typeInherited && entry.Role is null;
        var type = inherits ? "inherit" : look.Role.ToString().ToLowerInvariant();
        // Drawn by the field around it (#3010): the words stay where assistive technology reads them, and only the
        // browser's drawing of them is hidden.
        var quiet = !entry.DrawsPlaceholder && entry.Placeholder is not null;
        var element = new RealizedElement(multiline ? "textarea" : "input")
        {
            ClassName = quiet ? $"eq-entry eq-type-{type} eq-quiet-placeholder" : $"eq-entry eq-type-{type}",
            Style = new HtmlStyle
            {
                // A field takes the keyboard and the pointer, and says so: `none` inherits, and
                // any row above it may now be transparent.
                PointerEvents = "auto",
                Width = "100%",
                Padding = "0",
                Background = "none",
                Border = "none",
                // The ink handed down, as a text takes it: the box's foreground, else the section's (#3010, #2311).
                Color = "inherit",
                Resize = multiline ? "vertical" : null,
                // Firefox gives a textarea a margin of its own above and below, which made a field of several
                // lines 2px taller than its lines (#2836).
                Margin = multiline ? "0" : null,
            },
            RawAttributes = multiline
                ? new Dictionary<string, string> { ["rows"] = entry.Lines.ToString(System.Globalization.CultureInfo.InvariantCulture) }
                : new Dictionary<string, string>
                {
                    ["type"] = entry.Obscure ? "password" : entry.Kind == TextEntryKind.Phone ? "tel" : "text",
                    ["value"] = entry.Value,
                },
        };
        if (!inherits && look.StyleOverride is { } handed)
        {
            foreach (var (property, value) in TypeDeclarations(handed)) Declare(element.Style!, property, value);
        }
        if (multiline) element.InnerHtml = entry.Value;
        else if (Keyboard(entry.Kind) is { } mode) element.RawAttributes["inputmode"] = mode;
        if (entry.Autofill is { } autofill) element.RawAttributes["autocomplete"] = AutocompleteToken(autofill);
        if (!multiline && entry.Kind != TextEntryKind.Text) WriteNoProse(element.RawAttributes);
        // Inside a Control every entry writes a placeholder, a space where it has none: the rule of the control's
        // populated diffs reads :placeholder-shown, which an entry with no placeholder, or an empty one, never matches
        // (#3010, measured).
        if (entry.Placeholder is { Length: > 0 } placeholder) element.RawAttributes["placeholder"] = placeholder;
        else if (_controlDepth > 0) element.RawAttributes["placeholder"] = " ";
        if (entry.ReadOnly) element.RawAttributes["readonly"] = "";
        // The accessible NAME — a placeholder vanishes under text, so it never substitutes for one.
        if (entry.Label is { Length: > 0 } accessibleName) element.RawAttributes["aria-label"] = accessibleName;
        if (entry.Disabled) element.RawAttributes["disabled"] = "";
        // Typing is the browser's to dispatch: the client twin binds `input` to the change callback of an
        // entry that takes text. Declared here with nothing to run, as every event only the browser
        // dispatches is, so the parity fixture, generated from THIS tree, lists it and fails the day the
        // twin stops wiring it (#1985), the hole the grid's keydown had before #12.
        if (!entry.Disabled && !entry.ReadOnly && entry.OnChanged is not null) element.CustomEvents["input"] = ClientDispatches;
        if (entry.Invalid) element.RawAttributes["aria-invalid"] = "true";

        // The description twin: HIDDEN, and the field's description through aria-describedby, which
        // reads an element it names however hidden. It is no live region and no line of the page:
        // the component that draws the message draws it in a LiveRegion of its own, so the message
        // is announced once and read once (#1332). Present (empty) from the first paint all the
        // same, so the shape never flips and a description that appears changes attributes rather
        // than replacing the input. The id is the content's FNV hash, the atomizer's identity rule —
        // deterministic across SSR and client, no per-render counter.
        var description = new RealizedElement("span")
        {
            ClassName = "eq-desc",
            RawAttributes = new Dictionary<string, string> { ["hidden"] = "" },
        };
        if (entry.Description is { Length: > 0 } caption)
        {
            var descriptionId = $"eq-desc-{StyleAtomizer.Hash(caption)}";
            description.RawAttributes["id"] = descriptionId;
            description.InnerHtml = caption;
            element.RawAttributes["aria-describedby"] = descriptionId;
        }

        var host = new RealizedElement("div") { ClassName = FieldShell };
        host.Children.Add(element);
        host.Children.Add(description);
        return host;
    }

    /// <summary>
    /// The keyboard a phone opens for a single-line entry's <see cref="TextEntry.Kind"/> (<c>inputmode</c>), null for prose.
    /// <c>inputmode</c> and not <c>type</c>, but for the telephone: <c>type="email"</c> and
    /// <c>type="number"</c> refuse the selection API the client calls to place an autofocused entry's caret,
    /// and a number input writes only the invariant decimal point. A signed number asks for the text keyboard,
    /// <c>inputmode="text"</c>: no <c>inputmode</c> opens a pad with a minus on an iPhone (the digits and the
    /// decimal pads have none, and a phone's pad would offer the telephone's autofill), and the text keyboard's
    /// numbers page has the minus on iOS and Android alike. An obscured entry keeps its keyboard. The client twin
    /// writes the same, in the same order (lowering/text.ts).
    /// </summary>
    private static string? Keyboard(TextEntryKind kind) => kind switch
    {
        TextEntryKind.Email => "email",
        TextEntryKind.Phone => "tel",
        TextEntryKind.Url => "url",
        TextEntryKind.Number => "numeric",
        TextEntryKind.Decimal => "decimal",
        TextEntryKind.SignedNumber or TextEntryKind.SignedDecimal => "text",
        _ => null,
    };

    /// <summary>
    /// A value is not prose: no spelling (<c>spellcheck</c>), no capitals (<c>autocapitalize</c>) and no autocorrection
    /// (<c>autocorrect</c>), which Safari applies, and offers words for in its bar, until it reads
    /// <c>off</c>, as iOS's <c>UITextAutocorrectionType.No</c> and Android's no-suggestions flag do on Photon.
    /// </summary>
    private static void WriteNoProse(Dictionary<string, string> attributes)
    {
        attributes["spellcheck"] = "false";
        attributes["autocapitalize"] = "none";
        attributes["autocorrect"] = "off";
    }

    /// <summary>The word of HTML's <c>autocomplete</c> for what a field asks to be filled with (#1762). Every member has
    /// one and there is no default arm, so a member added without its own stops the build.</summary>
#pragma warning disable CS8524 // The UNNAMED value, which only a cast makes. CS8509, a named member with no arm, stays an error.
    private static string AutocompleteToken(Autofill autofill) => autofill switch
    {
        Autofill.None => "off",
        Autofill.Name => "name",
        Autofill.GivenName => "given-name",
        Autofill.FamilyName => "family-name",
        Autofill.Organization => "organization",
        Autofill.JobTitle => "organization-title",
        Autofill.Email => "email",
        Autofill.Phone => "tel",
        Autofill.Url => "url",
        Autofill.Username => "username",
        Autofill.CurrentPassword => "current-password",
        Autofill.NewPassword => "new-password",
        Autofill.OneTimeCode => "one-time-code",
        Autofill.StreetAddress => "street-address",
        Autofill.StreetAddressLine1 => "address-line1",
        Autofill.StreetAddressLine2 => "address-line2",
        Autofill.City => "address-level2",
        Autofill.Region => "address-level1",
        Autofill.PostalCode => "postal-code",
        Autofill.Country => "country-name",
        Autofill.CreditCardName => "cc-name",
        Autofill.CreditCardNumber => "cc-number",
        Autofill.CreditCardExpiration => "cc-exp",
        Autofill.CreditCardSecurityCode => "cc-csc",
        Autofill.Birthday => "bday",
    };
#pragma warning restore CS8524

    /// <summary>
    /// The sheet's SKELETON, server-side. It rendered as an empty span to anything that does not run
    /// scripts — no arm here, so `_ => null` caught it, from the day it shipped (d8be2bd6).
    ///
    /// <para>
    /// <c>user-select: none</c> because a drag on a grid extends the SHEET's selection, and the
    /// browser's native text sweep would paint over the band the component draws.
    /// </para>
    /// </summary>
    /// <summary>What the server declares for an event only the browser dispatches: nothing to run.</summary>
    private static readonly Action ClientDispatches = static () => { };

    private HtmlElement LowerSheetSurface(
        SheetSurface sheet, bool? horizontalAxis)
    {
        // The host writes dir="ltr" on itself below, so everything it holds is read left to right.
        using var reading = ReadAs(TextDirection.LeftToRight);
        // No role of its own (#1081): the table it holds is the grid a reader walks, and the door is the
        // field that takes the sheet's keys, named as the sheet is.
        var sheetFills = Fills(sheet.Child);
        var sheetCap = CapsAt(sheet.Child);
        var element = new RealizedElement("div")
        {
            ClassName = "eq-sheet-surface",
            Style = new HtmlStyle
            {
                // FIT-CONTENT, not nothing: the box the door and the carets are placed in is the sheet's
                // own. A bare block div stretches to the container while the sheet keeps its own size, and
                // the two stop describing the same thing; on Photon `MeasureWrapper` gives the wrapper
                // exactly the child's bounds. The third instance of #239's rule, and the one that needed
                // the width contract below before it could be stated at all (#241).
                Width = sheetFills.Width ? "100%" : "fit-content",
                // The child's cap comes THROUGH: a wrapper that takes the width and drops the
                // maximum is the half-contract that made the Link diverge once already.
                MaxWidth = Size(sheetCap),
                Height = sheetFills.Height ? "100%" : null,
                PointerEvents = "auto",
                // The door and the carets stand at the model's rectangles, in the surface's coordinates.
                Position = Position.Relative,
                Outline = "none",
                UserSelect = "none",
            },
            // The door and the carets stand at the model's physical x: left to right in every language (#1568).
            Dir = "ltr",
        };
        // The pointer, DECLARED here as well as installed by the client twin, as the Navigable's
        // keyboard is. The server dispatches none of them, so these delegates never run, but the lowered
        // tree is what the parity net compares, and a fixture that says "no handler" cannot notice the
        // client losing one.
        element.OnMouseDown = static _ => { };
        // The click is a reader's activation of a cell or a header (#1081), which the client answers as a tap.
        foreach (var pointer in (ReadOnlySpan<string>)["pointerdown", "pointermove", "pointerup", "pointercancel", "click"])
            element.CustomEvents[pointer] = ClientDispatches;
        // The inherited axis travels THROUGH, as it does in the client twin: a Spacer inside a
        // sheet inside a Row needs to know which way the row runs, and `null` makes it lower to
        // nothing on the server while the browser renders it. Found in review.
        var child = Lower(sheet.Child, horizontalAxis, LoweringPath.Child);

        // THE DOOR (TS twin: lowerSheetSurface and openTextDoor): the textarea the keyboard types
        // through, at the model's input bounds, holding the sheet's stop of the Tab order and its name. It comes
        // before the grid, as Photon announces the two: a reader meets the field that says where the sheet is, and
        // takes its keys, before thousands of cells (#1444).
        var at = sheet.Model.InputBounds;
        var door = new Dictionary<string, string>
        {
            ["style"] = $"left:{TokenCss.Px(at.X)};top:{TokenCss.Px(at.Y)};height:{TokenCss.Px(at.Height)};",
            ["tabindex"] = "0",
            ["autocomplete"] = "off",
            ["autocorrect"] = "off",
            ["autocapitalize"] = "off",
            ["spellcheck"] = "false",
            ["aria-multiline"] = "true",
            ["data-eq-focus"] = FocusMark,
        };
        if (sheet.Label is { Length: > 0 } named) door["aria-label"] = named;
        // Its value is what the grid says now (#1333, TS twin: lowerSheetSurface), as Photon gives the field.
        var input = new RealizedElement("textarea")
        {
            ClassName = "eq-code-input",
            RawAttributes = door,
            InnerHtml = sheet.Announcement,
        };
        // The door's text and composition, declared as the pointer is. Its keydown, its clipboard trio and
        // its blur are the client-only handlers of every entry the parity net leaves to the browser. The door is
        // where the keyboard is, so it stands for the node the model holds (#1900), as a Focus's host does for its own.
        foreach (var text in (ReadOnlySpan<string>)["beforeinput", "compositionupdate", "compositionend", "eq-focus"])
            input.CustomEvents[text] = ClientDispatches;
        element.Children.Add(input);
        if (child is not null) element.Children.Add(child);

        // What the grid says each time it changes (TS twin: lowerSheetSurface, #1081): a visually hidden polite status,
        // which a reader speaks wherever its focus is. It is drawn empty: the client writes the words when they change
        // and takes them out once they are said, so a reader who walks the page never finds it (#1444).
        // It stands before the carets, so its element is the same one while an entry opens and closes.
        element.Children.Add(new RealizedElement("div")
        {
            ClassName = "eq-announcement",
            RawAttributes = new Dictionary<string, string>
            {
                ["role"] = "status",
                ["aria-live"] = "polite",
                ["aria-atomic"] = "true",
            },
        });

        // The entry's carets, in the cell text's ink, hidden by the generated sheet until the surface
        // holds the keyboard; a server never draws a cell being edited, so there are none in practice.
        var ink = TokenCss.Value(sheet.CaretColor ?? _section.TextPrimary);
        foreach (var caret in sheet.Model.Carets)
            element.Children.Add(CaretMark(caret, ink));

        // What the surface OFFERS and EXPLAINS while a formula is typed (TS twin: lowerSheetSurface, #989), lowered as
        // the code surface lowers its own; a server never draws a cell being edited, so there are none in practice.
        LowerOffers(element, door, sheet.Options, sheet.OptionsOrigin, sheet.HighlightedOption, sheet.Notes);
        return element;
    }

    /// <summary>A caret the model answers, as an absolutely placed rectangle in the surface's coordinates —
    /// the one mark a surface paints of its own (TS twin: <c>mark</c>).</summary>
    private static RealizedElement CaretMark(Rect caret, string ink) =>
        new("div")
        {
            ClassName = "eq-code-caret",
            RawAttributes = new Dictionary<string, string>
            {
                ["style"] = $"position:absolute;left:{TokenCss.Px(caret.X)};top:{TokenCss.Px(caret.Y)};"
                    + $"width:{TokenCss.Px(caret.Width)};height:{TokenCss.Px(caret.Height)};"
                    + $"background-color:{ink};pointer-events:none;",
            },
        };

    /// <summary>
    /// An editable code surface, as the client builds it (lowering/code-surface.ts, <c>lowerCodeSurface</c>):
    /// the surface, its child in a stacking context of its own, the carets the MODEL answers, and
    /// the input the keyboard types through, at the primary caret. A caret written here is never
    /// seen early: the generated sheet hides it until the surface holds the keyboard
    /// (<c>:focus-within</c>).
    /// <para>
    /// Its geometry is built on widths this side cannot measure, because the component that owns
    /// the model measured its code through the context, and <see cref="FontlessMeasurer"/> answered
    /// 0. That component is marked, and the client draws its subtree again at hydration: what this
    /// arm is for is the CODE, in the server's HTML for a crawler and for a reader without
    /// JavaScript, where there was a hole.
    /// </para>
    /// <para>
    /// The pointer and the input's text and composition are DECLARED here, as the sheet's are, though the
    /// server dispatches none of them: the lowered tree is what the parity net compares, and a surface that
    /// said "no handler" could not notice the client losing one. The input's keydown, its clipboard trio and
    /// its blur are the client-only handlers of every entry the net leaves to the browser. The input stands for the
    /// node the model holds (#1900), as a <see cref="Focus"/>'s host stands for its own.
    /// </para>
    /// </summary>
    private HtmlElement LowerCodeSurface(CodeSurface surface)
    {
        // The host writes dir="ltr" on itself below, so everything it holds is read left to right.
        using var reading = ReadAs(TextDirection.LeftToRight);
        var element = new RealizedElement("div")
        {
            ClassName = "eq-code-surface",
            Style = new HtmlStyle
            {
                PointerEvents = "auto",
                Position = Position.Relative,
                Outline = "none",
                // Token runs carry REAL spaces between words, which HTML would collapse.
                WhiteSpace = "pre",
                // A drag extends the MODEL's selection; the browser's own sweep would paint a
                // second one over the band the component draws.
                UserSelect = "none",
                Cursor = "text",
            },
            // Code reads left to right in every language, and its carets and its door stand at physical x (#1568).
            Dir = "ltr",
        };

        element.OnMouseDown = static _ => { };
        foreach (var pointer in (ReadOnlySpan<string>)["pointerdown", "pointermove", "pointerleave", "pointerup"])
            element.CustomEvents[pointer] = ClientDispatches;

        // The child lowers with no inherited axis, as the client lowers it, and keeps its layers
        // (the code's mark layer among them) in a stacking context of its own, so a layer it raised
        // stays under the caret written after it.
        // Its text is the door's value (#1333, TS twin: lowerCodeSurface), so what it draws is out of the
        // reading order: a reader heard an empty field and then the code as lines of their own.
        if (Lower(surface.Child, null, LoweringPath.Child) is { } child)
        {
            if (child is RealizedElement realized)
            {
                realized.Style ??= new HtmlStyle();
                realized.Style.Isolation = "isolate";
                realized.AriaHidden = true;
                // What a reader is told is not there takes no Tab stop either (#2434): a fold's placeholder or a line's
                // number drawn in the code stays a target for a pointer, and the keyboard reaches what they reveal
                // through the door, as the caret opens a fold it moves into. TS twin: untabbable.
                Focusables.Untabbable(realized);
            }
            element.Children.Add(child);
        }

        var ink = TokenCss.Value(surface.CaretColor ?? _section.TextPrimary);
        var carets = surface.Model.Carets;
        foreach (var caret in carets)
            element.Children.Add(CaretMark(caret, ink));

        // THE INPUT, at the primary caret, so an input method's window opens where the text lands.
        var input = new Dictionary<string, string>
        {
            ["style"] = carets.Count > 0
                ? $"left:{TokenCss.Px(carets[0].X)};top:{TokenCss.Px(carets[0].Y)};height:{TokenCss.Px(carets[0].Height)};"
                : "left:0;top:0;",
            ["autocomplete"] = "off",
            ["autocorrect"] = "off",
            ["autocapitalize"] = "off",
            ["spellcheck"] = "false",
            ["aria-multiline"] = "true",
            ["data-eq-focus"] = FocusMark,
        };
        if (surface.Label is { Length: > 0 } label) input["aria-label"] = label;

        // The door holds what a reader hears the surface hold (#1333): the field and its text are one thing.
        // The runtime keeps the value and the selection in step with the model after each render.
        var door = new RealizedElement("textarea")
        {
            ClassName = "eq-code-input",
            RawAttributes = input,
            InnerHtml = surface.Model.Reading.Text,
        };
        foreach (var text in (ReadOnlySpan<string>)["beforeinput", "compositionupdate", "compositionend", "eq-focus"])
            door.CustomEvents[text] = ClientDispatches;
        element.Children.Add(door);
        // Invalid, and why (#1078, TS twin: lowerCodeSurface): a state, and the description a text entry's
        // twin gives (LowerTextEntry), hidden, named by the door's aria-describedby and present from the first
        // paint, so a description that appears changes attributes rather than the surface's shape. The
        // component that shows the words announces them itself.
        if (surface.Invalid) input["aria-invalid"] = "true";
        var description = new RealizedElement("span")
        {
            ClassName = "eq-desc",
            RawAttributes = new Dictionary<string, string> { ["hidden"] = "" },
        };
        if (surface.Description is { Length: > 0 } words)
        {
            var descriptionId = $"eq-desc-{StyleAtomizer.Hash(words)}";
            description.RawAttributes["id"] = descriptionId;
            description.InnerHtml = words;
            input["aria-describedby"] = descriptionId;
        }
        element.Children.Add(description);
        // What the surface EXPLAINS and OFFERS (TS twin: lowerCodeSurface): its notes over the code and the caret,
        // and its completion list as the door's listbox, lowered as the sheet surface lowers its own.
        LowerOffers(element, input, surface.Options, surface.OptionsOrigin, surface.HighlightedOption, surface.Notes);
        return element;
    }

    /// <summary>
    /// What a surface offers and explains over what it draws (TS twin: <c>lowerOffers</c>, lowering/offers.ts), written
    /// into <paramref name="surface"/> after its door, whose attributes are <paramref name="door"/>: the code surface's
    /// over its code, and the sheet surface's over its grid while a formula is typed (#989). Each note stands at its
    /// start and top in the surface's coordinates; a card shows as a pointer rests or a key asks, so a page rarely
    /// carries one from the server, and it is written when it does. Its prose wraps: a code surface's <c>pre</c> is for
    /// the code's token runs. The list stands at its origin as the door's listbox: its rows are options, numbered as
    /// <c>LowerAnchored</c> numbers a listbox's rows, and the door names the list and points at the one the keyboard is
    /// on. An open list never comes from the server in practice (it opens as someone types), so its id hashes its text,
    /// as LowerAnchored's does, and need not match the client's spelling. No aria-expanded: ARIA allows it on a
    /// combobox and not on the textbox a textarea is, and the list it controls and the option it points at already say
    /// that one is showing.
    /// </summary>
    private void LowerOffers(RealizedElement surface, Dictionary<string, string> door, VisualNode? options,
        Point origin, int highlighted, IReadOnlyList<Positioned> notes)
    {
        for (var at = 0; at < notes.Count; at++)
        {
            var note = notes[at];
            if (Lower(note.Child, null, LoweringPath.Note(at)) is not { } explained) continue;
            var wrapper = new RealizedElement("div")
            {
                ClassName = "eq-code-note",
                RawAttributes = new Dictionary<string, string>
                {
                    ["style"] = $"position:absolute;left:{TokenCss.Px(note.Start ?? 0)};top:{TokenCss.Px(note.Top ?? 0)};"
                        + "white-space:normal;",
                },
            };
            wrapper.Children.Add(explained);
            surface.Children.Add(wrapper);
        }
        if (options is null || Lower(options, null, LoweringPath.Second) is not { } offered) return;
        var listId = $"eq-options-{StyleAtomizer.Hash(TextContentOf(options))}";
        var list = new RealizedElement("div")
        {
            Id = listId,
            Role = "listbox",
            RawAttributes = new Dictionary<string, string>
            {
                ["style"] = $"position:absolute;left:{TokenCss.Px(origin.X)};top:{TokenCss.Px(origin.Y)};white-space:normal;",
            },
        };
        // A textbox does not name the list it controls, as a combobox would, so the list is named after its field (TS
        // twin).
        if (door.TryGetValue("aria-label", out var name) && name.Length > 0) list.AriaLabel = name;
        list.Children.Add(offered);
        var next = 0;
        NumberItemRows(list, listId, ref next);
        door["aria-autocomplete"] = "list";
        door["aria-controls"] = listId;
        if (highlighted >= 0) door["aria-activedescendant"] = $"{listId}-{highlighted}";
        surface.Children.Add(list);
    }

    private HtmlElement LowerText(Text text)
    {
        // What it names, else what the boxes above it state (#1577): it is lowered with the role, the
        // style, the line limit and the alignment it resolved, as if it had named them.
        var look = text.Under(_content);
        // The face can come from the NODE (this text is code) or from the STYLE (this ROLE is
        // code) — the native side merges the two into the style, and so does this.
        // Only what the NODE said, like the face beside it: a mono ROLE rides its `.eq-type-*`
        // class (TokenCss), which the app theme's stylesheet writes once: the client's lowering
        // reads no type scale through its context, so anything SSR emits inline from it is dropped
        // on the first client re-render.
        var mono = text.Mono || look.StyleOverride?.Mono == true;
        // The slant reads the same two places for the same reason: a role may BE italic (a
        // theme's caption), and a node may slant a paragraph of an upright role.
        var italic = text.Italic || look.StyleOverride?.Italic == true;
        // Only what the NODE named. A ROLE's face rides its `.eq-type-*` class instead (TokenCss),
        // because the client's lowering reads no type scale through its context and an inline role
        // face would be dropped on the first client re-render — SSR showing the brand and hydration
        // showing the system font is the hydration mismatch, not a cosmetic difference. The faces of
        // a section's theme reach this text through the scope its Theme writes (#2300), from the
        // theme the Theme node carries, which the client lowers too; nothing of them is written here.
        var face = FaceName.Usable(look.StyleOverride?.Family?.Name);
        // A family that ships files is declared in the head of the page the server renders (#1056), as
        // Photon registers it the first time text asks: the server leaves out what the theme declares.
        if (face is not null && look.StyleOverride?.Family is { Files.Count: > 0 } shipped) _channels?.Faces.Add(shipped);
        // The OUTLINE, not the type scale: `h1`–`h6` when the author placed this text in the
        // document's structure, and a span when they did not. The heading's own UA margin and
        // size are cancelled in the token sheet (`.eq-type-*` owns the size), so choosing a level
        // moves nothing on screen — which is the point, since the level is a semantic decision and
        // a designer must not have to pay for it in layout.
        // Under a box whose states change the type, a text that states none inherits it, so the state reaches it (#3010).
        var inherits = _typeInherited && text.Role is null && text.StyleOverride is null;
        var element = new RealizedElement(text.HeadingLevel > 0 ? $"h{text.HeadingLevel}" : "span")
        {
            ClassName = inherits ? "eq-type-inherit" : $"eq-type-{look.Role.ToString().ToLowerInvariant()}",
            // No runs is no rich text, as `PlainContent`, an email and Photon read it: the words are its Content's.
            InnerHtml = text.Spans is { Count: > 0 } ? null : text.Content,
            Style = new HtmlStyle
            {
                // A BLOCK, wherever it sits: a Text is never inline in the vocabulary (inline runs
                // live in Spans). As an inline span inside a block parent (a Box, a Flexible, a
                // Link, a Pressable) it sat on the parent's line box, whose strut is the body font
                // at line-height normal, so a 10/15 label in a padded pill measured 26.5px where its
                // parts add up to 21 (#495). A flex or grid item is a block either way. As a block
                // it takes the width its parent gives, as Flutter's Text does under a tight width:
                // its alignment and its gradient read across that width. The multi-line clamp
                // below replaces it with the box the clamp needs.
                Display = Display.Block,
                // A text with no colour of its own writes none and inherits the foreground of the box
                // above it, or the document's TextPrimary, as an icon already did (#614).
                Color = text.Color is { } own ? TokenCss.Value(own) : null,
                // Line alignment inside the paragraph: wrapped lines of a centered headline must
                // center too — container alignment only places the block.
                TextAlign = look.Align switch
                {
                    TextAlignment.Center => TextAlign.Center,
                    TextAlignment.End => TextAlign.End,
                    _ => null,
                },
                // Authored \n is a HARD break (the designed headline's line turns) — pre-line
                // keeps normal wrapping between them.
                // Mono text is CODE (indentation survives); plain text only keeps its newlines.
                // PlainContent, not Content: a paragraph built from RUNS has an empty Content, so
                // reading the field instead of what the node says lost the break entirely — the
                // headline ran on in one line and nothing said why.
                WhiteSpace = mono ? "pre-wrap"
                    : text.PlainContent.Contains('\n') ? "pre-line" : null,
                FontFamily = face is { Length: > 0 } named ? TokenCss.Face(named, mono)
                    : mono ? TokenCss.MonoStack : null,
                FontVariantNumeric = text.Tabular ? "tabular-nums" : null,
                FontStyle = italic ? "italic" : null,
                // Spec S6: recolors glide (the design's transition-colors on nav labels/links).
                Transition = text.Transition is { } transition ? TokenCss.Transition(transition) : null,
            },
        };

        // RICH runs: each run flows inline with its own color/mono face; wrapping stays
        // paragraph-level because the children are inline spans.
        if (text.Spans is { Count: > 0 } spans)
        {
            foreach (var run in spans)
            {
                // An <a> when the run links, a <span> otherwise. Both are inline, so the paragraph
                // still wraps between WORDS — which is the whole reason a link has to live in a run
                // rather than in a Row of Texts.
                var runElement = new RealizedElement(run.Destination is { Length: > 0 } ? "a" : "span")
                {
                    InnerHtml = run.Content,
                    Style = new HtmlStyle
                    {
                        Color = run.Color is { } runColor ? TokenCss.Value(runColor) : null,
                        FontFamily = run.Mono ? TokenCss.MonoStack : null,
                        FontWeight = run.Weight is { } runWeight ? ((int)runWeight).ToString() : null,
                        FontStyle = run.Italic ? "italic" : null,
                        // SIZE only — no line-height. A run keeps the paragraph's line box, which
                        // is what makes it a run rather than a line of its own. The size grows as the
                        // paragraph around it grows (EffectiveTypeStyle.Resolve(run, …) on Photon), so it is
                        // the paragraph's style at the run's size, written as that style is.
                        FontSize = run.StyleOverride is { } runStyle
                            ? TokenCss.FontSize((look.StyleOverride ?? _context.Theme.Type(look.Role)).WithSize(runStyle.Size))
                            : null,
                    },
                };
                if (run.Destination is { Length: > 0 } written)
                {
                    // A run that links is a link: the language rides its href and an app-internal one
                    // warms on hover, as a Link's does. It took the destination as written, so on
                    // /pt-BR/login a run to /terms led to the English page (#505).
                    // One whose scheme an href never carries is no href, and the run stays a run (#1286).
                    if (RenderChannels.Resolve(written, _channels?.LinkPolicy) is { } destination)
                    {
                        runElement.RawAttributes = new Dictionary<string, string> { ["href"] = destination };
                        // The property is inherited, and a row or a column that paints nothing takes no pointer (#2825).
                        runElement.Style.PointerEvents = "auto";
                        if (WarmsOnHover(destination)) runElement.RawAttributes["data-prefetch"] = "";
                    }
                }
                element.Children.Add(runElement);
            }
        }

        // Gradient text: the background is painted through the glyphs. `color` stays as the
        // FALLBACK (a browser without background-clip:text renders readable solid text rather than
        // an invisible headline), and the fill-color override is what makes the clip visible.
        if (text.Gradient is { } gradient)
        {
            new BackgroundLayers(gradient, _section, bordered: false).WriteInto(element.Style!);
            element.Style!.BackgroundClip = "text";
            element.Style.WebkitTextFillColor = "transparent";
        }

        // Single line → shaping-style ellipsis (spec A8).
        if (look.MaxLines == 1)
        {
            // A line keeps its spaces, as Photon (which draws literal glyph runs) and Flutter's Text
            // keep them: nowrap COLLAPSES runs of spaces, and every indented line of the playground's
            // editor started at column zero, and a cell's entry `  a` drew where its measured caret did
            // not stand (#983). `pre` refuses to wrap exactly like nowrap, so the ellipsis contract is
            // untouched. A line break in a single line still folds into it, as nowrap folds it, where
            // `pre` would break there; mono, code, keeps `pre` throughout.
            element.Style!.WhiteSpace = mono || !text.PlainContent.Contains('\n') ? "pre" : "nowrap";
            element.Style.Overflow = "hidden";
            element.Style.TextOverflow = "ellipsis";
            // The other two need the BLOCK every Text is: `overflow` and `text-overflow` are inert
            // on a non-replaced inline box, so a squeezed single-line Text painted its full width
            // out of its parent instead of ellipsising inside it, and inline-block would size to
            // its content and spill again.
        }
        // MULTI-LINE clamp: the paragraph occupies exactly N lines and ends in an ellipsis — what
        // keeps a grid of cards on one baseline when the copy is not the site's to control (a
        // registry description, a user's bio). CSS line-clamp; Photon fence: the shaper truncates
        // at the line the box allows.
        else if (look.MaxLines > 1)
        {
            element.Style!.Display = Display.WebkitBox;
            element.Style.WebkitBoxOrient = "vertical";
            element.Style.WebkitLineClamp = look.MaxLines.ToString();
            element.Style.Overflow = "hidden";
        }

        // System table override (e.g. Button labels) — inline styles beat the role class.
        if (!inherits && look.StyleOverride is { } style)
        {
            // A size that follows the window is a `clamp()` and its line box a ratio (#652).
            element.Style!.FontSize = TokenCss.FontSize(style);
            element.Style.LineHeight = TokenCss.LineHeight(style);
            element.Style.FontWeight = ((int)style.Weight).ToString();
            element.Style.LetterSpacing = TokenCss.LetterSpacing(style);
        }

        // Drawn and never read, unless a run of it links somewhere: a link hidden from a reader that a
        // keyboard still reaches is a trap. Photon's SemanticsVisitor.HiddenFromReaders reads the same.
        if (text.ExcludeFromSemantics && !(text.Spans?.Any(run => run.Destination is { Length: > 0 }) ?? false))
        {
            element.RawAttributes ??= new Dictionary<string, string>();
            element.RawAttributes["aria-hidden"] = "true";
        }

        return element;
    }
}
