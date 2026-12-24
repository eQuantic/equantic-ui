using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Where a component's twin starts its members (#2772). The class starts a field, and the constructor starts a property,
/// wherever C# could not tell; where it could, the constructor starts them all, in the order they are written. A primary
/// constructor's parameter is the constructor's own until a member reads it. What each answers is
/// <c>ComponentInitializerConformanceTests</c>'s: this is the shape, which a page pays for in bytes.
/// </summary>
public sealed class AComponentsInitializersTests
{
    private static string Twin(string name, string declarations) =>
        new ComponentCompiler().CompileSource($"using eQuantic.UI.Primitives;\n{declarations}")
            .Should().ContainSingle(result => result.ComponentName == name && result.Success).Which.TypeScript;

    private const string Build = "public override VisualNode Build(ComponentContext context) => new Text(\"\", TypeRole.BodyM);";

    [Fact]
    public void AParameterOnlyAnInitializerReads_IsTheConstructorsOwn()
    {
        var twin = Twin("Plain", $"public sealed class Plain(string name) : StatefulComponent {{ private string _name = name; {Build} }}");

        twin.Should().Contain("this._name = name;").And.NotContain("this.name");
    }

    [Fact]
    public void AParameterAMemberReadsToo_IsHeldBeforeTheInitializerReadsIt()
    {
        var twin = Twin("Both", $"public sealed class Both(string name) : StatefulComponent {{ private string _name = name; public string Again() => name; {Build} }}");

        twin.IndexOf("this.name = name", StringComparison.Ordinal).Should().BePositive()
            .And.BeLessThan(twin.IndexOf("this._name = this.name", StringComparison.Ordinal), twin);
    }

    [Fact]
    public void FieldsNothingTellsApart_StartOnTheClass()
    {
        var twin = Twin("Counter", $"public sealed class Counter : StatefulComponent {{ private int _count = 3; private readonly System.Collections.Generic.List<int> _items = new(); {Build} }}");

        twin.Should().Contain("_count: number = 3;").And.NotContain("constructor(");
    }

    [Fact]
    public void AServiceAnInitializerReads_IsResolvedBeforeIt()
    {
        var twin = Twin("Clocked", $"public interface IClock {{ int Now {{ get; }} }} public sealed class Clocked(IClock clock) : StatelessComponent {{ private readonly int _at = clock.Now; {Build} }}");

        twin.IndexOf("const clock", StringComparison.Ordinal).Should().BePositive()
            .And.BeLessThan(twin.IndexOf("this._at = clock.now", StringComparison.Ordinal), twin);
        twin.Should().NotContain("this.clock");
    }

    [Fact]
    public void OverABaseOfItsOwn_AnInitializerRunsBeforeTheBasesConstructor()
    {
        var twin = Twin("Card", $"public abstract class Framed : StatelessComponent {{ protected Framed(int width) {{ Width = width; }} public int Width {{ get; }} }} public sealed class Card(int width) : Framed(width) {{ private readonly string _shown = width.ToString(); {Build} }}");

        var evaluated = twin.IndexOf("const $$_shown", StringComparison.Ordinal);
        evaluated.Should().BePositive(twin).And.BeLessThan(twin.IndexOf("super(", StringComparison.Ordinal), twin);
        twin.IndexOf("this._shown = $$_shown", StringComparison.Ordinal).Should().BeGreaterThan(twin.IndexOf("super(", StringComparison.Ordinal), twin);
    }
}
