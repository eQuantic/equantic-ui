namespace eQuantic.UI.Code;

/// <summary>What the text of a string stops at (<see cref="CodeStringStop"/>).</summary>
public enum CodeStringStopKind
{
    /// <summary>What closes the string.</summary>
    Closes = 0,

    /// <summary>What opens an expression in it: <c>${</c>.</summary>
    Opens = 1,

    /// <summary>A name in it, whole, and the string goes on after it: <c>$name</c>.</summary>
    Names = 2,
}
