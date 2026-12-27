namespace eQuantic.UI.Code;

/// <summary>
/// What a <see cref="CodeAction"/> does, which is where it stands in the list: the kinds are listed in this order
/// (#1122). They are LSP's <c>CodeActionKind</c>s, whose dotted names (<c>refactor.extract</c>) an adapter maps.
/// </summary>
public enum CodeActionKind : byte
{
    /// <summary>It fixes a problem.</summary>
    QuickFix = 0,

    /// <summary>It takes code out into something of its own: a method, a variable, a file.</summary>
    Extract = 1,

    /// <summary>It puts something back where it is used.</summary>
    Inline = 2,

    /// <summary>It writes the same thing another way.</summary>
    Rewrite = 3,

    /// <summary>It moves code to another place.</summary>
    Move = 4,

    /// <summary>It puts something around code: a <c>try</c>, a condition.</summary>
    Surround = 5,

    /// <summary>It is about the whole document: its imports in order, every fix at once.</summary>
    Source = 6,

    /// <summary>Anything else.</summary>
    Other = 7,
}
