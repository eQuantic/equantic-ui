namespace eQuantic.UI.Native.Components;

/// <summary>What a reader is told of one field after a frame (<see cref="FieldReading.Told"/>).</summary>
/// <param name="Index">Where the field's node stands in the frame's semantics.</param>
/// <param name="Change">What its text and caret did.</param>
public readonly record struct FieldTold(int Index, FieldChange Change);
