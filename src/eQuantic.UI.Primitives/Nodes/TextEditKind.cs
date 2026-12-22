namespace eQuantic.UI.Primitives;

/// <summary>
/// How a <see cref="TextEdit"/> was made, which a formatter may answer differently for the same range: a typed
/// character and a pasted one differ when one is refused, and a deletion that removes nothing moves the caret the way
/// it went (#1966). Append-only, as every vocabulary enum is.
/// </summary>
public enum TextEditKind : byte
{
    /// <summary>Typed: a key, or the text a composition committed.</summary>
    Typed = 0,

    /// <summary>Put there whole: a paste, a drop, a replacement a spell checker offered.</summary>
    Pasted = 1,

    /// <summary>Deleted toward the start: Backspace, and its word and line forms.</summary>
    DeletedBackward = 2,

    /// <summary>Deleted toward the end: Delete, a cut, and their word and line forms.</summary>
    DeletedForward = 3,
}
