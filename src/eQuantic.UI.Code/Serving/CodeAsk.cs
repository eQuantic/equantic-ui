namespace eQuantic.UI.Code;

/// <summary>What a page's editor asks its server.</summary>
internal enum CodeAsk : byte
{
    /// <summary>What the object served answers, and nothing about a text.</summary>
    Opening = 0,
    Completion = 1,
    /// <summary>What an entry of a list left out.</summary>
    Entry = 2,
    Hover = 3,
    Signature = 4,
    Definitions = 5,
    References = 6,
    Symbols = 7,
    Folds = 8,
}
