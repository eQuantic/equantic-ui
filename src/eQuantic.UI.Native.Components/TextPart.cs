namespace eQuantic.UI.Native.Components;

/// <summary>What a finger on the text of a field moves (<see cref="TextTouch"/>).</summary>
internal enum TextPart
{
    /// <summary>The words between the one a hold took and the one under the finger.</summary>
    Words,

    /// <summary>The caret.</summary>
    Caret,

    /// <summary>The start of the selection.</summary>
    Start,

    /// <summary>The end of the selection.</summary>
    End,
}
