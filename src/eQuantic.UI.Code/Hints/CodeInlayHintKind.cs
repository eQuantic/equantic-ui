namespace eQuantic.UI.Code;

/// <summary>What a hint inside a line says (#1124), LSP's <c>InlayHintKind</c>.</summary>
public enum CodeInlayHintKind
{
    /// <summary>A type nobody wrote, and anything else said of the text it stands by.</summary>
    Type = 0,

    /// <summary>The name of the parameter the text after it is given to.</summary>
    Parameter = 1,
}
