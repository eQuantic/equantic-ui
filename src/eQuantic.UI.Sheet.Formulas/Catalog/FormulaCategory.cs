namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The family a function belongs to (#989), as a list of functions groups them: what the completion shows beside a
/// name and what the wiki's catalogue is sorted by. A member is never moved or removed, the values being baked into the
/// assemblies that read them; <see cref="Custom"/> is what a function an app adds is, unless it says otherwise.
/// </summary>
public enum FormulaCategory
{
    Math,
    Statistics,
    Logic,
    Text,
    Date,
    Lookup,
    Information,
    /// <summary>A function an app wrote.</summary>
    Custom,
}
