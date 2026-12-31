namespace eQuantic.UI.Primitives;

/// <summary>
/// The colours a theme's own palette gives a code token, <see cref="IAppTheme.Code"/>'s default, out of the interface so
/// that a theme that colours one kind on its own takes the rest from here: C# lets no implementation call the default it
/// replaces.
/// </summary>
internal static class CodeInk
{
    internal static ColorToken Of(IAppTheme theme, CodeTokenKind kind) => kind switch
    {
        CodeTokenKind.Keyword => theme.Colors(Variant.Primary).Base,
        CodeTokenKind.Type => theme.Colors(Variant.Info).Base,
        CodeTokenKind.String => theme.Colors(Variant.Success).Base,
        CodeTokenKind.Number => theme.Colors(Variant.Warning).Base,
        CodeTokenKind.Comment => theme.TextMuted,
        CodeTokenKind.Function => theme.Colors(Variant.Tertiary).Base,
        CodeTokenKind.Attribute => theme.Colors(Variant.Warning).OnSubtle,
        CodeTokenKind.Property => theme.Colors(Variant.Info).OnSubtle,
        CodeTokenKind.Constant => theme.Colors(Variant.Destructive).Base,
        CodeTokenKind.Parameter => theme.Colors(Variant.Primary).OnSubtle,
        // The three keep their hues whatever colour a theme is built from, and no function's name is in one of them.
        CodeTokenKind.BracketFirst => theme.Colors(Variant.Warning).Base,
        CodeTokenKind.BracketSecond => theme.Colors(Variant.Info).Base,
        CodeTokenKind.BracketThird => theme.Colors(Variant.Success).Base,
        CodeTokenKind.BracketUnpaired => theme.Colors(Variant.Destructive).Base,
        // Strong and emphasised text is the text's own colour, and stands out by how it is drawn.
        CodeTokenKind.Heading => theme.Colors(Variant.Primary).Base,
        CodeTokenKind.Operator => theme.TextSecondary,
        CodeTokenKind.Punctuation => theme.TextSecondary,
        _ => theme.TextPrimary,
    };
}
