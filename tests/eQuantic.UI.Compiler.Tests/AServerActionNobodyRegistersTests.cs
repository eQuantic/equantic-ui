using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A <c>[ServerAction]</c> the server registers no action for is refused where the mark is written (EQ2025, #2817). C#
/// takes the mark on any method. On another type's the body was written into the browser's module and ran there, and on a
/// component's private or static one the page called an action the server does not have. What the server does register is
/// <c>ServerActionMarkConformanceTests</c>' question, asked of its own registry.
/// </summary>
public sealed class AServerActionNobodyRegistersTests
{
    private const string Head = "using System; using System.Threading.Tasks; using eQuantic.UI.Primitives; using eQuantic.UI.Components; "
        + "using static eQuantic.UI.Components.UI; using Rpc = eQuantic.UI.Primitives.ServerActionAttribute;";

    private const string Build = "public override VisualNode Build(ComponentContext context) => Text(\"kept\", TypeRole.BodyM);";

    /// <summary>What marks <c>Of</c>, what the page does with it, who the refusal names and what it says to write.</summary>
    public static TheoryData<string, string, string, string, string> Marks => new()
    {
        { "a class", "public class Store { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class, through an alias", "public class Store { [Rpc] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class that uses the server", "public class Store { [ServerAction] public string Of() => System.IO.File.ReadAllText(\"kept\"); }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a record", "public record Store { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a struct", "public struct Store { public Store() { } [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a generic class", "public class Box<T> { [ServerAction] public string Of() => \"kept\"; }", "new Box<int>().Of()", "'Box<T>.Of()'", "a public method of a component" },
        { "an exception", "public class Store : Exception { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class of static methods", "public static class Shelves { [ServerAction] public static string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a class with state of its own", "public static class Shelves { public static int At = 1; [ServerAction] public static string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a static method after a constant", "public static class Shelves { private const int Page = 20; [ServerAction] public static string Of() => \"kept\" + Page; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a static method after another", "public static class Shelves { public static string Label() => \"n\"; [ServerAction] public static string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a static method another one calls", "public static class Shelves { public static string Label() => Of(); [ServerAction] private static string Of() => \"kept\"; }", "Shelves.Label()", "'Shelves.Of()'", "a public method of a component" },
        { "a static method marked on its other half", "public static partial class Shelves { public static string Label() => \"n\"; [ServerAction] public static partial string Of(); } public static partial class Shelves { public static partial string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a local function of a static class's second method", "public static class Shelves { public static string Label() => \"n\"; public static string Go() { [ServerAction] static string Of() => \"kept\"; return Of(); } }", "Shelves.Go()", "The local function 'Of' of 'Shelves.Go()'", "Move the code into one" },
        { "a second extension", "public static class Shelves { public static string Label(this int n) => \"n\"; [ServerAction] public static string Of(this int n) => \"kept\"; }", "1.Of()", "'Shelves.Of(int)'", "a public method of a component" },
        { "a static class in a component", $"public class Panel : StatelessComponent {{ public static class In {{ public static string Label() => \"n\"; [ServerAction] public static string Of() => \"kept\"; }} {Build} }}", "Panel.In.Of()", "'Panel.In.Of()'", "a public method of a component" },
        { "an extension", "public static class Shelves { [ServerAction] public static string Of(this int n) => \"kept\"; }", "1.Of()", "'Shelves.Of(int)'", "a public method of a component" },
        { "an extension block", "public static class Shelves { extension(int n) { [ServerAction] public string Of() => \"kept\"; } }", "1.Of()", ".Of()'", "a public method of a component" },
        { "a class in a component", $"public class Panel : StatelessComponent {{ public class In {{ [ServerAction] public string Of() => \"kept\"; }} {Build} }}", "new Panel.In().Of()", "'Panel.In.Of()'", "a public method of a component" },
        { "an element", "public class Panel : eQuantic.UI.Web.HtmlElement { [ServerAction] public string Of() => \"kept\"; public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = \"p\" }; }", "new Panel().Of()", "'Panel.Of()'", "a public method of a component" },

        { "a local function of a class", "public class Store { public string Go() { [ServerAction] static string Of() => \"kept\"; return Of(); } }", "new Store().Go()", "The local function 'Of' of 'Store.Go()'", "Move the code into one" },
        { "a lambda of a class", "public class Store { public string Go() { var of = [ServerAction] () => \"kept\"; return of(); } }", "new Store().Go()", "A lambda of 'Store.Go()'", "Move the code into one" },

        { "an interface's default a class takes", "public interface IStore { [ServerAction] string Of() => \"kept\"; } public class Store : IStore { }", "new Store() is IStore s ? s.Of() : \"\"", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface's method a class implements", "public interface IStore { [ServerAction] string Of(); } public class Store : IStore { public string Of() => \"n\"; }", "new Store().Of()", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface's method a component implements", $"public interface IStore {{ [ServerAction] string Of(); }} public class Panel : StatelessComponent, IStore {{ public string Of() => \"n\"; {Build} }}", "new Panel().Of()", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface behind another", "public interface IBase { [ServerAction] string Of() => \"kept\"; } public interface IStore : IBase { } public class Store : IStore { }", "new Store() is IStore s ? s.Of() : \"\"", "'IBase.Of()'", "Mark the method of the component" },
        { "an interface's static method", "public interface IStore { [ServerAction] static string Of() => \"kept\"; }", "IStore.Of()", "'IStore.Of()'", "a public method of a component" },
        { "one interface two classes take", "public interface IStore { [ServerAction] string Of() => \"kept\"; } public class Store : IStore { } public class Other : IStore { }", "new Store().ToString() + new Other()", "'IStore.Of()'", "Mark the method of the component" },

        { "a private method", Panel("[ServerAction] private string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a protected method", Panel("[ServerAction] protected string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "an internal method", Panel("[ServerAction] internal string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a protected internal method", Panel("[ServerAction] protected internal string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a method with no modifier", Panel("[ServerAction] string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a static method", Panel("[ServerAction] public static string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it an instance method" },
        { "a method with a special name", Panel("[ServerAction] [System.Runtime.CompilerServices.SpecialName] public string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Take the [SpecialName] off it" },
        { "an explicit implementation", "public interface IStore { string Of(); } " + Panel("[ServerAction] string IStore.Of() => \"kept\";").Replace("StatelessComponent", "StatelessComponent, IStore"), "new Panel()", "'Panel.", "Declare it as a public method" },
        { "an operator", Panel("[ServerAction] public static string operator +(Panel p, int n) => \"kept\";"), "new Panel() + 1", "'Panel.operator +(Panel, int)'", "Move the code into one" },
        { "a conversion", Panel("[ServerAction] public static implicit operator string(Panel p) => \"kept\";"), "new Panel()", "'Panel.implicit operator string(Panel)'", "Move the code into one" },
        { "a finalizer", Panel("[ServerAction] ~Panel() => _ = \"kept\";"), "new Panel()", "'Panel.~Panel()'", "Move the code into one" },
        { "a local function", Panel("public string Go() { [ServerAction] string Of() => \"kept\"; return Of(); }"), "new Panel()", "The local function 'Of' of 'Panel.Go()'", "Move the code into one" },
        { "a local function of a getter", Panel("public string Go { get { [ServerAction] string Of() => \"kept\"; return Of(); } }"), "new Panel()", "The local function 'Of' of 'Panel.Go'", "Move the code into one" },
        { "a lambda", Panel("public string Go() { var of = [ServerAction] () => \"kept\"; return of(); }"), "new Panel()", "A lambda of 'Panel.Go()'", "Move the code into one" },
        { "a lambda a field starts from", Panel("private readonly Func<string> _of = [ServerAction] () => \"kept\"; public string Go() => _of();"), "new Panel()", "A lambda of 'Panel._of'", "Move the code into one" },
        { "a lambda a property starts from", Panel("public Func<string> Go { get; } = [ServerAction] () => \"kept\";"), "new Panel()", "A lambda of 'Panel.Go'", "Move the code into one" },
        { "a local function of an abstract component", $"public abstract class Base : StatelessComponent {{ public string Go() {{ [ServerAction] string Of() => \"kept\"; return Of(); }} }} public class Panel : Base {{ {Build} }}", "new Panel()", "The local function 'Of' of 'Base.Go()'", "Move the code into one" },
    };

    private static string Home(string members) => $"public sealed class Home : StatelessComponent {{ {members} {Build} }}";

    private static string Panel(string members) => $"public class Panel : StatelessComponent {{ {members} {Build} }}";

    [Theory]
    [MemberData(nameof(Marks))]
    public void AnActionTheServerDoesNotRegister_FailsTheBuild_AtItsMark(string name, string source, string use, string named, string instead)
    {
        foreach (var shared in new[] { false, true })
        {
            using var solution = new Solution();
            (string, string) model = ("Model/Store.cs", $"{Head}\nnamespace Shop.Model;\n{source}");
            (string, string) home = ("Screens/Home.cs", $"{Head} using Shop.Model;\nnamespace App.Screens;\n{Home($"public object Go() => {use};")}");
            if (shared) solution.Library("Shop", files: model).App("App", references: ["Shop"], files: home);
            else solution.App("App", files: [model, home]);

            var built = solution.Build();

            var told = built.Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();
            var refused = told.Should().ContainSingle(line => line.Contains("EQ2025"), $"{name}: one mark is told once:\n{built.Errors}").Which;
            refused.Should().Contain("Store.cs(3,").And.Contain(named).And.Contain("[ServerAction]").And.Contain(instead);
            var column = int.Parse(refused.Split("Store.cs(3,")[1].Split(')')[0]);
            source[(column - 1)..].Should().Match(at => at.StartsWith("ServerAction]") || at.StartsWith("Rpc]"), $"{name}: at the mark");
        }
    }

    /// <summary>The mark stands in the interface's file, and that is the file to open.</summary>
    [Fact]
    public void AMarkInAnotherFile_IsToldThere()
    {
        using var solution = new Solution().App("App", files: [
            ("Model/IStore.cs", $"{Head}\nnamespace App.Screens;\n\npublic interface IStore {{ [ServerAction] string Of() => \"kept\"; }}"),
            ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic class Store : IStore {{ }}\n{Home("public object Go() => new Store();")}")]);

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("IStore.cs(4,").And.Contain("EQ2025");
    }

    /// <summary>An abstract component's action is told as that, whatever else keeps the server from registering it.</summary>
    [Theory]
    [InlineData("public virtual")]
    [InlineData("public static")]
    [InlineData("private")]
    [InlineData("public", "", "public abstract partial class Base { }")]
    [InlineData("", ", IStore", "public interface IStore { string Of(); }", "IStore.")]
    public void AnActionOfAnAbstractComponent_IsToldAsOne(string modifiers, string takes = "", string beside = "", string face = "")
    {
        var kind = beside.Contains("partial") ? "partial" : "abstract";
        using var solution = new Solution().App("App", files: [("Screens/Beside.cs", $"{Head}\nnamespace App.Screens;\n{beside}"), ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic {kind} class Base : StatelessComponent{takes} {{ [ServerAction] {modifiers} string {face}Of() => \"kept\"; }}\npublic class Panel : Base {{ {Build} }}\n{Home("")}")]);

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle().Which.Should().Contain("EQ2012");
    }

    /// <summary>An explicit implementation that hands its call to an override of an action calls the action. Read as a method like the
    /// rest, the override handed it back to the type's own method of that name, and the action was never called.</summary>
    [Theory]
    [InlineData("[ServerAction] ")]
    [InlineData("")]
    public void AHandOffToAnAction_CallsItsStub(string mark)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic interface IStore {{ Task<string> Take(); }}\npublic class Shelf : StatelessComponent {{ [ServerAction] public virtual Task<string> Go() => null!; {Build} }}\n"
            + $"public sealed class Store : Shelf, IStore {{ Task<string> IStore.Take() => Go(); {mark}public override Task<string> Go() => Take(); public Task<string> Take() => Task.FromResult(\"n\"); }}\n"
            + $"{Home("public Task<string> Run(IStore store) => store.Take(); public object Made() => new Store();")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Store").Should().Contain("this.go()").And.Contain(".invoke('App.Screens.Store/Go', [])");
    }

    /// <summary>An abstract component that only overrides an action has none the server serves either, and is told at the
    /// override.</summary>
    [Theory]
    [InlineData("string")]
    [InlineData("object")]
    public void AnAbstractComponentThatOverridesAnAction_IsToldAtTheOverride(string answered)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf : StatelessComponent {{ [ServerAction] public virtual {answered} Of() => null!; {Build} }}\n"
            + $"public abstract class Mid : Shelf {{\npublic override string Of() => \"kept\"; }}\n{Home("public object? Go() => null as Mid;")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(5,").And.Contain("EQ2012").And.Contain("'Mid' is abstract and carries 1 [ServerAction]");
    }

    /// <summary>
    /// An interface of a compiled package marks a method in no source of the build, and the app's body that answers it crosses.
    /// It is told there, and it is right once it is an action itself or stays on the server.
    /// </summary>
    [Theory]
    [InlineData("public class Store : Pack.IStore", "public string Of() => \"served\";", "", "Mark it [ServerOnly]")]
    [InlineData("public class Store : Pack.IStore", "string Pack.IStore.Of() => \"served\";", "", "Mark it [ServerOnly]")]
    [InlineData("public record Store : Pack.IStore", "public string Of() => \"served\";", "", "Mark it [ServerOnly]")]
    [InlineData("public class Store : Shelf, Pack.IStore", "", "public class Shelf { public string Of() => \"served\"; }", "Mark it [ServerOnly]")]
    [InlineData("public class Store : IMine", "", "public interface IMine : Pack.IStore { string Pack.IStore.Of() => \"served\"; }", "Mark it [ServerOnly]")]
    [InlineData("public class Store : StatelessComponent, Pack.IStore", "public string Of() => \"served\";", "", "Declare it as a public method and mark it")]
    [InlineData("public class Store : StatelessComponent, Pack.IStore", "string Pack.IStore.Of() => \"served\";", "", "Take it off, and implement the interface with a public method marked [ServerAction]")]
    [InlineData("public class Store : StatelessComponent, Pack.IStore", "[ServerAction] public string Of() => \"served\";", "", null)]
    [InlineData("public class Store : StatelessComponent, Pack.IStore", "[ServerOnly] public string Of() => \"served\";", "", null)]
    [InlineData("public class Store : Pack.IStore", "[ServerOnly] public string Of() => \"served\";", "", null)]
    public void AMarkOfACompiledPackagesInterface_IsToldAtTheBodyThatAnswersIt(string store, string members, string beside, string? instead)
    {
        var drawn = store.Contains("Component") ? Build : "";
        using var solution = new Solution()
            .Package("Pack", ("IStore.cs", $"{Head}\nnamespace Pack;\npublic interface IStore {{ [ServerAction] string Of(); }}"))
            .WithTheSdk("Pack")
            .App("App", references: ["Pack"], files: ("Screens/Home.cs",
                $"{Head}\nnamespace App.Screens;\n{store} {{ {members} {drawn} }} {beside}\n{Home("public object Go() => new Store();")}"));

        var built = solution.Build();

        if (instead is null)
        {
            built.Errors.Should().NotContain("error EQ");
            built.Module("Store").Should().NotContain("served");
        }
        else
            built.Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
                .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2025").And.Contain("which its package marks [ServerAction]").And.Contain(instead);
    }

    /// <summary>
    /// C# answers the package's interface with the method of the class that names it, and what runs is the override of the type
    /// that is called. So a base that leaves the method abstract has no body to tell, and an heir's own is told at the heir,
    /// whatever its base keeps on the server.
    /// </summary>
    [Theory]
    [InlineData("StatelessComponent, Pack.IStore", "public abstract string Of();", "[ServerAction] public override string Of() => \"served\";", null)]
    [InlineData("StatelessComponent, Pack.IStore", "public abstract string Of();", "[ServerOnly] public override string Of() => \"served\";", null)]
    [InlineData("StatelessComponent, Pack.IStore", "public abstract string Of();", "public override string Of() => \"served\";", "Declare it as a public method and mark it")]
    [InlineData("StatelessComponent, Pack.IStore", "[ServerOnly] public virtual string Of() => \"base\";", "public override string Of() => \"served\";", null)]
    [InlineData("StatelessComponent, Pack.IStore", "[ServerOnly] public virtual string Of() => \"base\";", "", null)]
    [InlineData("Pack.IStore", "public abstract string Of();", "[ServerOnly] public override string Of() => \"served\";", null)]
    [InlineData("Pack.IStore", "public abstract string Of();", "public override string Of() => \"served\";", "Mark it [ServerOnly]")]
    [InlineData("Pack.IStore", "[ServerOnly] public abstract string Of();", "public override string Of() => \"served\";", null)]
    [InlineData("Pack.IStore", "[ServerOnly] public virtual string Of() => \"base\";", "public override string Of() => \"served\";", null)]
    [InlineData("Pack.IStore", "[ServerOnly] public virtual string Of() => \"base\";", "public new string Of() => \"n\";", null)]
    [InlineData("Pack.IStore", "public abstract string Of();", "[ServerOnly] public override string Of() => \"mid\";", null, "public override string Of() => \"served\";")]
    [InlineData("StatelessComponent, Pack.IStore", "public abstract string Of();", "[ServerAction] public override string Of() => \"mid\";", null, "public override string Of() => \"served\";")]
    [InlineData("Pack.IStore", "[ServerOnly] public virtual string Of() => \"base\";", "public new virtual string Of() => \"n\";", null, "public override string Of() => \"m\";")]
    public void AMarkOfACompiledPackagesInterface_IsAskedOfTheBodyThatRuns(string above, string of, string heir, string? instead, string last = "")
    {
        var drawn = above.Contains("Component") ? Build : "";
        // What a call through the abstract one reads is a promise, unless it answers a Task (#3279).
        string Answered(string code) => !heir.StartsWith("[ServerAction]", StringComparison.Ordinal) ? code
            : System.Text.RegularExpressions.Regex.Replace(code.Replace("string Of()", "Task<string> Of()"), "=> (\"[a-z]+\")", "=> Task.FromResult($1)");
        using var solution = new Solution()
            .Package("Pack", ("IStore.cs", Answered($"{Head}\nnamespace Pack;\npublic interface IStore {{ [ServerAction] string Of(); }}")))
            .WithTheSdk("Pack")
            .App("App", references: ["Pack"], files: ("Screens/Home.cs",
                $"{Head}\nnamespace App.Screens;\npublic abstract class Shelf : {above} {{ {Answered(of)} }}\npublic class Mid : Shelf {{ {Answered(heir)} {drawn} }}\npublic class Store : Mid {{ {Answered(last)} }}\n"
                + Home("public object Go() => new Store();")));

        var built = solution.Build();

        if (instead is null)
        {
            built.Errors.Should().NotContain("error EQ");
            (built.Module("Mid") + built.Module("Store")).Should().NotContain("served");
        }
        else
            built.Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
                .Which.Should().Contain(last.Length == 0 ? "Home.cs(4," : "Home.cs(5,").And.Contain("EQ2025").And.Contain($"'{(last.Length == 0 ? "Mid" : "Store")}.Of()' implements 'IStore.Of()'").And.Contain(instead);
    }

    /// <summary>A static contract is answered by a method, an operator or a conversion, and none of them can be an action.</summary>
    [Theory]
    [InlineData("static abstract string Of();", "public static string Of() => \"served\";", "Store.Of()")]
    [InlineData("static abstract string operator +(T store, int n);", "public static string operator +(Store store, int n) => \"served\";", "Store.operator +(Store, int)")]
    [InlineData("static abstract implicit operator string(T store);", "public static implicit operator string(Store store) => \"served\";", "Store.implicit operator string(Store)")]
    public void AStaticMarkOfACompiledPackagesInterface_IsToldAtTheBodyThatAnswersIt(string contract, string answer, string named)
    {
        using var solution = new Solution()
            .Package("Pack", ("IStore.cs", $"{Head}\nnamespace Pack;\npublic interface IStore<T> where T : IStore<T> {{ [ServerAction] {contract} }}"))
            .WithTheSdk("Pack")
            .App("App", references: ["Pack"], files: ("Screens/Home.cs",
                $"{Head}\nnamespace App.Screens;\npublic class Store : StatelessComponent, Pack.IStore<Store> {{\n{answer} {Build} }}\n{Home("public object Go() => new Store();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(4,").And.Contain("EQ2025").And.Contain($"'{named}' implements").And.Contain("Implement the interface in a [ServerOnly] class");
    }

    /// <summary>The server knows a <c>file</c> type by the name C# writes for it, and the browser by the one it was given.</summary>
    [Fact]
    public void AnActionOfAFilesOwnComponent_IsRefused()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\nfile class Store : StatelessComponent {{ [ServerAction] public string Of() => \"kept\"; {Build} }}\n{Home("public object Go() => new Store();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2025").And.Contain("Take the `file` off it");
    }

    /// <summary>One that overrides an action is one, by a mark it does not write, and is told at the override. One that only
    /// inherits it calls its base's, which the server knows, and an abstract one is EQ2012's alone.</summary>
    [Theory]
    [InlineData("file class Store : Shelf { public override string Of() => \"kept\"; }", "new Store()", "EQ2025", "'Store.Of()' overrides the [ServerAction] 'Shelf.Of()'")]
    [InlineData("file class Panel { public class Store : Shelf { public override string Of() => \"kept\"; } }", "new Panel.Store()", "EQ2025", "'Panel.Store.Of()' overrides the [ServerAction] 'Shelf.Of()'")]
    [InlineData("file class Store : Mid { public override string Of() => \"kept\"; }", "new Store()", "EQ2025", "'Store.Of()' overrides the [ServerAction] 'Mid.Of()'")]
    [InlineData("file class Store : Shelf { [ServerAction] public override string Of() => \"kept\"; }", "new Store()", "EQ2025", "'Store.Of()' is marked [ServerAction]")]
    [InlineData("file abstract class Store : Shelf { [ServerAction] public override string Of() => \"kept\"; }", "null as Store", "EQ2012", "'Store' is abstract")]
    [InlineData("file class Store : Shelf { }", "new Store()", null, null)]
    public void AnOverrideOfAnActionInAFilesOwnComponent_IsRefused(string store, string made, string? code, string? told)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf : StatelessComponent {{ [ServerAction(Name = \"Kept\")] public virtual string Of() => \"n\"; {Build} }}\n"
            + $"public class Mid : Shelf {{ public override string Of() => \"m\"; }}\n{store}\n{Home($"public object? Go() => {made};")}"));

        var said = solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();

        if (code is null) said.Should().BeEmpty();
        else said.Should().ContainSingle().Which.Should().Contain("Home.cs(5,").And.Contain(code).And.Contain(told);
    }

    /// <summary>A package's default has no source to cross, which is told as that and once (EQ1008).</summary>
    [Theory]
    [InlineData("[ServerAction] string Of() => \"served\";")]
    [InlineData("string Of { [ServerAction] get => \"served\"; }")]
    public void AMarkedDefaultOfACompiledPackage_IsToldAsADefaultWithNoSource(string contract)
    {
        using var solution = new Solution()
            .Package("Pack", ("IStore.cs", $"{Head}\nnamespace Pack;\npublic interface IStore {{ {contract} }}"))
            .WithTheSdk("Pack")
            .App("App", references: ["Pack"], files: ("Screens/Home.cs",
                $"{Head}\nnamespace App.Screens;\npublic class Store : Pack.IStore {{ }}\n{Home("public object Go() => new Store();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error ")).Should().ContainSingle().Which.Should().Contain("EQ1008");
    }

    /// <summary>A component is a <c>UiComponent</c>, whatever the app calls the classes between.</summary>
    [Theory]
    [InlineData("public abstract class ComponentState : StatelessComponent { }", "ComponentState", null)]
    [InlineData("public abstract class StatelessComponent { }", "App.Screens.StatelessComponent", "'Store' is no component")]
    [InlineData("public abstract class HtmlElement : StatelessComponent { }", "HtmlElement", "'Store' is no component")]
    public void AComponent_IsKnownByTheClassTheServerAsksFor(string declared, string above, string? why)
    {
        using var solution = new Solution().App("App", files: [
            ("Screens/Base.cs", $"{Head}\nnamespace App.Screens;\n{declared}"),
            ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic class Store : {above} {{ [ServerAction] public string Of() => \"kept\"; {(above.StartsWith("App") ? "" : Build)} }}\n"
                + "public class Home : eQuantic.UI.Primitives.StatefulComponent { public override VisualNode Build(ComponentContext context) => Text(\"x\"); public async Task<object> Go() => new Store().Of(); }")]);

        var built = solution.Build();

        if (why is null) built.Errors.Should().NotContain("error EQ");
        else built.Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle().Which.Should().Contain("EQ2025").And.Contain(why);
    }

    /// <summary>Where nothing binds a type's base, the build writes a component by the <c>Build</c> it declares, with a stub, and
    /// any other as a class, whose bodies cross.</summary>
    [Theory]
    [InlineData("Missing", "public", Build, null)]
    [InlineData("Missing", "public", "", "'Panel' is no component")]
    [InlineData("Missing.StatelessComponent", "private", Build, "this one is not public")]
    public void ATypeOverABaseNothingBinds_IsToldWhereItsBodyWouldCross(string above, string access, string build, string? why)
    {
        var refused = why is not null;
        var panel = new ComponentCompiler().CompileSource(
            $"{Head}\npublic class Panel : {above} {{ [ServerAction] {access} string Of() => \"the body\"; {build} }}\n{Home("public object Go() => new Panel();")}", "Home.cs")
            .Single(result => result.ComponentName == "Panel");

        panel.Errors.Select(error => error.Code).Should().Equal(refused ? ["EQ2025"] : Array.Empty<string>());
        if (refused) panel.Errors.Single().Message.Should().Contain(why);
        else panel.TypeScript.Should().Contain("/Of', [])").And.NotContain("the body");
    }

    /// <summary>The mark is inherited, so the server runs an override of a marked method as the action of its own type,
    /// under the name and the wait the base gives. Its body was written into the browser's module (#2817).</summary>
    [Theory]
    [InlineData("[ServerAction] public virtual", "Of", "")]
    [InlineData("[Rpc] public virtual", "Of", "")]
    [InlineData("[ServerAction(Name = \"Kept\", TimeoutSeconds = 2 * 60)] public virtual", "Kept", ", { timeoutMs: 120000 }")]
    [InlineData("private const string Stored = \"Kept\"; [ServerAction(Name = Stored)] public virtual", "Kept", "")]
    public void AnOverrideOfAServerAction_IsOne_UnderItsOwnType(string mark, string id, string wait)
    {
        var shelf = $"{Head}\nnamespace Shop.Model;\npublic class Shelf : StatefulComponent {{ {mark} Task<string> Of(int n) => Task.FromResult(\"the shelf's body\"); {Build} }}";
        const string store = "public class Middle : Shelf { public override Task<string> Of(int n) => Task.FromResult(\"the middle's body\"); } "
            + "public class Store : Middle { public override Task<string> Of(int n) => Task.FromResult(System.IO.File.ReadAllText(\"the store's body\")); }";
        foreach (var shared in new[] { false, true })
        {
            using var solution = new Solution();
            (string, string) home = ("Screens/Home.cs", $"{Head} using Shop.Model;\nnamespace App.Screens;\n{store} {Home("public Task<string> Go() => new Store().Of(1);")}");
            if (shared) solution.Library("Shop", files: ("Model/Shelf.cs", shelf)).App("App", references: ["Shop"], files: home);
            else solution.App("App", files: [("Model/Shelf.cs", shelf), home]);

            var built = solution.Build();

            built.Errors.Should().NotContain("error EQ");
            foreach (var (type, module) in new[] { ("Shop.Model.Shelf", "Shelf"), ("App.Screens.Middle", "Middle"), ("App.Screens.Store", "Store") })
                built.Module(module).Should().Contain($".invoke('{type}/{id}', [n]{wait})").And.NotContain("'s body", $"the server runs {module}'s");
        }
    }

    /// <summary>What asks whether a method is an action asks it of an override too: its parameters are sent as values, its body runs
    /// nothing of what the page holds, it answers a contract that stays on the server, a member that calls it goes no further,
    /// and what it returns is what crosses.</summary>
    [Theory]
    [InlineData("[ServerAction] public virtual Task<int> Of(in int n) => Task.FromResult(n);", "", "public override Task<int> Of(in int n) => Task.FromResult(n + 1);",
        "public async Task Go() { var n = 2; await Of(in n); }", "[n.v]")]
    [InlineData("[ServerAction] public virtual string Of() => \"n\";", ", IServerPrefetch",
        "Cart? _cart; public Task PrefetchAsync(IServiceProvider services, System.Threading.CancellationToken token) { _cart = new Cart(); return Task.CompletedTask; } public override string Of() => _cart!.Twice().ToString();",
        "public int Go() => _cart!.N;", "{ _cart: { members: {} } }")]
    [InlineData("[ServerAction] public virtual string Of() => \"n\";", ", IStore", "public override string Of() => \"s\";", "public async Task<object> Go() => Of();", "return (await this.of());")]
    [InlineData("[ServerAction] public virtual Task<string> Of() => null!;", ", IRun", "Task<string> IRun.Run() => Of(); public override Task<string> Of() => Run(); public Task<string> Run() => Task.FromResult(\"n\");",
        "public Task<string> Go() => ((IRun)this).Run();", "return this.of();")]
    [InlineData("[ServerAction] public virtual Bill Of() => null!;", "", "public override Bill Of() => new Bill();", "public async Task<int> Go() { var bill = Of(); return bill.Lines() + bill.Total; }", "of: Rate, own: true")]
    public void AnOverrideOfAServerAction_IsAskedAsOne(string mark, string takes, string members, string use, string written)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic interface IStore {{ [ServerOnly] string Of(); }} public interface IRun {{ Task<string> Run(); }}\n"
            + "public class Cart { public int N { get; set; } public int Twice() => N * 2; } public class Rate { public int N { get; set; } public int Twice() => N * 2; } "
            + "public class Bill { public int N { get; set; } public Rate Rate { get; set; } = new(); public int Total => Rate.Twice(); public int Lines() => N; }\n"
            + $"public class Shelf : StatefulComponent {{ {mark} {Build} }}\n"
            + $"public class Store : Shelf{takes} {{ {members} {use} public override VisualNode Build(ComponentContext context) => Button(\"b\", onPressed: () => {{ var a = Go(); }}); }}\n{Home("")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Store").Should().Contain(written).And.Contain(".invoke('App.Screens.Store/Of', ");
    }

    /// <summary>A name is a constant, read as the server reads it. Written as its text, the stub called an action by the
    /// expression.</summary>
    [Theory]
    [InlineData("Name = Names.Stored", "Kept")]
    [InlineData("Name = nameof(Build)", "Build")]
    [InlineData("Name = \"Ke\" + \"pt\"", "Kept")]
    [InlineData("Name = null", "Of")]
    [InlineData("Name = \"it's\"", "it\\'s")]
    [InlineData("Name = \"a\\nb\"", "a\\nb")]
    public void AnActionsName_IsReadAsTheConstantItIs(string stated, string id)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic static class Names {{ public const string Stored = \"Kept\"; }}\n{Home($"[ServerAction({stated})] public string Of() => \"n\";")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Home").Should().Contain($".invoke('App.Screens.Home/{id}', [])");
    }

    /// <summary>An attribute of the app's own that has the name is not the mark, for the server or for the build.</summary>
    [Fact]
    public void AnAttributeOfTheSameName_IsNoMark()
    {
        using var solution = new Solution().App("App", files: [
            ("Model/Own.cs", "namespace App.Own;\npublic sealed class ServerActionAttribute : System.Attribute { }"),
            ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{Home("[App.Own.ServerAction] public string Of() => \"the body\"; public string Go() => Of();")}")]);

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Home").Should().Contain("the body").And.NotContain(".invoke(");
    }

    /// <summary>A mark that states a wait nobody can honour is told where it is written, once, however many types override
    /// the method.</summary>
    [Fact]
    public void AWaitABaseStates_IsRefusedAtTheBaseAlone()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf : StatefulComponent {{ [ServerAction(TimeoutSeconds = 900)] public virtual string Of() => \"n\"; {Build} }}\n"
            + $"public class Store : Shelf {{ public override string Of() => \"n\"; }}\n{Home("public async Task<string> Go() => new Store().Of();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2017").And.Contain("'Shelf.Of'");
    }

    /// <summary>An override that answers another type is a method of its own to .NET, with no mark, so the server answers the
    /// page with what the base's declares: nothing, for a <c>Task</c>.</summary>
    [Theory]
    [InlineData("[ServerAction] public virtual Task", "public override Task<string>", "Return 'Task'")]
    [InlineData("[ServerAction] public virtual object", "public override string", "Return 'object'")]
    [InlineData("[ServerAction] public virtual Task", "[ServerAction] public override Task<string>", "Return 'Task'")]
    public void AnOverrideThatAnswersAnotherType_IsRefused(string above, string below, string instead)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf : StatefulComponent {{ {above} Of(int n) => null!; {Build} }}\n"
            + $"public class Store : Shelf {{ {below} Of(int n) => null!; }}\n{Home("public async Task Go() { await Task.Yield(); new Store().Of(1); }")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(4,").And.Contain("EQ2025").And.Contain("'Store.Of(int)' overrides the [ServerAction] 'Shelf.Of(int)'").And.Contain(instead);
    }

    /// <summary>Where the base's own mark registers nothing, that is what there is to mend, and it is told alone, at the
    /// base.</summary>
    [Theory]
    [InlineData("public class Shelf", "public virtual", "public override", "'Shelf' is no component")]
    [InlineData("public class Shelf : StatelessComponent", "protected virtual", "protected override", "this one is not public")]
    public void AnOverrideThatAnswersAnotherType_OfAMarkThatRegistersNothing_IsToldAtTheMark(string shelf, string above, string below, string why)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\n{shelf} {{ [ServerAction] {above} object Of(int n) => null!; {(shelf.Contains(':') ? Build : "")} }}\n"
            + $"public class Store : Shelf {{ {below} string Of(int n) => null!; }}\n{Home("public object Go() => new Store();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2025").And.Contain(why);
    }

    /// <summary>A generic action is what there is to mend, whatever its override answers, and it is told alone, at the mark
    /// (#3279). A compiled package's has no source to tell, so the override is.</summary>
    [Theory]
    [InlineData("Task<T> Of<T>(T n)", "Task<U> Of<U>(U n)")]
    [InlineData("IEnumerable<T> Of<T>(T n)", "List<T> Of<T>(T n)")]
    public void AnOverrideOfAGenericAction_IsToldAtTheMark_OrWhereAPackageHoldsIt(string above, string below)
    {
        var shelf = $"public abstract class Shelf : StatelessComponent {{ [ServerAction] public virtual {above} => null!; }}";
        var store = $"public class Store : Shelf {{ public override {below} => null!; {Build} }}\n{Home("public object Go() => new Store();")}";
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\n{shelf.Replace("abstract ", "").Replace("null!; }", $"null!; {Build} }}")}\n{store}"));
        using var packaged = new Solution().Package("Pack", ("Shelf.cs", $"{Head}\nnamespace Pack;\n{shelf}")).WithTheSdk("Pack")
            .App("App", references: ["Pack"], files: ("Screens/Home.cs", $"{Head} using Pack;\nnamespace App.Screens;\n\n{store}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2025").And.Contain("'Shelf.Of<T>(T)' is marked").And.Contain("this one is generic");
        packaged.Build().Errors.Split('\n').Where(line => line.Contains("EQ2025")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(4,").And.Contain("overrides the [ServerAction] 'Shelf.Of<T>(T)'").And.Contain("this one is generic");
    }

    /// <summary>The same type written another way is the same type.</summary>
    [Theory]
    [InlineData("Task<T>", "Task<string>")]
    [InlineData("Task<T?>", "Task<string>")]
    public void AnOverrideThatAnswersTheSameType_IsAnAction(string above, string below)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf<T> : StatefulComponent {{ [ServerAction] public virtual {above} Of(int n) => null!; {Build} }}\n"
            + $"public class Store : Shelf<string> {{ public override {below} Of(int n) => null!; }}\n{Home("public object Go() => new Store().Of(1);")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Store").Should().Contain(".invoke('App.Screens.Store/Of', [n])");
    }

    /// <summary>A static class is one module for each method, and a page is given the ones it calls: a mark on another says
    /// nothing, whichever is written first.</summary>
    [Theory]
    [InlineData("public static string Label() => \"n\"; [ServerAction] public static string Of() => \"kept\";")]
    [InlineData("[ServerAction] public static string Of() => \"kept\"; public static string Label() => \"n\";")]
    public void AStaticMethodNoPageCalls_IsNotTold(string members)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic static class Shelves {{ {members} }}\n{Home("public string Go() => Shelves.Label();")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Modules.Should().Contain("Shelves$label").And.NotContain("Shelves$of");
    }

    /// <summary>Code a module does not hold may be marked: a <c>[ServerOnly]</c> method, what is written in one, what is
    /// written in an action, and what an interface declares beside the static a page calls.</summary>
    [Theory]
    [InlineData("public class Store { public int N => 1; [ServerOnly, ServerAction] public string Of() => \"the body\"; }", "new Store().N")]
    [InlineData("public class Store { public int N => 1; [ServerOnly] public string Go() { [ServerAction] string Of() => \"the body\"; return Of(); } }", "new Store().N")]
    [InlineData("public class Store { public int N => 1; [ServerOnly] public string Go() { var of = [ServerAction] () => \"the body\"; return of(); } }", "new Store().N")]
    [InlineData("public class Store : StatelessComponent { public int N => 1; [ServerAction] public string Go() { [ServerAction] string Of() => \"the body\"; return Of(); } " + Build + " }", "new Store().N")]
    [InlineData("public interface IStore { [ServerAction] string Of() => \"the body\"; static int N => 1; }", "IStore.N")]
    [InlineData("public interface IStore { [ServerAction] static string Of() => \"the body\"; int N => 1; } public class Store : IStore { }", "((IStore)new Store()).N")]
    [InlineData("public interface IStore { static string Of { [ServerAction] get => \"the body\"; } int N => 1; } public class Store : IStore { }", "((IStore)new Store()).N")]
    public void AMarkInCodeThatStaysOnTheServer_IsNotTold(string source, string use)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{source}\n{Home($"public int Go() => {use};")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Modules.Should().Contain(module => module.Contains("Store")).And.NotContain(module => built.Module(module)!.Contains("the body"));
    }

    /// <summary>What the browser gets nothing of says nothing: a type no page reaches, an interface nobody takes there, and
    /// one that stays on the server whole.</summary>
    [Theory]
    [InlineData("public class Store { [ServerAction] public string Of() => \"kept\"; }")]
    [InlineData("public interface IStore { [ServerAction] string Of() => \"kept\"; }")]
    [InlineData("[ServerOnly] public class Store { [ServerAction] public string Of() => \"kept\"; }")]
    [InlineData("public class Panel : StatelessComponent { public class Store { [ServerAction] public string Of() => \"kept\"; } " + Build + " }")]
    [InlineData("public class Panel : StatelessComponent { [ServerOnly] public class Store { [ServerAction] public string Of() => \"kept\"; } " + Build + " }")]
    public void AMarkNoModuleHolds_IsNotTold(string source)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{source}\n{Home("")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Modules.Should().Contain("Home").And.NotContain(module => module.Contains("Store"));
    }
}
