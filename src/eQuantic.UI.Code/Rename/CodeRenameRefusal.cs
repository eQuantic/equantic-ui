namespace eQuantic.UI.Code;

/// <summary>
/// That the name at <see cref="At"/> was not renamed (#1121), and why, in a provider's own words, or null when none
/// had anything to say. The editor says it in a card at the caret, until the caret moves, the text changes, a key is
/// pressed or the keyboard leaves.
/// </summary>
public sealed record CodeRenameRefusal(CodePosition At, string? Reason);
