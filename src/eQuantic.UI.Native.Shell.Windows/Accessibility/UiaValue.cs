using System.Globalization;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// One answer to a UI Automation property, before it is a <c>VARIANT</c>: nothing (UI Automation then
/// uses the property's default), an integer, a boolean, a number or a text. Kept apart from the
/// <c>VARIANT</c> so what the bridge says can be read by a test on any operating system, and written
/// into COM's shape in one place (<see cref="UiaVariant"/>).
/// </summary>
internal readonly record struct UiaValue(UiaValue.Kinds Kind, int Integer = 0, double Number = 0, string? Text = null)
{
    /// <summary>The <c>VARIANT</c> types an answer takes.</summary>
    public enum Kinds
    {
        Empty,
        Integer,
        Boolean,
        Number,
        Text,
    }

    /// <summary>No answer: UI Automation uses the property's default.</summary>
    public static UiaValue Empty => default;

    public static UiaValue Of(int value) => new(Kinds.Integer, Integer: value);

    public static UiaValue Of(bool value) => new(Kinds.Boolean, Integer: value ? 1 : 0);

    public static UiaValue Of(double value) => new(Kinds.Number, Number: value);

    public static UiaValue Of(string value) => new(Kinds.Text, Text: value);

    /// <summary>The boolean an answer holds; false for any other kind.</summary>
    public bool IsTrue => Kind == Kinds.Boolean && Integer != 0;

    public override string ToString() => Kind switch
    {
        Kinds.Integer => Integer.ToString(CultureInfo.InvariantCulture),
        Kinds.Boolean => IsTrue ? "true" : "false",
        Kinds.Number => Number.ToString(CultureInfo.InvariantCulture),
        Kinds.Text => Text ?? "",
        _ => "(empty)",
    };
}
