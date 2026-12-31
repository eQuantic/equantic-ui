namespace eQuantic.UI.Native.Components;

/// <summary>What can be done with the text of the field being edited, by the chords of a keyboard and from a phone's menu alike
/// (<see cref="PhotonHost.RunTextCommand"/>, #3432).</summary>
[Flags]
public enum TextCommands
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The selection goes to the clipboard and out of the field.</summary>
    Cut = 1,

    /// <summary>The selection goes to the clipboard and stays.</summary>
    Copy = 2,

    /// <summary>What the clipboard holds is typed where the caret is, over the selection.</summary>
    Paste = 4,

    /// <summary>The whole text is selected.</summary>
    SelectAll = 8,
}
