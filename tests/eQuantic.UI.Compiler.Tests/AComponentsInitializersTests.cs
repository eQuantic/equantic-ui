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

    /// <summary>A base that writes a parameter's name without reading it, as an argument's or in <c>nameof</c>, keeps no value
    /// under it, so the derived type's stands under its own name, as the server's does.</summary>
    [Theory]
    [InlineData("Say(title: _head)", "this.title = title")]
    [InlineData("_head + nameof(title)", "this.title = title")]
    [InlineData("_head + title", "this.title$Home = title")]
    public void AParameterOfABasesName_TakesANameOfItsOwnOnlyBesideOneTheBaseKeeps(string read, string stored)
    {
        var twin = Twin("Home", $"public abstract class Shell(string title) : StatelessComponent {{ private readonly string _head = title; protected string Head() => {read}; private static string Say(string title) => title; }} public sealed class Home(string title) : Shell(title) {{ public string Shown => title + Head(); {Build} }}");

        twin.Should().Contain(stored);
    }

    [Fact]
    public void FieldsNothingTellsApart_StartOnTheClass()
    {
        var twin = Twin("Counter", $"public sealed class Counter : StatefulComponent {{ private int _count = 3; private readonly System.Collections.Generic.List<int> _items = new(); {Build} }}");

        twin.Should().Contain("_count: number = 3;").And.NotContain("this._count").And.NotContain("this._items");
    }

    [Fact]
    public void AServiceAnInitializerReads_IsResolvedBeforeIt()
    {
        var twin = Twin("Clocked", $"public interface IClock {{ int Now {{ get; }} }} public sealed class Clocked(IClock clock) : StatelessComponent {{ private readonly int _at = clock.Now; {Build} }}");

        twin.IndexOf("clock = $eq.services", StringComparison.Ordinal).Should().BePositive()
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

    /// <summary>What a derived type hands to its base, and nothing where the base's constructor reads only its own.</summary>
    [Fact]
    public void ABasesConstructorThatReadsWhatADerivedTypeSupplies_TakesItsFirstValues()
    {
        var source = $"public abstract class Shell : StatelessComponent {{ protected Shell() {{ Slug = Title + \"!\"; }} public virtual string Title {{ get; }} = \"App\"; public string Slug {{ get; }} }} public sealed class Home : Shell {{ public override string Title {{ get; }} = \"Home\"; {Build} }}";

        Twin("Shell", source).Should().Contain("$eq.starts.take(this, new.target, Shell);");
        var home = Twin("Home", source);
        home.Should().Contain("const $handed = $eq.starts.hand(Home, function (this: any) {").And.Contain("$eq.starts.back($handed);");
        home.IndexOf("this.$title$Home = 'Home'", StringComparison.Ordinal).Should().BePositive(home)
            .And.BeLessThan(home.IndexOf("super(", StringComparison.Ordinal), home);
    }

    [Theory]
    [InlineData("Own = 1; Told();")]
    [InlineData("Own = Sealed.Length;")]
    [InlineData("Own = new Other().Title.Length;")]
    [InlineData("Own = title.Length;")]
    public void ABasesConstructorThatReadsOnlyItsOwn_TakesNothing(string body)
    {
        var source = "public class Other { public virtual string Title => \"o\"; } public abstract class Root : StatelessComponent { public virtual string Sealed => \"r\"; }"
            + $" public abstract class Shell : Root {{ protected Shell(string title) {{ {body} }} private void Told() => Own++; public int Own {{ get; set; }} public virtual string Title {{ get; }} = \"App\"; public sealed override string Sealed => \"s\"; }}"
            + $" public sealed class Home : Shell {{ public Home() : base(\"t\") {{ }} public override string Title {{ get; }} = \"Home\"; {Build} }}";

        Twin("Shell", source).Should().NotContain("$eq.starts");
        Twin("Home", source).Should().NotContain("$eq.starts");
    }

    /// <summary>An <c>HtmlElement</c>'s twin starts only its public properties (#1541), so what a private one is given is read
    /// off the instance: a parameter let go of there left it with nothing.</summary>
    [Fact]
    public void AnHtmlElement_HoldsEveryParameter()
    {
        var twin = Twin("Chip", "public sealed class Chip(string label) : eQuantic.UI.Web.HtmlElement { private string Label { get; } = label; public string Shown => Label + \"!\"; public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = \"span\" }; }");

        twin.Should().Contain("this.label = label").And.Contain("(this.label ?? '') + '!'");
    }

    [Fact]
    public void ADelegateParameterAnInitializerCalls_IsTheConstructorsOwn()
    {
        var twin = Twin("Save", $"public sealed class Save(System.Action<string> onSave) : StatefulComponent {{ private readonly System.Action _commit = () => onSave(\"saved\"); public void Run() => _commit(); {Build} }}");

        twin.Should().Contain("onSave('saved')").And.NotContain("this.onSave");
    }

    [Fact]
    public void APropertyADerivedTypeCanOverride_KeepsAStoreUnderAccessors()
    {
        var twin = Twin("Home", $"public abstract class Page : StatelessComponent {{ public virtual string Title => \"App\"; }} public sealed class Home : Page {{ public override string Title {{ get; }} = \"Home\"; {Build} }}");

        twin.Should().Contain("get title(): string").And.Contain("declare $title$Home: string;").And.NotContain("this.title =");
    }
}
