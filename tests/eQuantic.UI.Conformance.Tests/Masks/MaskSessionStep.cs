using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>One step of a seeded session: the field's state a host hands the formatter, the edit or the command it
/// hands with it, and what the formatter answered (null where a command was not taken).</summary>
public sealed record MaskSessionStep(TextEditingValue Current, TextEdit? Edit, TextCommand? Command, TextEditingValue? Answer);
