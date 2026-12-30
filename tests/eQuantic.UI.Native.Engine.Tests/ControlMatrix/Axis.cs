using System.Reflection;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>How one axis reaches a control: a parameter of the constructor it is authored through, or a
/// property an author sets; and whether an author may leave it unstated (a nullable size, which the theme then
/// answers, #2570).</summary>
internal sealed record Axis(int Parameter, PropertyInfo? Property, bool Optional)
{
    public override string ToString() => Property is null ? $"parameter {Parameter}" : Property.Name;
}
