namespace eQuantic.UI.Primitives;

/// <summary>
/// A command a host routes to a text entry's formatter, from its own keys, menus and gestures: none changes the text
/// by itself, so it is not a <see cref="TextEdit"/> (#1966). Append-only, as every vocabulary enum is.
/// </summary>
public enum TextCommand : byte
{
    /// <summary>Take back the last step.</summary>
    Undo = 0,

    /// <summary>Make again the step undo took back.</summary>
    Redo = 1,

    /// <summary>Switch between inserting what is typed and typing over what follows the caret.</summary>
    ToggleOverwrite = 2,
}
