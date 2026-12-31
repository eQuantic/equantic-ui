namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a <see cref="Primitives.TextEntry"/>'s position keeps: the text the field shows, and the node
/// it last took a value from. Read and written through <see cref="FieldText"/>, never directly, so
/// every reader of a field asks the same question the same way.
/// <para>
/// A field of several lines scrolls inside its height, so where it stands is a scroll like any other view's
/// (<see cref="ScrollState"/>): a wheel, a finger and a glide move it through the host's <see cref="ScrollClock"/>.
/// </para>
/// </summary>
internal sealed class FieldTextState : ScrollState
{
    /// <summary>What the field shows: what was typed, or the value the page last built it with.</summary>
    public string Text = "";

    /// <summary>The node the field last took its text from. Another one means the page built the field
    /// again, and the field shows what that one holds.</summary>
    public Primitives.TextEntry? From;

    /// <summary>The lines a field of several was last drawn on, or null before the first frame that drew it
    /// (<see cref="FieldLines"/>).</summary>
    public FieldLines? Lines;

    /// <summary>How far a field of one line has slid its text left to show the caret (<see cref="FieldText.SlidOf"/>). Its own
    /// and not <see cref="ScrollState.Offset"/>: a field that grows to several lines scrolls down, from its top.</summary>
    public float Slid;
}
