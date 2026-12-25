namespace eQuantic.UI.Native.Components;

/// <summary>An edit of a field's text, as a platform tells its readers one (#2180): where it starts and how much went and
/// came, from which a reader speaks the characters typed or deleted.</summary>
/// <param name="Before">The text before the edit, the part of it the platform is handed (<see cref="FieldPart"/>).</param>
/// <param name="From">Where the edit starts, in UTF-16 code units of the text before and of the text after.</param>
/// <param name="Removed">How many code units went.</param>
/// <param name="Added">How many came.</param>
public readonly record struct FieldEdit(string Before, int From, int Removed, int Added);
