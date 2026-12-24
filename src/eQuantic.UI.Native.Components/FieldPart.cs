namespace eQuantic.UI.Native.Components;

/// <summary>The part of a field's text a platform is handed when the whole is longer than it takes (#2262).</summary>
/// <param name="Text">The part's text.</param>
/// <param name="Start">Where the part starts in the whole text, in UTF-16 code units: what an offset in the whole loses to
/// count in the part.</param>
public readonly record struct FieldPart(string Text, int Start);
