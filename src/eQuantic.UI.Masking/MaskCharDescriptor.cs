namespace eQuantic.UI.Masking;

/// <summary>
/// One position of a parsed mask, as <c>MaskedTextProvider</c>'s <c>CharDescriptor</c> keeps it: where in the mask it
/// came from, what it is, the case it converts to, and whether an edit position holds a character. The characters a
/// separator writes share one descriptor, as they do in .NET.
/// </summary>
internal sealed class MaskCharDescriptor(int maskPosition, MaskCharType charType)
{
    public int MaskPosition { get; } = maskPosition;
    public MaskCharType CharType { get; } = charType;
    public MaskCaseConversion CaseConversion { get; set; }
    public bool IsAssigned { get; set; }

    public bool IsEditPosition => CharType == MaskCharType.EditRequired || CharType == MaskCharType.EditOptional;
    public bool IsLiteralPosition => CharType == MaskCharType.Literal || CharType == MaskCharType.Separator;
}
