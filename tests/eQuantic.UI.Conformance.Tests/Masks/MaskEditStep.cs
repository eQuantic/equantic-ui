namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// One step of an editing case: what <c>MaskedTextBox</c> is asked (<c>type</c>, <c>overtype</c>, <c>back</c>,
/// <c>delete</c>, <c>paste</c> or <c>setText</c>), the selection it is asked with, and the text it is handed.
/// </summary>
public sealed record MaskEditStep(string Operation, int SelectionStart, int SelectionLength, string? Text = null);
