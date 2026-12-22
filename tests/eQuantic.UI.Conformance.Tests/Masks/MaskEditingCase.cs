namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// A case of the corpus's second layer: <c>MaskedTextBox</c>'s editing of a mask in a culture, one step after another
/// on the same field.
/// </summary>
public sealed record MaskEditingCase(string Name, string Mask, string Culture, MaskEditStep[] Steps);
