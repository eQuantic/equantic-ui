namespace eQuantic.UI.Code;

/// <summary>A text an editor asked about, and the number it was asked by.</summary>
internal sealed class ServedText(int revision, CodeDocument document)
{
    internal int Revision { get; } = revision;

    internal CodeDocument Document { get; } = document;
}
