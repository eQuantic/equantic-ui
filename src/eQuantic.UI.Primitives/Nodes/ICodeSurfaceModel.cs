namespace eQuantic.UI.Primitives;

/// <summary>
/// The editing engine behind a <see cref="CodeSurface"/>, seen from a realizer: the whole of what a
/// host may TELL it and what it may ASK it.
/// <para>
/// A realizer does two things with a code surface and nothing else. It hands over what the platform
/// reported — a key, some text, a composition, a pointer, the clipboard's events, focus — and it
/// paints the one thing that has to blink: the carets, as rectangles in the surface's own
/// coordinates. Everything else a code surface shows — the selection, the active line, the matches —
/// is drawn by the component above it, in the code's own layers, so it is the same on every target
/// and under the text where it belongs. A realizer never turns a column into pixels and never decides
/// what a click means (docs/CODE-EDITOR-PLAN.md, "the shape", §1).
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>EditableText</c> owns the editing protocol,
/// <c>RenderEditable</c> paints what it is told, and <c>TextInputClient</c> is the narrow door the
/// platform talks through. This interface is that door and that paint order in one place, because a
/// realizer here is both the platform bridge and the render object. The engine that implements it
/// (<c>eQuantic.UI.Code</c>) knows nothing about any host; this assembly knows nothing about the
/// engine.
/// </para>
/// </summary>
[NotAService]
public interface ICodeSurfaceModel
{
    /// <summary>Every caret, the primary first, in the surface's own coordinates — what a realizer
    /// paints ON TOP of everything the surface's child drew, and blinks.</summary>
    IReadOnlyList<Rect> Carets { get; }

    /// <summary>
    /// Changes whenever the primary caret should be brought into view — a key moved it, a command
    /// did, find stepped to a match. A realizer that sees a new value scrolls whatever contains the
    /// surface until the caret is inside it; one that sees the same value leaves the scroll alone,
    /// so a reader's own scrolling is never undone by a rebuild.
    /// </summary>
    int RevealVersion { get; }

    /// <summary>
    /// Changes whenever the surface should TAKE the keyboard: the app asked (a file opened, a panel
    /// over the code closed), or the editor's own find bar gave it back. A realizer that sees a new
    /// value gives the surface the keyboard, as a click on it would. It remembers the value per
    /// MODEL, counting one it has never seen from 0: a request made before the surface was first
    /// drawn is honoured when it is, and a surface drawn again somewhere else is not focused again
    /// for a request already honoured.
    /// </summary>
    int FocusVersion { get; }

    /// <summary>
    /// What a screen reader hears the surface hold, and where its caret stands in it (#1333): the field's
    /// value on every target, so a reader hears the field and its text as one thing rather than an empty
    /// field beside lines it draws. A realizer writes it where its platform reads a field's value, and
    /// reads no copy of the drawn text beside it.
    /// </summary>
    TextReading Reading { get; }

    /// <summary>
    /// The whole of what the surface holds, and where its caret stands in it (#2262): <see cref="Reading"/> with nothing
    /// left out, and which spans of it no row draws. A platform whose readers fetch a field's text themselves, as Android's
    /// and Windows' do, is handed this one: a reader there compares where the caret is with where it was, and the lines
    /// around the caret are other lines after every move. Asked only while a reader listens, since it joins a document of
    /// any length. A page hands its field <see cref="Reading"/> alone, so this never crosses to the browser.
    /// </summary>
    [ServerOnly]
    WholeReading ReadWhole();

    /// <summary>
    /// A key the platform reported, by NAME ("ArrowLeft", "Enter", "Tab", "z"). Answers whether the
    /// editor CLAIMED it: false leaves the key to whatever is around the editor — Escape to the
    /// dialog it sits in, Tab to the form once Escape has released it. The
    /// <paramref name="convention"/> says which keyboard tradition the host's users live in, because
    /// the same chord means different things in the two (<see cref="KeyboardConvention"/>).
    /// <paramref name="clipboard"/> is null on a host whose clipboard arrives as events of its own
    /// (a browser's copy, cut and paste): the copy keys are then left unclaimed, for those events.
    /// <paramref name="unmodified"/> is the key with no modifier held, given where a modifier changed the character
    /// <paramref name="key"/> names, as Option does on a Mac (⌥⌘C types "ç"): a chord answers to either, the
    /// character first.
    /// </summary>
    bool HandleKey(string key, KeyModifiers modifiers, KeyboardConvention convention, ITextClipboard? clipboard,
        string? unmodified = null);

    /// <summary>
    /// Text the platform decided the user typed — one character, a dead key's result, an input
    /// method's commit. It arrives as a STRING because what a keystroke produces is the platform's
    /// business: "á" may be one key or three. A composition in flight is replaced by it. Answers
    /// whether the document took it.
    /// </summary>
    bool HandleText(string text);

    /// <summary>
    /// The composition an input method is building, shown in the document as it grows and replaced
    /// by the next one; <c>""</c> cancels it and leaves the document as it was before it began. The
    /// platform commits it through <see cref="HandleText"/>.
    /// </summary>
    bool SetComposition(string text);

    /// <summary>What a copy takes: the selection, or the caret's whole line when nothing is
    /// selected.</summary>
    string CopyText();

    /// <summary>A copy that also removes what it took. Answers the text for the clipboard.</summary>
    string Cut();

    /// <summary>Text from the clipboard, placed the way a paste places it.</summary>
    bool Paste(string text);

    /// <summary>
    /// A pointer over the surface, at <paramref name="position"/> in the surface's own coordinates.
    /// <paramref name="clicks"/> is the platform's click count on a <see cref="PointerPhase.Down"/> —
    /// its double-click interval is a system setting, never the engine's to guess. Answers whether
    /// the model changed.
    /// <para>
    /// <paramref name="modifiers"/> are read as the host's keys are read (⌘ is Command and ⌃ is Control on
    /// a Mac, Ctrl is Command elsewhere), on every phase, and a host that sees them change while the pointer
    /// rests over the surface says <see cref="PointerPhase.Hover"/> again at the same place: the engine
    /// hears no modifier key released, and the link ⌘ shows over a name goes with the key (#1084).
    /// </para>
    /// </summary>
    bool HandlePointer(PointerPhase phase, Point position, KeyModifiers modifiers, int clicks);

    /// <summary>The surface gained or lost the keyboard. Losing it ends a typing run and cancels a
    /// composition; gaining it traps Tab again.</summary>
    void FocusChanged(bool focused);

    /// <summary>
    /// What the pointer looks like resting at <paramref name="position"/>, in the surface's own
    /// coordinates: the engine's answer, as <see cref="ISheetSurfaceModel.CursorAt"/> is the sheet's,
    /// because only it knows what a press there would do (follow a link). What the component draws over
    /// the code takes no pointer on any target, so no drawn box can say it.
    /// </summary>
    PointerCursor CursorAt(Point position);

    /// <summary>
    /// Whether Escape pressed now would be the editor's: <see cref="HandleKey"/> would claim it, because
    /// something of the editor's own closes on it (a completion list, a card, a snippet being walked, a
    /// second caret). A host asks before a binding of Escape around the editor fires, and leaves the key
    /// to the editor when it answers true, so a dialog stays open while the editor has something nearer
    /// the keyboard to close, as Flutter dismisses a route only for an Escape nothing under it took
    /// (#1181). False when Escape would only release the Tab trap: the key is then the dialog's. It
    /// answers without doing anything.
    /// </summary>
    bool ClaimsEscape(KeyboardConvention convention);
}
