namespace eQuantic.UI.Code;

/// <summary>What became of a question.</summary>
internal enum CodeReplyKind : byte
{
    /// <summary>It was answered, with nothing when there was nothing to say.</summary>
    Answered = 0,
    /// <summary>The server does not have the text the question told its own from.</summary>
    Lost = 1,
    /// <summary>The name is not served, or not to who asked.</summary>
    Refused = 2,
    /// <summary>The text is longer than the server takes.</summary>
    TooLong = 3,
    /// <summary>The server had no room for the question.</summary>
    Busy = 4,
}
