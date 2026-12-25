namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The operators between two operands (#989), and the sign a unary one carries (<see cref="Add"/> and
/// <see cref="Subtract"/>). Their precedence is the parser's, read through a <c>switch</c> over this enum.</summary>
internal enum FormulaOperator
{
    Add,
    Subtract,
    Multiply,
    Divide,
    Power,
    Concat,
    Equal,
    NotEqual,
    Less,
    Greater,
    LessOrEqual,
    GreaterOrEqual,
    /// <summary>The white space between two references: the cells both hold.</summary>
    Intersect,
    /// <summary>The <c>:</c> between two references that are not two written cells: the range that spans both.</summary>
    Range,
}
