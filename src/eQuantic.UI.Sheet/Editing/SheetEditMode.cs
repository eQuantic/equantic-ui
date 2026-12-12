namespace eQuantic.UI.Sheet;

/// <summary>
/// What the arrows do while a cell is being edited, Excel's three modes. An entry begun by typing is in
/// <see cref="Enter"/> mode, where an arrow commits it and moves the active cell, which is how a column
/// is typed down; an entry begun with F2, a double click or a press in the formula bar is in
/// <see cref="Edit"/> mode, where the arrows move the caret through the text. F2 switches between them.
/// An entry a calculator assists is in <see cref="Point"/> mode while an arrow or a press points a
/// reference into it (#989): F2 from there is Edit mode.
/// </summary>
public enum SheetEditMode
{
    /// <summary>An arrow commits the entry and moves the active cell.</summary>
    Enter,

    /// <summary>An arrow moves the entry's caret.</summary>
    Edit,

    /// <summary>An arrow moves the reference being pointed, and rewrites it in the entry.</summary>
    Point,
}
