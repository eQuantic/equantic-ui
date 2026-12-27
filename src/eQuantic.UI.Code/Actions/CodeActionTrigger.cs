namespace eQuantic.UI.Code;

/// <summary>Why an <see cref="ICodeActionProvider"/> is asked, LSP's <c>CodeActionTriggerKind</c> (#1122): a server may
/// answer less when nobody pressed a key.</summary>
public enum CodeActionTrigger : byte
{
    /// <summary>The person asked, with ⌘. or from a menu.</summary>
    Invoked = 0,

    /// <summary>The caret rested, or the text or its problems changed.</summary>
    Automatic = 1,
}
