namespace eQuantic.UI.Code;

/// <summary>
/// One parameter of a signature: its label as it stands in the signature's label, which is where the panel
/// marks it while it is the argument the caret is on (<see cref="CodeSignature.ParameterStart"/>). LSP's
/// <c>ParameterInformation</c>, whose label may also be offsets: an adapter gives the text they cover, and the
/// first of them as its <see cref="Start"/>.
/// </summary>
public sealed record CodeSignatureParameter(string Label)
{
    /// <summary>What the parameter is for, shown under the signature while it is the argument the caret
    /// is on.</summary>
    public string? Documentation { get; init; }

    /// <summary>Where <see cref="Label"/> starts in the signature's label, from a provider that knows. Without
    /// it the label is searched for, which cannot tell a parameter from the same words before the
    /// parameters, such as an element of the tuple a method returns.</summary>
    public int? Start { get; init; }
}
