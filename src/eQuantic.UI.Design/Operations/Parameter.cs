namespace eQuantic.UI.Design.Operations;

/// <summary>The one rule every operation applies to a parameter it cannot do without.</summary>
internal static class Parameter
{
    /// <exception cref="InvalidOperationException">The value is missing or empty; the message names it.</exception>
    public static string Required(string? value, string name) =>
        string.IsNullOrEmpty(value) ? throw new InvalidOperationException($"'{name}' is required") : value;
}
