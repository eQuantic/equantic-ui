namespace eQuantic.UI.Masking;

/// <summary>What a position of a mask is, as <c>MaskedTextProvider</c> classifies it.</summary>
[Flags]
internal enum MaskCharType
{
    /// <summary>An optional edit position: <c>9</c>, <c>#</c>, <c>?</c>, <c>C</c>, <c>a</c>.</summary>
    EditOptional = 0x01,

    /// <summary>A required edit position: <c>0</c>, <c>L</c>, <c>&amp;</c>, <c>A</c>.</summary>
    EditRequired = 0x02,

    /// <summary>A character of what a culture writes for <c>.</c>, <c>,</c>, <c>:</c>, <c>/</c> or <c>$</c>.</summary>
    Separator = 0x04,

    /// <summary>A literal: any other character, and an escaped one.</summary>
    Literal = 0x08,
}
