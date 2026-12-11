namespace eQuantic.UI.Sheet;

/// <summary>
/// An insert or a delete of whole rows or columns, as a calculator is told of it: along <paramref name="Axis"/>,
/// from <paramref name="At"/>, <paramref name="Delta"/> lines are inserted when it is positive and the
/// <c>-Delta</c> lines from <paramref name="At"/> are deleted when it is negative (#989).
/// </summary>
public readonly record struct SheetShift(SheetAxis Axis, int At, int Delta);
